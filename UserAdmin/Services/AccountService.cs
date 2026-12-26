using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UserAdmin.Data;

namespace UserAdmin.Services;

public class AccountService(AppDbContext db, IPasswordHasher<User> passwordHasher)
{
    public async Task<User?> RegisterAsync(string name, string email, string password)
    {
        var user = new User
        {
            Name = name.Trim(),
            Email = User.NormalizeEmail(email),
            LastLoginAt = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(user, password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException error) when (IsDuplicateEmail(error))
        {
            return null;
        }
        return user;
    }

    private static bool IsDuplicateEmail(DbUpdateException error) => error.InnerException is PostgresException
    {
        SqlState: PostgresErrorCodes.UniqueViolation,
        ConstraintName: AppDbContext.EmailIndex
    };
}