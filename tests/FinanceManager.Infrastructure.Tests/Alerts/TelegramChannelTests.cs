using System.Net;
using System.Text.Json;
using FinanceManager.Infrastructure.Alerts;
using Microsoft.Extensions.Configuration;

namespace FinanceManager.Infrastructure.Tests.Alerts;

public class TelegramChannelTests
{
    // Gerçek bir anahtar değil: biçimi taklit eden test değeri.
    private const string FakeToken = "123456:TEST-token-not-real";

    private static (TelegramChannel Channel, RecordingHandler Handler) Create(string? token, string? chatId, HttpStatusCode status = HttpStatusCode.OK, string body = "{\"ok\":true}")
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Telegram:BotToken"] = token, ["Telegram:ChatId"] = chatId })
            .Build();
        var handler = new RecordingHandler(status, body);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.telegram.org/") };
        return (new TelegramChannel(http, config), handler);
    }

    [Theory]
    [InlineData(null, "42")]
    [InlineData(FakeToken, null)]
    [InlineData(" ", "42")]
    public void IsConfigured_RequiresTokenAndChatId(string? token, string? chatId)
    {
        Assert.False(Create(token, chatId).Channel.IsConfigured);
    }

    [Fact]
    public async Task SendAsync_PostsHtmlMessageToChat()
    {
        var (channel, handler) = Create(FakeToken, "42");

        await channel.SendAsync("<b>Merhaba</b>");

        Assert.Equal($"https://api.telegram.org/bot{FakeToken}/sendMessage", handler.LastUri!.AbsoluteUri);
        using var json = JsonDocument.Parse(handler.LastBody!);
        Assert.Equal("42", json.RootElement.GetProperty("chat_id").GetString());
        Assert.Equal("HTML", json.RootElement.GetProperty("parse_mode").GetString());
        Assert.Equal("<b>Merhaba</b>", json.RootElement.GetProperty("text").GetString());
    }

    [Fact]
    public async Task SendAsync_Error_DoesNotLeakTokenInMessage()
    {
        var (channel, _) = Create(FakeToken, "42", HttpStatusCode.BadRequest, "{\"ok\":false,\"description\":\"Bad Request: chat not found\"}");

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => channel.SendAsync("x"));

        Assert.Contains("chat not found", ex.Message);
        Assert.DoesNotContain(FakeToken, ex.Message);
    }

    private sealed class RecordingHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Uri? LastUri { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }
}
