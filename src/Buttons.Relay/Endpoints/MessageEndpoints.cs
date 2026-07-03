using Buttons.Relay.Data;
using Buttons.Relay.Services;
using Buttons.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Buttons.Relay.Endpoints;

public static class MessageEndpoints
{
    private static readonly TimeSpan AckGrace = TimeSpan.FromMinutes(2);

    public static void MapMessageEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/messages");

        group.MapPost("/", async (
            SendMessageRequest request,
            HttpContext context,
            RelayDbContext db,
            IPushNotifier pushNotifier) =>
        {
            var auth = await DeviceAuth.AuthenticateAsync(context, db);
            if (auth is null)
            {
                return Results.Unauthorized();
            }

            if (auth.Pair.Status != PairRecordStatus.Paired)
            {
                return Results.Conflict("Pair is not fully established yet.");
            }

            if (string.IsNullOrEmpty(request.CiphertextBase64))
            {
                return Results.BadRequest("CiphertextBase64 is required.");
            }

            var message = new MessageRecord
            {
                Id = Guid.NewGuid(),
                PairId = auth.Pair.Id,
                SenderSlot = auth.Slot,
                CiphertextBase64 = request.CiphertextBase64,
                CreatedAt = DateTimeOffset.UtcNow,
            };

            db.Messages.Add(message);
            await db.SaveChangesAsync();

            var recipientFcmToken = auth.Slot == PairSlot.A
                ? auth.Pair.DeviceBFcmToken
                : auth.Pair.DeviceAFcmToken;

            if (!string.IsNullOrEmpty(recipientFcmToken))
            {
                await pushNotifier.NotifyAsync(recipientFcmToken, auth.Pair.Id, context.RequestAborted);
            }

            return Results.Ok(new SendMessageResponse(message.Id, message.CreatedAt));
        });

        group.MapGet("/", async (HttpContext context, RelayDbContext db) =>
        {
            var auth = await DeviceAuth.AuthenticateAsync(context, db);
            if (auth is null)
            {
                return Results.Unauthorized();
            }

            var now = DateTimeOffset.UtcNow;
            // Ordered client-side: SQLite can't translate ORDER BY over DateTimeOffset,
            // and a pair's inbox is small enough that this is not a concern.
            var inbox = (await db.Messages
                .Where(m => m.PairId == auth.Pair.Id && m.SenderSlot != auth.Slot)
                .ToListAsync())
                .OrderBy(m => m.CreatedAt)
                .ToList();

            foreach (var message in inbox)
            {
                message.DeliveredPendingAckUntil = now + AckGrace;
            }
            await db.SaveChangesAsync();

            var dtos = inbox.Select(m => new MessageDto(m.Id, m.CiphertextBase64, m.CreatedAt));
            return Results.Ok(dtos);
        });

        group.MapPost("/{messageId:guid}/ack", async (Guid messageId, HttpContext context, RelayDbContext db) =>
        {
            var auth = await DeviceAuth.AuthenticateAsync(context, db);
            if (auth is null)
            {
                return Results.Unauthorized();
            }

            var message = await db.Messages.FirstOrDefaultAsync(m =>
                m.Id == messageId && m.PairId == auth.Pair.Id && m.SenderSlot != auth.Slot);

            if (message is not null)
            {
                db.Messages.Remove(message);
                await db.SaveChangesAsync();
            }

            // Idempotent: acking an already-removed message is not an error.
            return Results.Ok();
        });
    }
}
