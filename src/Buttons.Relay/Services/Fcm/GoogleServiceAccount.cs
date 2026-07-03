using System.Text.Json.Serialization;

namespace Buttons.Relay.Services.Fcm;

/// <summary>Maps the fields Firebase actually gives you in the downloaded
/// service-account JSON (Project settings -> Service accounts -> Generate
/// new private key). Only the fields this app needs are declared here.</summary>
public sealed class GoogleServiceAccount
{
    [JsonPropertyName("project_id")]
    public required string ProjectId { get; init; }

    [JsonPropertyName("private_key")]
    public required string PrivateKey { get; init; }

    [JsonPropertyName("client_email")]
    public required string ClientEmail { get; init; }

    [JsonPropertyName("token_uri")]
    public required string TokenUri { get; init; }
}
