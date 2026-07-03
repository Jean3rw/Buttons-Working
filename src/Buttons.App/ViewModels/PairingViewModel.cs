using Buttons.App.Services.Pairing;
using Buttons.App.Views;
using Buttons.Crypto;

namespace Buttons.App.ViewModels;

public sealed class PairingViewModel : ObservableObject
{
    private readonly PairingService _pairingService;
    private PendingPairing? _pendingPairing;
    private CancellationTokenSource? _pollCts;

    public PairingViewModel(PairingService pairingService)
    {
        _pairingService = pairingService;
        StartPairingCommand = new AsyncRelayCommand(StartPairingAsync);
        ShowScannerCommand = new AsyncRelayCommand(ShowScannerAsync);
    }

    public AsyncRelayCommand StartPairingCommand { get; }
    public AsyncRelayCommand ShowScannerCommand { get; }

    private string _statusMessage = "Pair this device with your other device to start messaging.";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private ImageSource? _qrImageSource;
    public ImageSource? QrImageSource
    {
        get => _qrImageSource;
        set => SetProperty(ref _qrImageSource, value);
    }

    private string? _pairingCodeText;
    public string? PairingCodeText
    {
        get => _pairingCodeText;
        set => SetProperty(ref _pairingCodeText, value);
    }

    private bool _isScanning;
    public bool IsScanning
    {
        get => _isScanning;
        set => SetProperty(ref _isScanning, value);
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public async Task CheckForExistingPairingAsync()
    {
        var existing = await _pairingService.GetExistingPairingAsync();
        if (existing is not null)
        {
            await NavigateToChatAsync(existing);
        }
    }

    private async Task StartPairingAsync()
    {
        IsBusy = true;
        StatusMessage = "Generating pairing code...";
        try
        {
            _pendingPairing = await _pairingService.StartPairingAsync();
            PairingCodeText = _pendingPairing.PairingCode;
            QrImageSource = QrCodeGenerator.Generate(PairingPayload.Encode(_pendingPairing.PairId, _pendingPairing.PairingCode));
            StatusMessage = "Show this to your other device, or have it scan the QR code. Waiting for it to join...";

            _pollCts = new CancellationTokenSource();
            await PollUntilPairedAsync(_pollCts.Token);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Couldn't start pairing: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task PollUntilPairedAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _pendingPairing is not null)
        {
            var established = await _pairingService.PollForPeerAsync(_pendingPairing, ct);
            if (established is not null)
            {
                await NavigateToChatAsync(established);
                return;
            }

            if (DateTimeOffset.UtcNow > _pendingPairing.ExpiresAt)
            {
                StatusMessage = "Pairing code expired. Tap 'Create pairing code' to try again.";
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
    }

    private async Task ShowScannerAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.Camera>();
        }

        if (status != PermissionStatus.Granted)
        {
            StatusMessage = "Camera permission is required to scan a pairing code.";
            return;
        }

        IsScanning = true;
    }

    public async Task OnBarcodeScannedAsync(string payload)
    {
        if (!PairingPayload.TryDecode(payload, out var pairId, out var pairingCode))
        {
            StatusMessage = "That doesn't look like a Buttons pairing code.";
            return;
        }

        IsScanning = false;
        IsBusy = true;
        StatusMessage = "Joining...";
        try
        {
            var established = await _pairingService.JoinAsync(pairId, pairingCode);
            await NavigateToChatAsync(established);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Couldn't join: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static async Task NavigateToChatAsync(EstablishedPairing pairing)
    {
        var safetyCode = MessageCrypto.ComputeSafetyCode(pairing.MyPublicKey, pairing.PeerPublicKey);
        await Shell.Current.GoToAsync(nameof(ChatPage), new Dictionary<string, object>
        {
            ["SafetyCode"] = safetyCode,
        });
    }
}
