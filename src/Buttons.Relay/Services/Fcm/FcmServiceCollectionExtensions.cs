using System.Text.Json;
using Buttons.Relay.Services;

namespace Buttons.Relay.Services.Fcm;

public static class FcmServiceCollectionExtensions
{
    /// <summary>
    /// Registers the real FCM push notifier if a Firebase service account is
    /// configured (via Fcm:ServiceAccountJson, a raw JSON secret, or
    /// Fcm:ServiceAccountJsonPath, a file path -- see README M5). Falls back
    /// to the no-op notifier otherwise, so the relay runs fine without a
    /// Firebase project.
    /// </summary>
    public static IServiceCollection AddPushNotifier(this IServiceCollection services, IConfiguration configuration)
    {
        var json = configuration["Fcm:ServiceAccountJson"];
        var path = configuration["Fcm:ServiceAccountJsonPath"];

        if (string.IsNullOrWhiteSpace(json) && !string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            json = File.ReadAllText(path);
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            services.AddSingleton<IPushNotifier, NoOpPushNotifier>();
            return services;
        }

        var account = JsonSerializer.Deserialize<GoogleServiceAccount>(json)
            ?? throw new InvalidOperationException("Fcm service account JSON could not be parsed.");

        services.AddSingleton(account);
        services.AddHttpClient<GoogleOAuthTokenProvider>();
        services.AddHttpClient<IPushNotifier, FcmPushNotifier>();
        return services;
    }
}
