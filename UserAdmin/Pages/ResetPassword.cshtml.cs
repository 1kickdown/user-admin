using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using UserAdmin.Services;

namespace UserAdmin.Pages;

public class ResetPasswordInput
{
    [Display(Name = "New password")]
    [DataType(DataType.Password)]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    [MinLength(1, ErrorMessage = "Enter a password.")]
    public string NewPassword {get; set; } = "";
}

public class ResetPasswordModel(PasswordResetService passwords) : PageModel
{
    [BindProperty]
    public ResetPasswordInput Input {get; set;} = new();

    public async Task<IActionResult> OnPostAsync(string? token)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!await passwords.ResetPasswordAsync(token, Input.NewPassword))
        {
            TempData["Info"] = Messages.BadResetLink;
            return RedirectToPage("/ForgotPassword");
        }

        TempData["Success"] = Messages.PasswordChanged;
        return RedirectToPage("/Login");
    }
}