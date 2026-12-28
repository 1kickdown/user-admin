using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using UserAdmin.Services;

namespace UserAdmin.Pages;

public class ConfirmEmailModel(AccountService accounts) : PageModel
{
    public async Task<IActionResult> OnGetAsync(string? token)
    {
        if (await accounts.ConfirmAsync(token))
        {
            TempData["Success"] = Messages.EmailConfirmed;
        }
        else
        {
            TempData["Info"] = Messages.BadConfirmLink;
        }
        return RedirectToPage("/Index");
    }
}