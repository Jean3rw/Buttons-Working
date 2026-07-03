using QRCoder;

namespace Buttons.App.Services.Pairing;

/// <summary>Renders a pairing payload as a QR code image. Uses QRCoder's
/// PngByteQRCode, which is pure managed code (no System.Drawing dependency),
/// so it works on Android without extra native imaging packages.</summary>
public static class QrCodeGenerator
{
    public static ImageSource Generate(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        var pngQrCode = new PngByteQRCode(data);
        var pngBytes = pngQrCode.GetGraphic(20);
        return ImageSource.FromStream(() => new MemoryStream(pngBytes));
    }
}
