using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace UserAdmin.Test;

public class DataProtectionTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task CookieKeys_AreSavedInDatabase()
    {
        using var app = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder
                .UseEnvironment("Testing")
                .UseSetting("ConnectionStrings:Default", database.ConnectionString));
        await app.CreateClient().GetStringAsync("/Login");

        await using var db = database.CreateContext();
        Assert.NotEmpty(await db.DataProtectionKeys.ToListAsync());
    }
}