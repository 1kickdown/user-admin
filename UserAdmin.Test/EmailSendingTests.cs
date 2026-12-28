using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class EmailSendingTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private class SlowBrevo : HttpMessageHandler
    {
        private readonly Channel<string> _bodies = Channel.CreateUnbounded<string>();
        private readonly TaskCompletionSource _answer = new();

        public Task<string> NextEmail() => _bodies.Reader.ReadAsync().AsTask().WaitAsync(Limit);
        public void Answer() => _answer.TrySetResult();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _bodies.Writer.TryWrite(await request.Content!.ReadAsStringAsync(cancellationToken));
            await _answer.Task;
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }
    }

    private WebApplicationFactory<Program> CreateApp(SlowBrevo brevo) => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Default", database.ConnectionString)
            .UseSetting("App:PublicUrl", "https://useradmin.example")
            .UseSetting("Brevo:ApiKey", "test-key")
            .ConfigureTestServices(services => services
                .AddHttpClient<BrevoClient>()
                .ConfigurePrimaryHttpMessageHandler(() => brevo)));

    private static async Task<HttpResponseMessage> Register(WebApplicationFactory<Program> app, string email)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var page = await client.GetStringAsync("/Register");
        var token = Regex.Match(page, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        return await client.PostAsync("/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Name"] = "Den",
            ["Input.Email"] = email,
            ["Input.Password"] = "secret"
        })).WaitAsync(Limit);
    }

    [Fact]
    public async Task Register_QueuesEmail_DoesNotWaitForSend()
    {
        var brevo = new SlowBrevo();
        using var app = CreateApp(brevo);

        var response = await Register(app, "slow@example.com");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var email = await brevo.NextEmail();
        Assert.Contains("slow@example.com", email);
        Assert.Contains("https://useradmin.example/ConfirmEmail?token=", email);
        brevo.Answer();
    }

    [Fact]
    public async Task Register_SendFails_NextEmailStillSent()
    {
        var brevo = new SlowBrevo();
        using var app = CreateApp(brevo);
        brevo.Answer();

        await Register(app, "first@example.com");
        await Register(app, "second@example.com");

        Assert.Contains("first@example.com", await brevo.NextEmail());
        Assert.Contains("second@example.com", await brevo.NextEmail());
    }
}