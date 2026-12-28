using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class ConfirmEmailTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static AccountService Service(AppDbContext db) => new(db, new PasswordHasher<User>());

    private async Task<User> Register(string email)
    {
        await using var db = database.CreateContext();
        var user = await Service(db).RegisterAsync("Den", email, "secret");
        return user!;
    }

    private async Task<bool> Confirm(string? token)
    {
        await using var db = database.CreateContext();
        return await Service(db).ConfirmAsync(token);
    }

    private async Task<User> Load(Guid id)
    {
        await using var db = database.CreateContext();
        return await db.Users.SingleAsync(u => u.Id == id);
    }

    [Fact]
    public async Task Confirm_SetsConfirmed()
    {
        var user = await Register("confirm@example.com");

        Assert.True(await Confirm(user.ConfirmToken));
        Assert.Equal(UserStatus.Active, (await Load(user.Id)).Status);
    }

    [Fact]
    public async Task Confirm_Blocked_StaysBlocked()
    {
        var user = await Register("banned@example.com");
        await using var db = database.CreateContext();
        await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(set => set.SetProperty(u => u.IsBlocked, true));

        await Confirm(user.ConfirmToken);

        var saved = await Load(user.Id);
        Assert.Equal(UserStatus.Blocked, saved.Status);
        Assert.NotNull(saved.EmailConfirmedAt);
    }

    [Fact]
    public async Task Confirm_BadOrUsedToken_ReturnsFalse()
    {
        var user = await Register("used@example.com");
        await Confirm(user.ConfirmToken);
        var confirmedAt = (await Load(user.Id)).EmailConfirmedAt;

        Assert.False(await Confirm(user.ConfirmToken));
        Assert.False(await Confirm("wrong"));
        Assert.False(await Confirm(null));
        Assert.Equal(confirmedAt, (await Load(user.Id)).EmailConfirmedAt);
    }

    [Fact]
    public async Task ConfirmLink_ShowsMessage()
    {
        var user = await Register("link@example.com");
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing").UseSetting("ConnectionStrings:Default", database.ConnectionString));

        var html = await app.CreateClient().GetStringAsync($"/ConfirmEmail?token={user.ConfirmToken}");

        Assert.Contains("Your email is confirmed.", html);
    }
}