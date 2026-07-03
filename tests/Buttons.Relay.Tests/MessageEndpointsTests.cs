using System.Net;
using System.Net.Http.Json;
using Buttons.Shared.Contracts;
using Xunit;

namespace Buttons.Relay.Tests;

public class MessageEndpointsTests : IClassFixture<RelayApiFactory>
{
    private readonly RelayApiFactory _factory;

    public MessageEndpointsTests(RelayApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient client, string tokenA, string tokenB)> CreatePairedDevicesAsync()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/pairs", new CreatePairRequest("alice-pubkey"));
        var created = await createResponse.Content.ReadFromJsonAsync<CreatePairResponse>();

        var joinResponse = await client.PostAsJsonAsync(
            $"/pairs/{created!.PairId}/join",
            new JoinPairRequest(created.PairingCode, "bob-pubkey"));
        var joined = await joinResponse.Content.ReadFromJsonAsync<JoinPairResponse>();

        return (client, created.DeviceToken, joined!.DeviceToken);
    }

    private static HttpRequestMessage Authed(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Authorization", $"Bearer {token}");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return request;
    }

    [Fact]
    public async Task SendThenFetch_RecipientReceivesOpaqueCiphertext_NotVisibleToSender()
    {
        var (client, tokenA, tokenB) = await CreatePairedDevicesAsync();

        var send = await client.SendAsync(Authed(HttpMethod.Post, "/messages", tokenA,
            new SendMessageRequest("cipher-blob-1")));
        send.EnsureSuccessStatusCode();

        var recipientInbox = await client.SendAsync(Authed(HttpMethod.Get, "/messages", tokenB));
        recipientInbox.EnsureSuccessStatusCode();
        var messages = await recipientInbox.Content.ReadFromJsonAsync<List<MessageDto>>();
        Assert.Single(messages!);
        Assert.Equal("cipher-blob-1", messages![0].CiphertextBase64);

        var senderInbox = await client.SendAsync(Authed(HttpMethod.Get, "/messages", tokenA));
        var senderMessages = await senderInbox.Content.ReadFromJsonAsync<List<MessageDto>>();
        Assert.Empty(senderMessages!);
    }

    [Fact]
    public async Task Ack_RemovesMessageSoItIsNotRedelivered()
    {
        var (client, tokenA, tokenB) = await CreatePairedDevicesAsync();

        await client.SendAsync(Authed(HttpMethod.Post, "/messages", tokenA,
            new SendMessageRequest("cipher-blob-2")));

        var inbox = await client.SendAsync(Authed(HttpMethod.Get, "/messages", tokenB));
        var messages = await inbox.Content.ReadFromJsonAsync<List<MessageDto>>();
        var messageId = messages![0].Id;

        var ack = await client.SendAsync(Authed(HttpMethod.Post, $"/messages/{messageId}/ack", tokenB));
        ack.EnsureSuccessStatusCode();

        var inboxAfterAck = await client.SendAsync(Authed(HttpMethod.Get, "/messages", tokenB));
        var messagesAfterAck = await inboxAfterAck.Content.ReadFromJsonAsync<List<MessageDto>>();
        Assert.Empty(messagesAfterAck!);
    }

    [Fact]
    public async Task SendMessage_WithoutBearerToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/messages", new SendMessageRequest("cipher"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SendMessage_BeforePairingCompletes_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var createResponse = await client.PostAsJsonAsync("/pairs", new CreatePairRequest("alice-pubkey"));
        var created = await createResponse.Content.ReadFromJsonAsync<CreatePairResponse>();

        var response = await client.SendAsync(Authed(HttpMethod.Post, "/messages", created!.DeviceToken,
            new SendMessageRequest("too-early")));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
