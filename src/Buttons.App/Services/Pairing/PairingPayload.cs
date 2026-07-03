using System.Web;

namespace Buttons.App.Services.Pairing;

/// <summary>Encodes/decodes the QR payload shown by the initiating device.</summary>
public static class PairingPayload
{
    public static string Encode(Guid pairId, string pairingCode) =>
        $"buttons://pair?id={pairId}&code={Uri.EscapeDataString(pairingCode)}";

    public static bool TryDecode(string payload, out Guid pairId, out string pairingCode)
    {
        pairId = Guid.Empty;
        pairingCode = string.Empty;

        if (!Uri.TryCreate(payload, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme, "buttons", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var query = HttpUtility.ParseQueryString(uri.Query);
        var idText = query["id"];
        var code = query["code"];

        if (idText is null || code is null || !Guid.TryParse(idText, out pairId))
        {
            return false;
        }

        pairingCode = code;
        return true;
    }
}
