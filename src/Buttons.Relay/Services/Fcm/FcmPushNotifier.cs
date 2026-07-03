using System.Net.Http.Json;
using Buttons.Relay.Services;

namespace Buttons.Relay.Services.Fcm;

/// <summary>
/// Sends a content-free wake-up ping via FCM's HTTP v1 API. The payload is
/// only ever `{ "pairId": "..." }` -- Google never sees message content,
/// which stays end-to-end encrypted and is only ever fetched from the relay.
/// A failed push is logged and swallowed: it just means the recipient will
/// pick the message up on their next foreground poll instead.
/// </summary>
public sealed class FcmPushNotifier : IPushNotifier
{
    private readonly HttpClient _httpClient;
    private readonly GoogleOAuthTokenProvider _tokenProvider;
    private readonly GoogleServiceAccount _account;
    private readonly ILogger<FcmPushNotifier> _logger;

    public FcmPushNotifier(
        HttpClient httpClient,
        GoogleOAuthTokenProvider tokenProvider,
        GoogleServiceAccount account,
        ILogger<FcmPushNotifier> logger)
    {
        _httpClient = httpClient;
        _tokenProvider = tokenProvider;
        _account = account;
        _logger = logger;
    }

    public async Task NotifyAsync(string fcmToken, Guid pairId, CancellationToken cancellationToken)
    {
        try
        {
            var accessToken = await _tokenProvider.GetAccessTokenAsync(cancellationToken);

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"https://fcm.googleapis.com/v1/projects/{_account.ProjectId}/messages:send")
            {
                Content = JsonContent.Create(new
                {
                    message = new
                    {
                        token = fcmToken,
                        data = new { pairId = pairId.ToString() },
                        android = new { priority = "high" },
                    },
                }),
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning(
                    "FCM push failed for pair {PairId}: {StatusCode} {Body}", pairId, response.StatusCode, body);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "FCM push threw for pair {PairId}; recipient will pick it up on next poll.", pairId);
        }
    }
}
