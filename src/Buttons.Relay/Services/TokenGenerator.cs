using System.Security.Cryptography;

namespace Buttons.Relay.Services;

public static class TokenGenerator
{
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no 0/O/1/I

    public static string NewBearerToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    /// <summary>Short human-typable pairing code, e.g. "K7QX-9F2M".</summary>
    public static string NewPairingCode()
    {
        Span<char> chars = stackalloc char[8];
        for (int i = 0; i < chars.Length; i++)
        {
            chars[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        }
        return $"{new string(chars[..4])}-{new string(chars[4..])}";
    }
}
