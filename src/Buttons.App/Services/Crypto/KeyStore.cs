using Buttons.Crypto;

namespace Buttons.App.Services.Crypto;

/// <summary>
/// Persists this device's identity keypair and pairing state in platform
/// SecureStorage (Android Keystore-backed). One device only ever has one
/// pair; unpairing wipes everything here and starts over.
/// </summary>
public sealed class KeyStore
{
    private const string SecretKeyKey = "identity_secret_key";
    private const string PublicKeyKey = "identity_public_key";
    private const string PairIdKey = "pair_id";
    private const string DeviceTokenKey = "device_token";
    private const string PeerPublicKeyKey = "peer_public_key";

    public async Task<KeyPair> GetOrCreateIdentityAsync()
    {
        var storedSecret = await SecureStorage.Default.GetAsync(SecretKeyKey);
        var storedPublic = await SecureStorage.Default.GetAsync(PublicKeyKey);

        if (storedSecret is not null && storedPublic is not null)
        {
            return new KeyPair(Convert.FromBase64String(storedPublic), Convert.FromBase64String(storedSecret));
        }

        var keyPair = MessageCrypto.GenerateKeyPair();
        await SecureStorage.Default.SetAsync(SecretKeyKey, Convert.ToBase64String(keyPair.SecretKey));
        await SecureStorage.Default.SetAsync(PublicKeyKey, Convert.ToBase64String(keyPair.PublicKey));
        return keyPair;
    }

    public async Task SavePairingAsync(Guid pairId, string deviceToken, string peerPublicKeyBase64)
    {
        await SecureStorage.Default.SetAsync(PairIdKey, pairId.ToString());
        await SecureStorage.Default.SetAsync(DeviceTokenKey, deviceToken);
        await SecureStorage.Default.SetAsync(PeerPublicKeyKey, peerPublicKeyBase64);
    }

    public async Task<(Guid PairId, string DeviceToken, byte[] PeerPublicKey)?> GetPairingAsync()
    {
        var pairId = await SecureStorage.Default.GetAsync(PairIdKey);
        var deviceToken = await SecureStorage.Default.GetAsync(DeviceTokenKey);
        var peerPublicKey = await SecureStorage.Default.GetAsync(PeerPublicKeyKey);

        if (pairId is null || deviceToken is null || peerPublicKey is null)
        {
            return null;
        }

        return (Guid.Parse(pairId), deviceToken, Convert.FromBase64String(peerPublicKey));
    }

    public void ClearPairing()
    {
        SecureStorage.Default.Remove(PairIdKey);
        SecureStorage.Default.Remove(DeviceTokenKey);
        SecureStorage.Default.Remove(PeerPublicKeyKey);
    }
}
