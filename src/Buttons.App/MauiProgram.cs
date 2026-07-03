using Buttons.App.Services.Crypto;
using Buttons.App.Services.Pairing;
using Buttons.App.Services.Push;
using Buttons.App.Services.Relay;
using Buttons.App.Services.Storage;
using Buttons.App.ViewModels;
using Buttons.App.Views;
using Microsoft.Extensions.Logging;

namespace Buttons.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseBarcodeReader();

        // Point at your deployed Render URL once the relay is hosted; this
        // localhost value only works against a relay running on the same
        // machine (e.g. the Android emulator's host-loopback alias).
        builder.Services.AddHttpClient<RelayApiClient>(client =>
        {
            client.BaseAddress = new Uri("https://10.0.2.2:5001");
        });

        builder.Services.AddSingleton<KeyStore>();
        builder.Services.AddSingleton<LocalMessageStore>();
        builder.Services.AddSingleton<FcmService>();
        builder.Services.AddSingleton<PairingService>();

        builder.Services.AddTransient<PairingViewModel>();
        builder.Services.AddTransient<PairingPage>();
        builder.Services.AddTransient<ChatViewModel>();
        builder.Services.AddTransient<ChatPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
