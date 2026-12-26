using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class LoginTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static AccountService Service(AppDbContext db) => new(db, new PasswordHasher<User>());

    private async Task Register(string email)
    {
        await using var db = database.CreateContext();
        await Service(db).RegisterAsync("Den", email, "secret" );
    }

    private async Task<LoginResult> Login(string email, string password)
    {
        await using var db = database.CreateContext();
        return await Service(db).LoginAsync(email, password);
    }

    private async Task Block(string email)
    {
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Email == email ).ExecuteUpdateAsync(set => set.SetProperty(u => u.IsBlocked, true));
    }

    [Fact]
    public async Task Login_EmailWithSpacesAndCaps_Succeeds()
    {
        await Register("caps@example.com");

        var result = await Login("  Caps@Example.COM ", "secret");

        Assert.Equal(LoginStatus.Success, result.Status);
        Assert.Equal("caps@example.com", result.User?.Email);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsWrongCredentials()
    {
        await Register("wrong@example.com");

        var result = await Login("wrong@example.com", "nope");

        Assert.Equal(LoginStatus.WrongCredentials, result.Status);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsWrongCredentials()
    {
        var result = await Login("nobody@example.com", "secret");

        Assert.Equal(LoginStatus.WrongCredentials, result.Status);
    }

    [Fact]
    public async Task Login_Blocked_ReturnsBlocked()
    {
        await Register("blocked@example.com");
        await Block("blocked@example.com");

        var result = await Login("blocked@example.com", "secret");

        Assert.Equal( LoginStatus.Blocked, result.Status );
        Assert.Null( result.User );
    }

    [Fact]
    public async Task Login_Blocked_WrongPassword_ReturnsWrongCredentials()
    {
        await Register("hidden@example.com");
        await Block("hidden@example.com");

        var result = await Login("hidden@example.com", "nope");

        Assert.Equal( LoginStatus.WrongCredentials, result.Status);
    }

    [Fact]
    public async Task Login_Success_SavesLoginTime()
    {
        await Register("time@example.com");
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Email == "time@example.com")
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.LastLoginAt, (DateTime?)null));

        await Login("time@example.com", "secret");

        var user = await db.Users.SingleAsync(u => u.Email == "time@example.com");
        Assert.NotNull(user.LastLoginAt);
    }
}