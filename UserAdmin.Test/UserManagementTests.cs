using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class UserManagementTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private async Task<Guid> Add(string email, bool blocked = false, bool confirmed = false, DateTime? lastLogin = null)
    {
        await using var db = database.CreateContext();
        var user = new User
        {
            Name = "Den",
            Email = email,
            IsBlocked = blocked,
            EmailConfirmedAt = confirmed ? DateTime.UtcNow : null,
            LastLoginAt = lastLogin
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    private async Task<T> Run<T>(Func<UserManagementService, Task<T>> action)
    {
        await using var db = database.CreateContext();
        return await action(new UserManagementService(db));
    }

    private async Task<User?> Find(Guid id)
    {
        await using var db = database.CreateContext();
        return await db.Users.FindAsync(id);
    }

    [Fact]
    public async Task List_SortsByLastLogin_NeverLoggedInLast()
    {
        var old = await Add("old@example.com", lastLogin: DateTime.UtcNow.AddDays(-2));
        var never = await Add("never@example.com");
        var recent = await Add("recent@example.com", lastLogin: DateTime.UtcNow);

        var users = await Run(service => service.ListAsync());

        var order = users.Select(u => u.Id).Where(id => id == old || id == never || id == recent);
        Assert.Equal([recent, old, never], order);
    }

    [Fact]
    public async Task Block_SetsBlockedForSelectedOnly()
    {
        var selected = await Add("selected@example.com");
        var other = await Add("other@example.com");

        var count = await Run(service => service.BlockAsync([selected]));

        Assert.Equal(1, count);
        Assert.True((await Find(selected))!.IsBlocked);
        Assert.False((await Find(other))!.IsBlocked);
    }

    [Fact]
    public async Task Unblock_ClearsBlocked()
    {
        var id = await Add("unblock@example.com", blocked: true);

        await Run(service => service.UnblockAsync([id]));

        Assert.False((await Find(id))!.IsBlocked);
    }

    [Fact]
    public async Task Delete_RemovesRow_EmailCanRegisterAgain()
    {
        var id = await Add("again@example.com");

        var count = await Run(service => service.DeleteAsync([id]));

        Assert.Equal(1, count);
        Assert.Null(await Find(id));
        await Add("again@example.com");
    }

    [Fact]
    public async Task DeleteUnverified_KeepsActiveAndBlocked()
    {
        var unverified = await Add("unverified@example.com");
        var active = await Add("confirmed@example.com", confirmed: true);
        var blocked = await Add("banned@example.com", blocked: true);

        var count = await Run(service => service.DeleteUnverifiedAsync([unverified, active, blocked]));

        Assert.Equal(1, count);
        Assert.Null(await Find(unverified));
        Assert.NotNull(await Find(active));
        Assert.NotNull(await Find(blocked));
    }

    [Fact]
    public async Task Action_MissingIds_ReturnsActualCount()
    {
        var id = await Add("existing@example.com");

        var count = await Run(service => service.BlockAsync([id, Guid.NewGuid()]));

        Assert.Equal(1, count);
    }
}