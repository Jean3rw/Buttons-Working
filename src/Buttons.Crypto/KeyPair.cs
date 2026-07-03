namespace Buttons.Crypto;

public sealed class KeyPair
{
    public byte[] PublicKey { get; }
    public byte[] SecretKey { get; }

    public KeyPair(byte[] publicKey, byte[] secretKey)
    {
        PublicKey = publicKey;
        SecretKey = secretKey;
    }
}
