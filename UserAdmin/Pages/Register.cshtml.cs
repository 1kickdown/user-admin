using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using UserAdmin.Services;

namespace UserAdmin.Pages;

public class RegisterInput
{
    [Required(ErrorMessage = "Enter your name.")]
    [StringLength(100, ErrorMessage = "The name is too long.")]
    public string Name { get; set; } = "";

    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Enter your email.")]
    [EmailAddress(ErrorMessage = "Enter a valid email.")]
    [StringLength(254, ErrorMessage = "The email is too long.")]
    public string Email {get; set; } = "";


    [DataType(DataType.Password)]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    [MinLength(1, ErrorMessage = "Enter a password.")]
    public string Password { get; set;} = "";
}

public class RegisterModel(AccountService accounts, EmailQueue emails, IConfiguration configuration) : PageModel
{
    private const string ConfirmSubject = "Confirm your email";
    [BindProperty]
    public RegisterInput Input { get; set;} = new();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await accounts.RegisterAsync(Input.Name, Input.Email, Input.Password);
        if (user is null)
        {
            TempData["Info"] = Messages.EmailTaken;
            return Page();
        }

        var link = $"{configuration["App:PublicUrl"]}/ConfirmEmail?token={user.ConfirmToken}";
        emails.Enqueue(new EmailMessage(user.Email, ConfirmSubject, $"<p><a href=\"{link}\">Confirm your email</a></p>"));

        await HttpContext.SignInUserAsync(user);
        TempData["Success"] = Messages.Registered;
        return RedirectToPage("/Index");
    }
}