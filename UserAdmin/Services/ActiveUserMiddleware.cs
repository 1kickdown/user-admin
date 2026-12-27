using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using UserAdmin.Data;

namespace UserAdmin.Services;

public class ActiveUserMiddleware(RequestDelegate next)
{
    private const string SessionEndedUrl = "/Login?ended=true";
    private static readonly PathString[] OpenPaths = ["/Login", "/Register", "/Error"];

    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        if (await IsSessionEnded(context, db))
        {
            await context.SignOutAsync();
            context.Response.Redirect(SessionEndedUrl);
            return;
        }
        await next(context);
    }

    private static async Task<bool> IsSessionEnded(HttpContext context, AppDbContext db)
    {   
        var claim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (claim is null || OpenPaths.Any(path => context.Request.Path.StartsWithSegments(path)))
        {
            return false;
        }

        var id = Guid.Parse(claim);
        return !await db.Users.AnyAsync(u => u.Id == id && !u.IsBlocked);
    }
}