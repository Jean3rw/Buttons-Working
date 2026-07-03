using System.Net.Http.Json;
using Buttons.Shared.Contracts;
using Xunit;

namespace Buttons.Relay.Tests;

/// <summary>
/// M1's pass/fail gate: pairing data must survive a container restart, since
/// free hosting tiers restart/redeploy the process regularly. This spins up
/// two separate WebApplicationFactory instances (simulating a process
/// restart) against the same SQLite file to prove it.
/// </summary>
public class PersistenceTests
{
    [Fact]
    public async Task PairData_SurvivesProcessRestart()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"buttons-relay-persistence-{Guid.NewGuid():N}.db");
        try
        {
            Guid pairId;
            string deviceToken;

            await using (var firstRun = new RelayApiFactoryWithFixedDb(dbPath))
            {
                var client = firstRun.CreateClient();
                var createResponse = await client.PostAsJsonAsync("/pairs", new CreatePairRequest("alice-pubkey"));
                createResponse.EnsureSuccessStatusCode();
                var created = await createResponse.Content.ReadFromJsonAsync<CreatePairResponse>();
                pairId = created!.PairId;
                deviceToken = created.DeviceToken;
            } // factory disposed here -- simulates the process stopping

            await using var secondRun = new RelayApiFactoryWithFixedDb(dbPath);
            var secondClient = secondRun.CreateClient();
            var statusRequest = new HttpRequestMessage(HttpMethod.Get, $"/pairs/{pairId}/status");
            statusRequest.Headers.Add("Authorization", $"Bearer {deviceToken}");
            var statusResponse = await secondClient.SendAsync(statusRequest);

            statusResponse.EnsureSuccessStatusCode();
            var status = await statusResponse.Content.ReadFromJsonAsync<PairStatusResponse>();
            Assert.Equal(PairStatus.PendingPeer, status!.Status);
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }
}
