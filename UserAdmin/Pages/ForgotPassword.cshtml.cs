using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using UserAdmin.Services;

namespace UserAdmin.Pages;

public class ForgotPasswordInput
{
    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Enter your email.")]
    [EmailAddress(ErrorMessage = "Enter a valid email.")]
    public string Email { get; set;} = "";

}

public class ForgotPasswordModel(PasswordResetService passwords) : PageModel
{
    [BindProperty]
    public ForgotPasswordInput Input {get; set; } = new();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        await passwords.RequestResetAsync(Input.Email);
        TempData["Info"] = Messages.ResetRequested;
        return RedirectToPage("/Login");
    }

}