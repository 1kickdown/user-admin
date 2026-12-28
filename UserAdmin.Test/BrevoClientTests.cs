using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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
}