using Buttons.Crypto;
using Xunit;

namespace Buttons.Crypto.Tests;

public class MessageCryptoTests
{
    [Fact]
    public void RoundTrip_DecryptsToOriginalPlaintext()
    {
        var alice = MessageCrypto.GenerateKeyPair();
        var bob = MessageCrypto.GenerateKeyPair();

        var wire = MessageCrypto.Encrypt("hey bob, it's alice", alice.SecretKey, bob.PublicKey);
        var plaintext = MessageCrypto.Decrypt(wire, bob.SecretKey, alice.PublicKey);

        Assert.Equal("hey bob, it's alice", plaintext);
    }

    [Fact]
    public void Encrypt_ProducesDifferentCiphertextEachCall()
    {
        var alice = MessageCrypto.GenerateKeyPair();
        var bob = MessageCrypto.GenerateKeyPair();

        var wire1 = MessageCrypto.Encrypt("same message", alice.SecretKey, bob.PublicKey);
        var wire2 = MessageCrypto.Encrypt("same message", alice.SecretKey, bob.PublicKey);

        Assert.NotEqual(wire1, wire2);
    }

    [Fact]
    public void Decrypt_WithWrongSecretKey_Throws()
    {
        var alice = MessageCrypto.GenerateKeyPair();
        var bob = MessageCrypto.GenerateKeyPair();
        var mallory = MessageCrypto.GenerateKeyPair();

        var wire = MessageCrypto.Encrypt("for bob's eyes only", alice.SecretKey, bob.PublicKey);

        Assert.ThrowsAny<Exception>(() =>
            MessageCrypto.Decrypt(wire, mallory.SecretKey, alice.PublicKey));
    }

    [Fact]
    public void Decrypt_TamperedCiphertext_Throws()
    {
        var alice = MessageCrypto.GenerateKeyPair();
        var bob = MessageCrypto.GenerateKeyPair();

        var wire = MessageCrypto.Encrypt("integrity matters", alice.SecretKey, bob.PublicKey);
        var bytes = Convert.FromBase64String(wire);
        bytes[^1] ^= 0xFF;
        var tampered = Convert.ToBase64String(bytes);

        Assert.ThrowsAny<Exception>(() =>
            MessageCrypto.Decrypt(tampered, bob.SecretKey, alice.PublicKey));
    }

    [Fact]
    public void ComputeSafetyCode_IsSymmetricRegardlessOfArgumentOrder()
    {
        var alice = MessageCrypto.GenerateKeyPair();
        var bob = MessageCrypto.GenerateKeyPair();

        var codeAB = MessageCrypto.ComputeSafetyCode(alice.PublicKey, bob.PublicKey);
        var codeBA = MessageCrypto.ComputeSafetyCode(bob.PublicKey, alice.PublicKey);

        Assert.Equal(codeAB, codeBA);
    }

    [Fact]
    public void ComputeSafetyCode_DiffersForDifferentKeyPairs()
    {
        var alice = MessageCrypto.GenerateKeyPair();
        var bob = MessageCrypto.GenerateKeyPair();
        var mallory = MessageCrypto.GenerateKeyPair();

        var codeAliceBob = MessageCrypto.ComputeSafetyCode(alice.PublicKey, bob.PublicKey);
        var codeAliceMallory = MessageCrypto.ComputeSafetyCode(alice.PublicKey, mallory.PublicKey);

        Assert.NotEqual(codeAliceBob, codeAliceMallory);
    }
}
