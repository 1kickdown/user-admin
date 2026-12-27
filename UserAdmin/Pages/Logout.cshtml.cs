using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace UserAdmin.Pages;

public class LogoutModel : PageModel
{
    public void OnGet(bool ended)
    {
        if (ended){
            TempData["Error"] = Messages.SessionEnded;
        }
    }
    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Login");
    }
}