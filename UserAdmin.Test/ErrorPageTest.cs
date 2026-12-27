using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace UserAdmin.Test;

public class ErrorPageTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task DatabaseDown_ShowsServiceUnavailable()
    {
        using var app = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder
                .UseEnvironment("Testing")
                .UseSetting("ConnectionStrings:Default", database.ConnectionString));
        var client = app.CreateClient();
        var page = await client.GetStringAsync("/Login");
        var token = Regex.Match(page, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        await database.StopAsync();

        var response = await client.PostAsync("/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Email"] = "den@example.com",
            ["Input.Password"] = "secret"
        }));

        Assert.Contains("Service is temporarily unavailable.", await response.Content.ReadAsStringAsync());
    }
}