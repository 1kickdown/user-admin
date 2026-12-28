using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class PasswordPagesTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>, IDisposable
{
    private const string Requested = "If this email is registered, we have sent a reset link to it.";

    private readonly WebApplicationFactory<Program> _app = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder => builder.UseEnvironment("Testing").UseSetting("ConnectionStrings:Default", database.ConnectionString));

    public void Dispose() => _app.Dispose();

    private async Task Register(string email)
    {
        await using var db = database.CreateContext();
        await new AccountService(db, new PasswordHasher<User>()).RegisterAsync("Den", email, "old");
    }

    private async Task<string> CreateToken(string email)
    {
        var emails = new EmailQueue();
        await using var db = database.CreateContext();
        var service = new PasswordResetService( db, new PasswordHasher<User>(), emails, new ConfigurationBuilder().Build());
        await service.RequestResetAsync(email);
        var message = await emails.ReadAllAsync(CancellationToken.None).FirstAsync();
        return Regex.Match(message.Html, "token=([0-9A-F]+)").Groups[1].Value;
    }

    private async Task<string> Submit(string url, string field, string value)
    {
        var client = _app.CreateClient();
        var page = await client.GetStringAsync(url);
        var token = Regex.Match(page, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        var response = await client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            [field] = value
        }));
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task ForgotPassword_SameAnswerForAnyEmail()
    {
        await Register("known@example.com");

        var loginPage = await _app.CreateClient().GetStringAsync("/Login");
        var known = await Submit("/ForgotPassword", "Input.Email", "known@example.com");
        var unknown = await Submit("/ForgotPassword", "Input.Email", "nobody@example.com");

        Assert.Contains("href=\"/ForgotPassword\"", loginPage);
        Assert.Contains(Requested, known);
        Assert.Contains(Requested, unknown);
    }

    [Fact]
    public async Task ResetPage_ChangesPassword()
    {
        await Register("page@example.com");
        var token = await CreateToken("page@example.com");

        var html = await Submit($"/ResetPassword?token={token}", "Input.NewPassword", "new");

        Assert.Contains("Your password has been changed.", html);
        await using var db = database.CreateContext();
        var login = await new AccountService(db, new PasswordHasher<User>()).LoginAsync("page@example.com", "new");
        Assert.Equal(LoginStatus.Success, login.Status);
    }

    [Fact]
    public async Task ResetPage_BadLink_ShowsMessage()
    {
        var html = await Submit("/ResetPassword?token=wrong", "Input.NewPassword", "new");

        Assert.Contains("This reset link is invalid or has expired.", html);
    }
}