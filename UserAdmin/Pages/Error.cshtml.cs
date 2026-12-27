using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace UserAdmin.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public bool DatabaseUnavailable => IsConnectionError(HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error);

    private static bool IsConnectionError(Exception? error) =>
        error is NpgsqlException { IsTransient: true }
        || (error?.InnerException is { } inner && IsConnectionError(inner));
}