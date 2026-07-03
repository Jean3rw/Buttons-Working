namespace Buttons.Relay.Data;

public sealed class MessageRecord
{
    public Guid Id { get; set; }
    public Guid PairId { get; set; }
    public PairSlot SenderSlot { get; set; }
    public required string CiphertextBase64 { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeliveredPendingAckUntil { get; set; }
}
