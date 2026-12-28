using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class PasswordResetTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private readonly EmailQueue _emails = new();

    private readonly IConfiguration _configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["App:PublicUrl"] = "https://useradmin.example" })
        .Build();

    private PasswordResetService Service(AppDbContext db) =>
        new(db, new PasswordHasher<User>(), _emails, _configuration);

    private async Task Register(string email)
    {
        await using var db = database.CreateContext();
        await new AccountService(db, new PasswordHasher<User>()).RegisterAsync("Den", email, "old");
    }

    private async Task<LoginStatus> Login(string email, string password)
    {
        await using var db = database.CreateContext();
        return (await new AccountService(db, new PasswordHasher<User>()).LoginAsync(email, password)).Status;
    }

    private Task<EmailMessage> NextEmail() =>
        _emails.ReadAllAsync(CancellationToken.None).FirstAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));

    private async Task<string> RequestToken(string email)
    {
        await using var db = database.CreateContext();
        await Service(db).RequestResetAsync(email);
        return Regex.Match((await NextEmail()).Html, "token=([0-9A-F]+)").Groups[1].Value;
    }

    private async Task<bool> Reset(string? token, string password)
    {
        await using var db = database.CreateContext();
        return await Service(db).ResetPasswordAsync(token, password);
    }

    [Fact]
    public async Task Request_StoresHashForOneHour()
    {
        await Register("hash@example.com");

        var token = await RequestToken("HASH@example.com");

        await using var db = database.CreateContext();
        var user = await db.Users.SingleAsync(u => u.Email == "hash@example.com");
        Assert.NotEqual(token, user.ResetTokenHash);
        Assert.InRange(user.ResetExpiresAt!.Value, DateTime.UtcNow.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));
    }

    [Fact]
    public async Task Request_UnknownEmail_QueuesNothing()
    {
        await using var db = database.CreateContext();
        var marker = new EmailMessage("marker@example.com", "Marker", "");

        await Service(db).RequestResetAsync("nobody@example.com");
        _emails.Enqueue(marker);

        Assert.Equal(marker, await NextEmail());
    }

    [Fact]
    public async Task Reset_ValidToken_ChangesPassword()
    {
        await Register("valid@example.com");
        var token = await RequestToken("valid@example.com");

        Assert.True(await Reset(token, "new"));
        Assert.Equal(LoginStatus.Success, await Login("valid@example.com", "new"));
        Assert.Equal(LoginStatus.WrongCredentials, await Login("valid@example.com", "old"));
    }

    [Fact]
    public async Task Reset_TokenWorksOnce()
    {
        await Register("once@example.com");
        var token = await RequestToken("once@example.com");
        await Reset(token, "first");

        Assert.False(await Reset(token, "second"));
        Assert.False(await Reset(null, "second"));
        Assert.Equal(LoginStatus.Success, await Login("once@example.com", "first"));
    }

    [Fact]
    public async Task Reset_Expired_Fails()
    {
        await Register("late@example.com");
        var token = await RequestToken("late@example.com");
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Email == "late@example.com").ExecuteUpdateAsync(set => set.SetProperty(u => u.ResetExpiresAt, DateTime.UtcNow.AddMinutes(-1)));

        Assert.False(await Reset(token, "new"));
        Assert.Equal(LoginStatus.Success, await Login("late@example.com", "old"));
    }
}