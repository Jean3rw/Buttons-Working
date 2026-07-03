namespace Buttons.Shared.Contracts;

public enum PairStatus
{
    PendingPeer = 0,
    Paired = 1,
    Expired = 2,
}

public sealed record CreatePairRequest(string DevicePublicKeyBase64);

public sealed record CreatePairResponse(
    Guid PairId,
    string PairingCode,
    string DeviceToken,
    DateTimeOffset ExpiresAt);

public sealed record JoinPairRequest(string PairingCode, string DevicePublicKeyBase64);

public sealed record JoinPairResponse(
    string DeviceToken,
    string PeerPublicKeyBase64);

public sealed record PairStatusResponse(
    PairStatus Status,
    string? PeerPublicKeyBase64);

public sealed record RegisterFcmTokenRequest(string FcmToken);
