namespace Buttons.Shared.Contracts;

public sealed record SendMessageRequest(string CiphertextBase64);

public sealed record SendMessageResponse(Guid Id, DateTimeOffset CreatedAt);

public sealed record MessageDto(Guid Id, string CiphertextBase64, DateTimeOffset CreatedAt);
