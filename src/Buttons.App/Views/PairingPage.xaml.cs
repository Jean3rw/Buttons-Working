using Buttons.App.ViewModels;
using ZXing.Net.Maui;

namespace Buttons.App.Views;

public partial class PairingPage : ContentPage
{
    private readonly PairingViewModel _viewModel;

    public PairingPage(PairingViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CheckForExistingPairingAsync();
    }

    private async void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        var result = e.Results.FirstOrDefault();
        if (result is null)
        {
            return;
        }

        await _viewModel.OnBarcodeScannedAsync(result.Value);
    }
}
