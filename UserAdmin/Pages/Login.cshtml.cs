using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using UserAdmin.Services;

namespace UserAdmin.Pages;

public class LoginInput
{
    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Enter your email.")]
    public string Email {get; set; } = "";

    [DataType(DataType.Password)]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    [MinLength(1, ErrorMessage = "Enter a password.")]
    public string Password {get; set; } = "";

    [Display(Name = "Remember me")]
    public bool RememberMe {get; set;}
}

public class LoginModel(AccountService accounts) : PageModel
{
    [BindProperty]
    public LoginInput Input {get; set;} = new();

    public void OnGet(bool ended)
    {
        if (ended)
        {
            TempData["Error"] = Messages.SessionEnded;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await accounts.LoginAsync(Input.Email, Input.Password);
        if (result.User is null)
        {
            TempData["Error"] = result.Status == LoginStatus.Blocked ? Messages.Blocked :  Messages.WrongCredentials;
            return Page();
        }

        await HttpContext.SignInUserAsync(result.User, Input.RememberMe);
        return RedirectToPage("/Index");
    }
}