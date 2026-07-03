using Buttons.Relay.Data;
using Buttons.Relay.Services;
using Buttons.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Buttons.Relay.Endpoints;

public static class PairingEndpoints
{
    private static readonly TimeSpan PairingWindow = TimeSpan.FromMinutes(5);

    public static void MapPairingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/pairs");

        group.MapPost("/", async (CreatePairRequest request, RelayDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.DevicePublicKeyBase64))
            {
                return Results.BadRequest("DevicePublicKeyBase64 is required.");
            }

            var now = DateTimeOffset.UtcNow;
            var pair = new PairRecord
            {
                Id = Guid.NewGuid(),
                PairingCode = TokenGenerator.NewPairingCode(),
                Status = PairRecordStatus.PendingB,
                CreatedAt = now,
                ExpiresAt = now + PairingWindow,
                DeviceAPublicKeyBase64 = request.DevicePublicKeyBase64,
                DeviceAToken = TokenGenerator.NewBearerToken(),
            };

            db.Pairs.Add(pair);
            await db.SaveChangesAsync();

            return Results.Ok(new CreatePairResponse(pair.Id, pair.PairingCode, pair.DeviceAToken, pair.ExpiresAt));
        });

        group.MapPost("/{pairId:guid}/join", async (Guid pairId, JoinPairRequest request, RelayDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.DevicePublicKeyBase64))
            {
                return Results.BadRequest("DevicePublicKeyBase64 is required.");
            }

            await using var transaction = await db.Database.BeginTransactionAsync();

            var pair = await db.Pairs.FirstOrDefaultAsync(p => p.Id == pairId);
            if (pair is null)
            {
                return Results.NotFound();
            }

            if (DateTimeOffset.UtcNow > pair.ExpiresAt && pair.Status == PairRecordStatus.PendingB)
            {
                return Results.Conflict("Pairing code has expired.");
            }

            if (pair.Status != PairRecordStatus.PendingB)
            {
                // Already paired (or otherwise not joinable) -- exactly two slots, no third device.
                return Results.Conflict("This pair already has two devices.");
            }

            if (!string.Equals(pair.PairingCode, request.PairingCode, StringComparison.Ordinal))
            {
                return Results.Conflict("Invalid pairing code.");
            }

            pair.DeviceBPublicKeyBase64 = request.DevicePublicKeyBase64;
            pair.DeviceBToken = TokenGenerator.NewBearerToken();
            pair.Status = PairRecordStatus.Paired;

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Results.Ok(new JoinPairResponse(pair.DeviceBToken, pair.DeviceAPublicKeyBase64));
        });

        group.MapGet("/{pairId:guid}/status", async (Guid pairId, HttpContext context, RelayDbContext db) =>
        {
            var auth = await DeviceAuth.AuthenticateAsync(context, db);
            if (auth is null || auth.Pair.Id != pairId)
            {
                return Results.Unauthorized();
            }

            if (auth.Pair.Status == PairRecordStatus.PendingB && DateTimeOffset.UtcNow > auth.Pair.ExpiresAt)
            {
                return Results.Ok(new PairStatusResponse(PairStatus.Expired, null));
            }

            if (auth.Pair.Status != PairRecordStatus.Paired)
            {
                return Results.Ok(new PairStatusResponse(PairStatus.PendingPeer, null));
            }

            var peerPublicKey = auth.Slot == PairSlot.A
                ? auth.Pair.DeviceBPublicKeyBase64
                : auth.Pair.DeviceAPublicKeyBase64;

            return Results.Ok(new PairStatusResponse(PairStatus.Paired, peerPublicKey));
        });

        app.MapPost("/devices/fcm-token", async (RegisterFcmTokenRequest request, HttpContext context, RelayDbContext db) =>
        {
            var auth = await DeviceAuth.AuthenticateAsync(context, db);
            if (auth is null)
            {
                return Results.Unauthorized();
            }

            if (auth.Slot == PairSlot.A)
            {
                auth.Pair.DeviceAFcmToken = request.FcmToken;
            }
            else
            {
                auth.Pair.DeviceBFcmToken = request.FcmToken;
            }

            await db.SaveChangesAsync();
            return Results.Ok();
        });
    }
}
