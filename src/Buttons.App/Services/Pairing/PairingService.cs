using Buttons.App.Services.Crypto;
using Buttons.App.Services.Push;
using Buttons.App.Services.Relay;
using Buttons.Shared.Contracts;

namespace Buttons.App.Services.Pairing;

public sealed record PendingPairing(Guid PairId, string PairingCode, string DeviceToken, DateTimeOffset ExpiresAt);

public sealed record EstablishedPairing(Guid PairId, string DeviceToken, byte[] MyPublicKey, byte[] PeerPublicKey);

public sealed class PairingService
{
    private readonly RelayApiClient _relayApiClient;
    private readonly KeyStore _keyStore;
    private readonly FcmService _fcmService;

    public PairingService(RelayApiClient relayApiClient, KeyStore keyStore, FcmService fcmService)
    {
        _relayApiClient = relayApiClient;
        _keyStore = keyStore;
        _fcmService = fcmService;
    }

    /// <summary>Device A: start a pairing session and get back the QR payload to show.</summary>
    public async Task<PendingPairing> StartPairingAsync(CancellationToken ct = default)
    {
        var identity = await _keyStore.GetOrCreateIdentityAsync();
        var created = await _relayApiClient.CreatePairAsync(Convert.ToBase64String(identity.PublicKey), ct);
        return new PendingPairing(created.PairId, created.PairingCode, created.DeviceToken, created.ExpiresAt);
    }

    /// <summary>Device A: call repeatedly (e.g. every 2s) while showing the QR, until Device B joins.</summary>
    public async Task<EstablishedPairing?> PollForPeerAsync(PendingPairing pending, CancellationToken ct = default)
    {
        var identity = await _keyStore.GetOrCreateIdentityAsync();
        var status = await _relayApiClient.GetPairStatusAsync(pending.PairId, pending.DeviceToken, ct);

        if (status.Status != PairStatus.Paired || status.PeerPublicKeyBase64 is null)
        {
            return null;
        }

        var peerPublicKey = Convert.FromBase64String(status.PeerPublicKeyBase64);
        await _keyStore.SavePairingAsync(pending.PairId, pending.DeviceToken, status.PeerPublicKeyBase64);
        await TryRegisterFcmTokenAsync(pending.DeviceToken, ct);
        return new EstablishedPairing(pending.PairId, pending.DeviceToken, identity.PublicKey, peerPublicKey);
    }

    /// <summary>Device B: join using the pairing code scanned/typed from Device A's QR.</summary>
    public async Task<EstablishedPairing> JoinAsync(Guid pairId, string pairingCode, CancellationToken ct = default)
    {
        var identity = await _keyStore.GetOrCreateIdentityAsync();
        var joined = await _relayApiClient.JoinPairAsync(pairId, pairingCode, Convert.ToBase64String(identity.PublicKey), ct);

        await _keyStore.SavePairingAsync(pairId, joined.DeviceToken, joined.PeerPublicKeyBase64);
        await TryRegisterFcmTokenAsync(joined.DeviceToken, ct);
        return new EstablishedPairing(pairId, joined.DeviceToken, identity.PublicKey, Convert.FromBase64String(joined.PeerPublicKeyBase64));
    }

    public async Task<EstablishedPairing?> GetExistingPairingAsync()
    {
        var stored = await _keyStore.GetPairingAsync();
        if (stored is null)
        {
            return null;
        }

        var identity = await _keyStore.GetOrCreateIdentityAsync();
        // FCM tokens can rotate, so re-registering on every app start is correct,
        // not just at initial pairing time.
        await TryRegisterFcmTokenAsync(stored.Value.DeviceToken, CancellationToken.None);
        return new EstablishedPairing(stored.Value.PairId, stored.Value.DeviceToken, identity.PublicKey, stored.Value.PeerPublicKey);
    }

    public void Unpair() => _keyStore.ClearPairing();

    private async Task TryRegisterFcmTokenAsync(string deviceToken, CancellationToken ct)
    {
        try
        {
            var fcmToken = await _fcmService.GetTokenAsync();
            if (!string.IsNullOrEmpty(fcmToken))
            {
                await _relayApiClient.RegisterFcmTokenAsync(deviceToken, fcmToken, ct);
            }
        }
        catch
        {
            // Best-effort: push wake-up is an optimization, not a requirement --
            // foreground polling in ChatViewModel still delivers messages.
        }
    }
}
