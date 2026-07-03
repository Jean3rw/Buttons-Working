namespace Buttons.Relay.Data;

public enum PairRecordStatus
{
    PendingB = 0,
    Paired = 1,
}

public sealed class PairRecord
{
    public Guid Id { get; set; }
    public required string PairingCode { get; set; }
    public PairRecordStatus Status { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public required string DeviceAPublicKeyBase64 { get; set; }
    public required string DeviceAToken { get; set; }
    public string? DeviceAFcmToken { get; set; }

    public string? DeviceBPublicKeyBase64 { get; set; }
    public string? DeviceBToken { get; set; }
    public string? DeviceBFcmToken { get; set; }
}
