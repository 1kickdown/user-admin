using Microsoft.EntityFrameworkCore;
using UserAdmin.Data;

namespace UserAdmin.Services;

public class UserManagementService(AppDbContext db)
{
    public Task<List<User>> ListAsync() => db.Users
        .AsNoTracking()
        .OrderBy(u => u.LastLoginAt == null)
        .ThenByDescending(u => u.LastLoginAt)
        .ThenByDescending(u => u.RegisteredAt)
        .ToListAsync();

    public Task<int> BlockAsync(Guid[] ids) => SetBlockedAsync(ids, true);
    public Task<int> UnblockAsync(Guid[] ids) => SetBlockedAsync(ids, false);

    public Task<int> DeleteAsync(Guid[] ids) => Selected(ids).ExecuteDeleteAsync();

    public Task<int> DeleteUnverifiedAsync(Guid[] ids) => Selected(ids)
        .Where(u => !u.IsBlocked && u.EmailConfirmedAt == null)
        .ExecuteDeleteAsync();

    private IQueryable<User> Selected(Guid[] ids) => db.Users.Where(u => ids.Contains(u.Id));

    private Task<int> SetBlockedAsync(Guid[] ids, bool isBlocked) => Selected(ids)
        .ExecuteUpdateAsync(set => set.SetProperty(u => u.IsBlocked, isBlocked));
}