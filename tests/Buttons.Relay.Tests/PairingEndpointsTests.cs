using System.Net;
using System.Net.Http.Json;
using Buttons.Shared.Contracts;
using Xunit;

namespace Buttons.Relay.Tests;

public class PairingEndpointsTests : IClassFixture<RelayApiFactory>
{
    private readonly RelayApiFactory _factory;

    public PairingEndpointsTests(RelayApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateThenJoin_EstablishesPairAndExchangesKeys()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/pairs", new CreatePairRequest("alice-pubkey"));
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<CreatePairResponse>();
        Assert.NotNull(created);

        var joinResponse = await client.PostAsJsonAsync(
            $"/pairs/{created!.PairId}/join",
            new JoinPairRequest(created.PairingCode, "bob-pubkey"));
        joinResponse.EnsureSuccessStatusCode();
        var joined = await joinResponse.Content.ReadFromJsonAsync<JoinPairResponse>();
        Assert.NotNull(joined);
        Assert.Equal("alice-pubkey", joined!.PeerPublicKeyBase64);

        var statusRequest = new HttpRequestMessage(HttpMethod.Get, $"/pairs/{created.PairId}/status");
        statusRequest.Headers.Add("Authorization", $"Bearer {created.DeviceToken}");
        var statusResponse = await client.SendAsync(statusRequest);
        statusResponse.EnsureSuccessStatusCode();
        var status = await statusResponse.Content.ReadFromJsonAsync<PairStatusResponse>();
        Assert.Equal(PairStatus.Paired, status!.Status);
        Assert.Equal("bob-pubkey", status.PeerPublicKeyBase64);
    }

    [Fact]
    public async Task Join_WithWrongCode_ReturnsConflict()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/pairs", new CreatePairRequest("alice-pubkey"));
        var created = await createResponse.Content.ReadFromJsonAsync<CreatePairResponse>();

        var joinResponse = await client.PostAsJsonAsync(
            $"/pairs/{created!.PairId}/join",
            new JoinPairRequest("WRONG-CODE", "bob-pubkey"));

        Assert.Equal(HttpStatusCode.Conflict, joinResponse.StatusCode);
    }

    [Fact]
    public async Task Join_ByThirdDevice_ReturnsConflict_ExactlyTwoDevicesEnforced()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/pairs", new CreatePairRequest("alice-pubkey"));
        var created = await createResponse.Content.ReadFromJsonAsync<CreatePairResponse>();

        var firstJoin = await client.PostAsJsonAsync(
            $"/pairs/{created!.PairId}/join",
            new JoinPairRequest(created.PairingCode, "bob-pubkey"));
        firstJoin.EnsureSuccessStatusCode();

        var secondJoin = await client.PostAsJsonAsync(
            $"/pairs/{created.PairId}/join",
            new JoinPairRequest(created.PairingCode, "mallory-pubkey"));

        Assert.Equal(HttpStatusCode.Conflict, secondJoin.StatusCode);
    }

    [Fact]
    public async Task Status_WithoutBearerToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/pairs", new CreatePairRequest("alice-pubkey"));
        var created = await createResponse.Content.ReadFromJsonAsync<CreatePairResponse>();

        var statusResponse = await client.GetAsync($"/pairs/{created!.PairId}/status");

        Assert.Equal(HttpStatusCode.Unauthorized, statusResponse.StatusCode);
    }
}
