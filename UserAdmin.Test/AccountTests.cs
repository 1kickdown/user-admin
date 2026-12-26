using Microsoft.AspNetCore.Identity;
using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Test;

public class AccountTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private async Task<User?> Register(string email, string password = "secret")
    {
        await using var db = database.CreateContext();
        var service = new AccountService(db, new PasswordHasher<User>());
        return await service.RegisterAsync(" Den ", email, password);
    }

    [Fact]
    public async Task Register_SavesCleanEmailAndHashedPassword()
    {
        var user = await Register("  New@Example.COM ");

        Assert.NotNull(user);
        Assert.Equal("Den", user.Name);
        Assert.Equal("new@example.com", user.Email);
        Assert.NotEqual("secret", user.PasswordHash);
        Assert.Equal(UserStatus.Unverified, user.Status);
    }

    [Fact]
    public async Task Register_OneCharPassword_Succeeds()
    {
        Assert.NotNull(await Register("short@example.com", "1"));
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsNull()
    {
        await Register("taken@example.com");

        Assert.Null(await Register("TAKEN@example.com"));
    }

    [Fact]
    public async Task Register_ParallelSameEmail_CreatesOneUser()
    {
        var attempts = Enumerable.Range(0, 5).Select(_ => Register("race@example.com"));

        var results = await Task.WhenAll(attempts);

        Assert.Single(results, user => user is not null);
    }
}