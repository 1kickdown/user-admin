using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using UserAdmin.Data;
using UserAdmin.Services;

namespace UserAdmin.Pages;

[Authorize]
public class UsersModel(UserManagementService management) : PageModel
{
    public List<User> Users { get; private set; } = [];

    public async Task OnGetAsync() => Users = await management.ListAsync();
}