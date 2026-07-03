using System.Collections.ObjectModel;
using Buttons.App.Services.Crypto;
using Buttons.App.Services.Pairing;
using Buttons.App.Services.Relay;
using Buttons.App.Services.Storage;
using Buttons.Crypto;

namespace Buttons.App.ViewModels;

[QueryProperty(nameof(SafetyCode), "SafetyCode")]
public sealed class ChatViewModel : ObservableObject
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(3);

    private readonly PairingService _pairingService;
    private readonly RelayApiClient _relayApiClient;
    private readonly LocalMessageStore _localMessageStore;
    private readonly KeyStore _keyStore;

    private EstablishedPairing? _pairing;
    private CancellationTokenSource? _pollCts;

    public ChatViewModel(
        PairingService pairingService,
        RelayApiClient relayApiClient,
        LocalMessageStore localMessageStore,
        KeyStore keyStore)
    {
        _pairingService = pairingService;
        _relayApiClient = relayApiClient;
        _localMessageStore = localMessageStore;
        _keyStore = keyStore;

        SendCommand = new AsyncRelayCommand(SendAsync, () => !string.IsNullOrWhiteSpace(DraftText));
        UnpairCommand = new AsyncRelayCommand(UnpairAsync);
    }

    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public AsyncRelayCommand SendCommand { get; }
    public AsyncRelayCommand UnpairCommand { get; }

    private string _safetyCode = string.Empty;
    public string SafetyCode
    {
        get => _safetyCode;
        set => SetProperty(ref _safetyCode, value);
    }

    private string _draftText = string.Empty;
    public string DraftText
    {
        get => _draftText;
        set
        {
            if (SetProperty(ref _draftText, value))
            {
                SendCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public async Task InitializeAsync()
    {
        _pairing = await _pairingService.GetExistingPairingAsync();
        if (_pairing is null)
        {
            return;
        }

        foreach (var message in await _localMessageStore.GetAllAsync())
        {
            Messages.Add(message);
        }

        _pollCts?.Cancel();
        _pollCts = new CancellationTokenSource();
        _ = PollLoopAsync(_pollCts.Token);
    }

    public void StopPolling() => _pollCts?.Cancel();

    private async Task SendAsync()
    {
        if (_pairing is null || string.IsNullOrWhiteSpace(DraftText))
        {
            return;
        }

        var plaintext = DraftText;
        DraftText = string.Empty;

        var identity = await _keyStore.GetOrCreateIdentityAsync();
        var wireCiphertext = MessageCrypto.Encrypt(plaintext, identity.SecretKey, _pairing.PeerPublicKey);
        await _relayApiClient.SendMessageAsync(_pairing.DeviceToken, wireCiphertext);

        var message = new ChatMessage
        {
            Id = Guid.NewGuid(),
            Text = plaintext,
            IsMine = true,
            SentAt = DateTimeOffset.UtcNow,
        };
        await _localMessageStore.SaveAsync(message);
        Messages.Add(message);
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _pairing is not null)
        {
            try
            {
                var identity = await _keyStore.GetOrCreateIdentityAsync();
                var incoming = await _relayApiClient.FetchMessagesAsync(_pairing.DeviceToken, ct);

                foreach (var wireMessage in incoming)
                {
                    var plaintext = MessageCrypto.Decrypt(wireMessage.CiphertextBase64, identity.SecretKey, _pairing.PeerPublicKey);
                    var chatMessage = new ChatMessage
                    {
                        Id = wireMessage.Id,
                        Text = plaintext,
                        IsMine = false,
                        SentAt = wireMessage.CreatedAt,
                    };
                    await _localMessageStore.SaveAsync(chatMessage);
                    Messages.Add(chatMessage);
                    await _relayApiClient.AckMessageAsync(_pairing.DeviceToken, wireMessage.Id, ct);
                }

            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
                // Transient network/relay failure -- try again on the next tick.
            }

            try
            {
                await Task.Delay(PollInterval, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task UnpairAsync()
    {
        StopPolling();
        _pairingService.Unpair();
        await _localMessageStore.ClearAllAsync();
        Messages.Clear();
        await Shell.Current.GoToAsync("..");
    }
}
