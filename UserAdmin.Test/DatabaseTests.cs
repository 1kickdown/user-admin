using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using UserAdmin.Data;

namespace UserAdmin.Test;

public class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(_postgres.GetConnectionString())
        .UseSnakeCaseNamingConvention()
        .Options);

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();
    public string ConnectionString => _postgres.GetConnectionString();
    public Task StopAsync() => _postgres.StopAsync();
}

public class DatabaseTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private async Task Save(string email)
    {
        await using var db = database.CreateContext();
        db.Users.Add(new User { Name = "Den", Email = email });
        await db.SaveChangesAsync();
    }

    private async Task<PostgresException> SaveExpectingError(string email)
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => Save(email));
        return Assert.IsType<PostgresException>(error.InnerException);
    }

    [Fact]
    public async Task SameEmailTwice_ViolatesUniqueIndex()
    {
        await Save("twice@example.com");

        var error = await SaveExpectingError("twice@example.com");

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal(AppDbContext.EmailIndex, error.ConstraintName);
    }

    [Fact]
    public async Task UppercaseEmail_ViolatesCheck()
    {
        var error = await SaveExpectingError("Upper@Example.com");

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }
}