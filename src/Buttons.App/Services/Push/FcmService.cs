namespace Buttons.App.Services.Push;

/// <summary>
/// Registers this device for Firebase Cloud Messaging wake-up pings. Not
/// wired to a real Firebase project yet (M5) -- see README for the setup
/// steps (create a free Firebase project, add google-services.json, add
/// Plugin.Firebase.CloudMessaging). Until then the app falls back to
/// foreground polling in ChatViewModel.
/// </summary>
public sealed class FcmService
{
    public event Action<string /* pairId */>? WakeReceived;

    public Task<string?> GetTokenAsync()
    {
        // TODO(M5): return Plugin.Firebase.CloudMessaging's current token
        // once the Firebase project + google-services.json are in place.
        return Task.FromResult<string?>(null);
    }

    internal void RaiseWakeReceived(string pairId) => WakeReceived?.Invoke(pairId);
}
