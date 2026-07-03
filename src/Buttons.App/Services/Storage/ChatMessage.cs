using SQLite;

namespace Buttons.App.Services.Storage;

public sealed class ChatMessage
{
    [PrimaryKey]
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsMine { get; set; }
    public DateTimeOffset SentAt { get; set; }
}
