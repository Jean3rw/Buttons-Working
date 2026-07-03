using Sodium;

namespace Buttons.Crypto;

/// <summary>
/// Wraps libsodium's crypto_box (X25519 + XSalsa20-Poly1305). Wire format is
/// base64(nonce[24] || ciphertext+tag). No ratchet: a compromised secret key
/// exposes all past/future traffic for the pair (see M6b in the project plan).
/// </summary>
public static class MessageCrypto
{
    private const int NonceBytes = 24;

    public static KeyPair GenerateKeyPair()
    {
        var kp = PublicKeyBox.GenerateKeyPair();
        return new KeyPair(kp.PublicKey, kp.PrivateKey);
    }

    public static string Encrypt(string plaintext, byte[] mySecretKey, byte[] theirPublicKey)
    {
        var nonce = SodiumCore.GetRandomBytes(NonceBytes);
        var messageBytes = System.Text.Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = PublicKeyBox.Create(messageBytes, nonce, mySecretKey, theirPublicKey);

        var combined = new byte[nonce.Length + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
        Buffer.BlockCopy(ciphertext, 0, combined, nonce.Length, ciphertext.Length);
        return Convert.ToBase64String(combined);
    }

    public static string Decrypt(string wireValue, byte[] mySecretKey, byte[] theirPublicKey)
    {
        var combined = Convert.FromBase64String(wireValue);
        if (combined.Length < NonceBytes)
        {
            throw new ArgumentException("Ciphertext too short to contain a nonce.", nameof(wireValue));
        }

        var nonce = new byte[NonceBytes];
        var ciphertext = new byte[combined.Length - NonceBytes];
        Buffer.BlockCopy(combined, 0, nonce, 0, NonceBytes);
        Buffer.BlockCopy(combined, NonceBytes, ciphertext, 0, ciphertext.Length);

        var plaintextBytes = PublicKeyBox.Open(ciphertext, nonce, mySecretKey, theirPublicKey);
        return System.Text.Encoding.UTF8.GetString(plaintextBytes);
    }

    /// <summary>
    /// Short digit string derived from both public keys, for out-of-band
    /// visual comparison by the two users right after pairing.
    /// </summary>
    public static string ComputeSafetyCode(byte[] publicKeyA, byte[] publicKeyB)
    {
        var ordered = CompareByteArrays(publicKeyA, publicKeyB) <= 0
            ? (publicKeyA, publicKeyB)
            : (publicKeyB, publicKeyA);

        var combined = new byte[ordered.Item1.Length + ordered.Item2.Length];
        Buffer.BlockCopy(ordered.Item1, 0, combined, 0, ordered.Item1.Length);
        Buffer.BlockCopy(ordered.Item2, 0, combined, ordered.Item1.Length, ordered.Item2.Length);

        var hash = System.Security.Cryptography.SHA256.HashData(combined);
        ulong value = BitConverter.ToUInt64(hash, 0);
        var digits = (value % 1_000_000_000_000UL).ToString("D12");
        return string.Join(" ", Chunk(digits, 4));
    }

    private static IEnumerable<string> Chunk(string s, int size)
    {
        for (int i = 0; i < s.Length; i += size)
        {
            yield return s.Substring(i, Math.Min(size, s.Length - i));
        }
    }

    private static int CompareByteArrays(byte[] a, byte[] b)
    {
        int len = Math.Min(a.Length, b.Length);
        for (int i = 0; i < len; i++)
        {
            if (a[i] != b[i])
            {
                return a[i].CompareTo(b[i]);
            }
        }
        return a.Length.CompareTo(b.Length);
    }
}
