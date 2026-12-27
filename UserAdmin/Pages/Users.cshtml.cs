using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Pages;

[Authorize]
public class UsersModel(UserManagementService management) : PageModel
{
    public List<User> Users {get; private set;} = [];

    public async Task OnGetAsync() => Users = await management.ListAsync();

    public async Task<IActionResult> OnPostBlockAsync(Guid[] ids) => Report(Messages.UsersBlocked, await management.BlockAsync(ids));
    public async Task<IActionResult> OnPostUnblockAsync(Guid[] ids) => Report(Messages.UsersUnblocked, await management.UnblockAsync(ids));

    public async Task<IActionResult> OnPostDeleteAsync(Guid[] ids) => Report(Messages.UsersDeleted, await management.DeleteAsync(ids));

    public async Task<IActionResult> OnPostDeleteUnverifiedAsync(Guid[] ids) => Report(Messages.UsersDeleted, await management.DeleteUnverifiedAsync(ids));

    private RedirectToPageResult Report(string action, int count)
    {
        if (count == 0)
        {
            TempData["Info"] = Messages.NothingChanged;
        }
        else
        {
            TempData["Success"] = $"{action}: {count}.";
        }
        return RedirectToPage();
    }
}