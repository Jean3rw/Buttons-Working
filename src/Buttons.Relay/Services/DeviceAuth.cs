using Buttons.Relay.Data;
using Microsoft.EntityFrameworkCore;

namespace Buttons.Relay.Services;

public sealed record AuthenticatedDevice(PairRecord Pair, PairSlot Slot);

/// <summary>
/// Resolves the bearer token on a request to the (pair, slot) it belongs to.
/// Not ASP.NET Core's full authentication pipeline on purpose: there is exactly
/// one credential type (a per-device token minted at pairing time), so a plain
/// lookup helper is simpler than a custom AuthenticationHandler.
/// </summary>
public static class DeviceAuth
{
    public static async Task<AuthenticatedDevice?> AuthenticateAsync(HttpContext context, RelayDbContext db)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = header["Bearer ".Length..].Trim();
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        var pair = await db.Pairs
            .FirstOrDefaultAsync(p => p.DeviceAToken == token || p.DeviceBToken == token);

        if (pair is null)
        {
            return null;
        }

        var slot = pair.DeviceAToken == token ? PairSlot.A : PairSlot.B;
        return new AuthenticatedDevice(pair, slot);
    }
}
