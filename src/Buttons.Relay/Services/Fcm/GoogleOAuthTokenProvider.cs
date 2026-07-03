using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Buttons.Relay.Services.Fcm;

/// <summary>Exchanges the service account's signed JWT for a short-lived
/// OAuth2 access token, caching it until shortly before it expires.</summary>
public sealed class GoogleOAuthTokenProvider
{
    private const string FcmScope = "https://www.googleapis.com/auth/firebase.messaging";
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(2);

    private readonly HttpClient _httpClient;
    private readonly GoogleServiceAccount _account;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private string? _cachedToken;
    private DateTimeOffset _cachedTokenExpiresAt = DateTimeOffset.MinValue;

    public GoogleOAuthTokenProvider(HttpClient httpClient, GoogleServiceAccount account)
    {
        _httpClient = httpClient;
        _account = account;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        if (_cachedToken is not null && now < _cachedTokenExpiresAt - RefreshMargin)
        {
            return _cachedToken;
        }

        await _lock.WaitAsync(ct);
        try
        {
            now = DateTimeOffset.UtcNow;
            if (_cachedToken is not null && now < _cachedTokenExpiresAt - RefreshMargin)
            {
                return _cachedToken;
            }

            var assertion = ServiceAccountJwtBuilder.BuildAssertion(_account, FcmScope, now);
            using var request = new HttpRequestMessage(HttpMethod.Post, _account.TokenUri)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                    ["assertion"] = assertion,
                }),
            };

            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>(ct);

            _cachedToken = tokenResponse!.AccessToken;
            _cachedTokenExpiresAt = now.AddSeconds(tokenResponse.ExpiresInSeconds);
            return _cachedToken;
        }
        finally
        {
            _lock.Release();
        }
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public required string AccessToken { get; init; }

        [JsonPropertyName("expires_in")]
        public int ExpiresInSeconds { get; init; }
    }
}
