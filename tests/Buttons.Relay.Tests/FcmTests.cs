using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Buttons.Relay.Services.Fcm;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Buttons.Relay.Tests;

public class ServiceAccountJwtBuilderTests
{
    [Fact]
    public void BuildAssertion_ProducesAValidlySignedJwtWithExpectedClaims()
    {
        using var rsa = RSA.Create(2048);
        var account = new GoogleServiceAccount
        {
            ProjectId = "buttons-test",
            PrivateKey = rsa.ExportPkcs8PrivateKeyPem(),
            ClientEmail = "relay@buttons-test.iam.gserviceaccount.com",
            TokenUri = "https://oauth2.googleapis.com/token",
        };
        var now = DateTimeOffset.UtcNow;

        var jwt = ServiceAccountJwtBuilder.BuildAssertion(account, "https://www.googleapis.com/auth/firebase.messaging", now);

        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(jwt, new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            IssuerSigningKey = new RsaSecurityKey(rsa),
        }, out var validatedToken);

        var token = Assert.IsType<System.IdentityModel.Tokens.Jwt.JwtSecurityToken>(validatedToken);
        Assert.Equal("RS256", token.Header.Alg);
        Assert.Equal(account.ClientEmail, principal.FindFirst("iss")!.Value);
        Assert.Equal(account.TokenUri, principal.FindFirst("aud")!.Value);
        Assert.Equal("https://www.googleapis.com/auth/firebase.messaging", principal.FindFirst("scope")!.Value);
    }
}

public class GoogleOAuthTokenProviderTests
{
    [Fact]
    public async Task GetAccessTokenAsync_RequestsTokenOnce_ThenReturnsCachedValue()
    {
        var callCount = 0;
        var handler = new FakeHttpMessageHandler(_ =>
        {
            callCount++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent(new { access_token = "token-1", expires_in = 3600 }),
            };
        });

        using var rsa = RSA.Create(2048);
        var account = new GoogleServiceAccount
        {
            ProjectId = "buttons-test",
            PrivateKey = rsa.ExportPkcs8PrivateKeyPem(),
            ClientEmail = "relay@buttons-test.iam.gserviceaccount.com",
            TokenUri = "https://oauth2.googleapis.com/token",
        };

        var provider = new GoogleOAuthTokenProvider(new HttpClient(handler), account);

        var token1 = await provider.GetAccessTokenAsync(CancellationToken.None);
        var token2 = await provider.GetAccessTokenAsync(CancellationToken.None);

        Assert.Equal("token-1", token1);
        Assert.Equal("token-1", token2);
        Assert.Equal(1, callCount);
    }

    private static HttpContent JsonContent(object value) =>
        new StringContent(JsonSerializer.Serialize(value), System.Text.Encoding.UTF8, "application/json");
}

public class FcmPushNotifierTests
{
    [Fact]
    public async Task NotifyAsync_SendsContentFreePayload_WithBearerToken()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;

        var handler = new FakeHttpMessageHandler(request =>
        {
            if (request.RequestUri!.ToString().Contains("oauth2.googleapis.com"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        JsonSerializer.Serialize(new { access_token = "token-1", expires_in = 3600 }),
                        System.Text.Encoding.UTF8,
                        "application/json"),
                };
            }

            capturedRequest = request;
            capturedBody = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}"),
            };
        });

        using var rsa = RSA.Create(2048);
        var account = new GoogleServiceAccount
        {
            ProjectId = "buttons-test",
            PrivateKey = rsa.ExportPkcs8PrivateKeyPem(),
            ClientEmail = "relay@buttons-test.iam.gserviceaccount.com",
            TokenUri = "https://oauth2.googleapis.com/token",
        };

        // The token provider and the notifier share the same fake handler here;
        // the token endpoint and the FCM send endpoint are both faked to return 200.
        var tokenProvider = new GoogleOAuthTokenProvider(new HttpClient(handler), account);
        var notifier = new FcmPushNotifier(
            new HttpClient(handler),
            tokenProvider,
            account,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<FcmPushNotifier>.Instance);

        var pairId = Guid.NewGuid();
        await notifier.NotifyAsync("device-fcm-token", pairId, CancellationToken.None);

        Assert.NotNull(capturedRequest);
        Assert.Contains($"projects/{account.ProjectId}/messages:send", capturedRequest!.RequestUri!.ToString());
        Assert.NotNull(capturedBody);
        Assert.Contains("device-fcm-token", capturedBody);
        Assert.Contains(pairId.ToString(), capturedBody);
        Assert.DoesNotContain("plaintext", capturedBody, StringComparison.OrdinalIgnoreCase);
    }
}

internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(_responder(request));
}
