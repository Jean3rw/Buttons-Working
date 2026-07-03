using SQLite;

namespace Buttons.App.Services.Storage;

/// <summary>On-device decrypted chat history. Only ever holds plaintext the
/// user has already seen -- nothing here is ever sent anywhere.</summary>
public sealed class LocalMessageStore
{
    private readonly SQLiteAsyncConnection _connection;

    public LocalMessageStore()
    {
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "chat.db3");
        _connection = new SQLiteAsyncConnection(dbPath);
        _connection.CreateTableAsync<ChatMessage>().Wait();
    }

    public Task<int> SaveAsync(ChatMessage message) => _connection.InsertOrReplaceAsync(message);

    public Task<List<ChatMessage>> GetAllAsync() =>
        _connection.Table<ChatMessage>().OrderBy(m => m.SentAt).ToListAsync();

    public Task<int> ClearAllAsync() => _connection.DeleteAllAsync<ChatMessage>();
}
