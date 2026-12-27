using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace UserAdmin.Test;

public class ActiveUserTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>, IDisposable
{
    private readonly WebApplicationFactory<Program> _app = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Default", database.ConnectionString));

    public void Dispose() => _app.Dispose();

    private HttpClient CreateClient() =>
        _app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<HttpClient> SignUp(string email)
    {
        var client = CreateClient();
        var page = await client.GetStringAsync("/Register");
        var token = Regex.Match(page, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        await client.PostAsync("/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Name"] = "Den",
            ["Input.Email"] = email,
            ["Input.Password"] = "secret"
        }));
        return client;
    }

    private static async Task<string> GetToken(HttpClient client)
    {
        var page = await client.GetStringAsync("/Users");
        return Regex.Match(page, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
    }

    private static Task<HttpResponseMessage> PostAction(HttpClient client, string action, string token, Guid id) =>
        client.PostAsync($"/Users?handler={action}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["ids"] = id.ToString()
        }));

    private async Task<Guid> IdOf(string email)
    {
        await using var db = database.CreateContext();
        return await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
    }

    [Fact]
    public async Task Block_Self_RedirectsToLogin()
    {
        var client = await SignUp("self@example.com");
        var token = await GetToken(client);

        await PostAction(client, "Block", token, await IdOf("self@example.com"));
        var response = await client.GetAsync("/Users");

        Assert.Equal("/Login?ended=true", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Blocked_PostAction_IsNotExecuted()
    {
        var client = await SignUp("intruder@example.com");
        await SignUp("victim@example.com");
        var token = await GetToken(client);
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Email == "intruder@example.com")
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.IsBlocked, true));

        await PostAction(client, "Delete", token, await IdOf("victim@example.com"));

        Assert.True(await db.Users.AnyAsync(u => u.Email == "victim@example.com"));
    }

    [Fact]
    public async Task Anonymous_Users_RedirectsToLogin()
    {
        var response = await CreateClient().GetAsync("/Users");

        Assert.Contains("/Login?ReturnUrl=", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task SignedIn_Users_Opens()
    {
        var client = await SignUp("active@example.com");

        var response = await client.GetAsync("/Users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SignedIn_Users_ListsAccounts()
    {
        var client = await SignUp("listed@example.com");

        var html = await client.GetStringAsync("/Users");

        Assert.Contains("listed@example.com", html);
    }

    [Fact]
    public async Task Blocked_AnyRequest_RedirectsToLogin()
    {
        var client = await SignUp("kicked@example.com");
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Email == "kicked@example.com")
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.IsBlocked, true));

        var response = await client.GetAsync("/Users");

        Assert.Equal("/Login?ended=true", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Deleted_AnyRequest_RedirectsToLogin()
    {
        var client = await SignUp("removed@example.com");
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Email == "removed@example.com").ExecuteDeleteAsync();

        var response = await client.GetAsync("/");

        Assert.Equal("/Login?ended=true", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task SessionEnded_ShowsMessage()
    {
        var html = await CreateClient().GetStringAsync("/Login?ended=true");

        Assert.Contains("Your account was blocked or deleted.", html);
    }
}