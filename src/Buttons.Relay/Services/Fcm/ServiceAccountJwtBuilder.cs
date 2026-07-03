using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Buttons.Relay.Services.Fcm;

/// <summary>
/// Builds the signed JWT assertion Google's OAuth2 token endpoint expects for
/// the service-account (server-to-server) flow -- see
/// https://developers.google.com/identity/protocols/oauth2/service-account.
/// No external JWT library needed: it's two base64url JSON blobs and an
/// RS256 signature.
/// </summary>
public static class ServiceAccountJwtBuilder
{
    public static string BuildAssertion(GoogleServiceAccount account, string scope, DateTimeOffset now)
    {
        var header = new { alg = "RS256", typ = "JWT" };
        var claims = new
        {
            iss = account.ClientEmail,
            scope,
            aud = account.TokenUri,
            iat = now.ToUnixTimeSeconds(),
            exp = now.AddMinutes(30).ToUnixTimeSeconds(),
        };

        var headerSegment = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(header));
        var claimsSegment = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(claims));
        var unsignedToken = $"{headerSegment}.{claimsSegment}";

        using var rsa = RSA.Create();
        rsa.ImportFromPem(account.PrivateKey);
        var signature = rsa.SignData(Encoding.UTF8.GetBytes(unsignedToken), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        return $"{unsignedToken}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
