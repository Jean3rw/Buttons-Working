namespace Buttons.Relay.Services;

/// <summary>
/// Sends a content-free "wake up and pull /messages" ping to a device.
/// The default registration is a no-op; wire up a real FCM-backed
/// implementation here once a Firebase project exists (see README, M5).
/// </summary>
public interface IPushNotifier
{
    Task NotifyAsync(string fcmToken, Guid pairId, CancellationToken cancellationToken);
}

public sealed class NoOpPushNotifier : IPushNotifier
{
    private readonly ILogger<NoOpPushNotifier> _logger;

    public NoOpPushNotifier(ILogger<NoOpPushNotifier> logger)
    {
        _logger = logger;
    }

    public Task NotifyAsync(string fcmToken, Guid pairId, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Push notifier not configured; skipping wake ping for pair {PairId}. See README M5.",
            pairId);
        return Task.CompletedTask;
    }
}
