using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class BrevoClientTests
{
    private static readonly EmailMessage Message = new("den@example.com", "Hello", "<p>Hi</p>");

    private class FakeBrevo(HttpStatusCode status) : HttpMessageHandler
    {
        public string? Url { get; private set; }
        public string? ApiKey { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri?.ToString();
            ApiKey = request.Headers.GetValues("api-key").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status);
        }
    }

    private static BrevoClient Client(FakeBrevo brevo, string apiKey = "test-key") => new(
        new HttpClient(brevo),
        Options.Create(new BrevoOptions { ApiKey = apiKey, SenderEmail = "sender@example.com" }),
        NullLogger<BrevoClient>.Instance);

    [Fact]
    public async Task Send_PostsMessageWithKey()
    {
        var brevo = new FakeBrevo(HttpStatusCode.Created);

        await Client(brevo).SendAsync(Message);

        Assert.Equal("https://api.brevo.com/v3/smtp/email", brevo.Url);
        Assert.Equal("test-key", brevo.ApiKey);
        Assert.Contains("\"email\":\"den@example.com\"", brevo.Body);
        Assert.Contains("\"email\":\"sender@example.com\"", brevo.Body);
    }

    [Fact]
    public async Task Send_WithoutKey_DoesNotCallBrevo()
    {
        var brevo = new FakeBrevo(HttpStatusCode.Created);

        await Client(brevo, apiKey: "").SendAsync(Message);

        Assert.Null(brevo.Url);
    }

    [Fact]
    public async Task Send_RejectedByBrevo_Throws()
    {
        var brevo = new FakeBrevo(HttpStatusCode.Unauthorized);

        await Assert.ThrowsAsync<HttpRequestException>(() => Client(brevo).SendAsync(Message));
    }

    private class ListLogger : ILogger<BrevoClient>
    {
        public List<string> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Entries.Add(formatter(state, exception));
    }

    [Fact]
    public async Task Send_WithoutKey_DoesNotLogBody()
    {
        var log = new ListLogger();
        var client = new BrevoClient(new HttpClient(), Options.Create(new BrevoOptions()), log);

        await client.SendAsync(Message with { Html = "/ConfirmEmail?token=secret-token" });

        Assert.DoesNotContain("secret-token", Assert.Single(log.Entries));
    }
}