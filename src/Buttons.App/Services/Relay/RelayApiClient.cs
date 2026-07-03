using System.Net.Http.Json;
using Buttons.Shared.Contracts;

namespace Buttons.App.Services.Relay;

/// <summary>Thin wrapper over the Buttons.Relay HTTP API. The relay only ever
/// sees opaque base64 ciphertext -- see Buttons.Crypto.MessageCrypto for the
/// encryption that happens before anything is sent here.</summary>
public sealed class RelayApiClient
{
    private readonly HttpClient _httpClient;

    public RelayApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<CreatePairResponse> CreatePairAsync(string devicePublicKeyBase64, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/pairs", new CreatePairRequest(devicePublicKeyBase64), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatePairResponse>(ct))!;
    }

    public async Task<JoinPairResponse> JoinPairAsync(Guid pairId, string pairingCode, string devicePublicKeyBase64, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"/pairs/{pairId}/join", new JoinPairRequest(pairingCode, devicePublicKeyBase64), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JoinPairResponse>(ct))!;
    }

    public async Task<PairStatusResponse> GetPairStatusAsync(Guid pairId, string deviceToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/pairs/{pairId}/status");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", deviceToken);
        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PairStatusResponse>(ct))!;
    }

    public async Task RegisterFcmTokenAsync(string deviceToken, string fcmToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/devices/fcm-token")
        {
            Content = JsonContent.Create(new RegisterFcmTokenRequest(fcmToken)),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", deviceToken);
        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<SendMessageResponse> SendMessageAsync(string deviceToken, string ciphertextBase64, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/messages")
        {
            Content = JsonContent.Create(new SendMessageRequest(ciphertextBase64)),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", deviceToken);
        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SendMessageResponse>(ct))!;
    }

    public async Task<List<MessageDto>> FetchMessagesAsync(string deviceToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/messages");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", deviceToken);
        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<MessageDto>>(ct))!;
    }

    public async Task AckMessageAsync(string deviceToken, Guid messageId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/messages/{messageId}/ack");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", deviceToken);
        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
}
