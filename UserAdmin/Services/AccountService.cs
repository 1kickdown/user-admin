using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UserAdmin.Data;
using System.Security.Cryptography;

namespace UserAdmin.Services;

public enum LoginStatus
{
    Success,
    WrongCredentials,
    Blocked
};

public record LoginResult(LoginStatus Status, User? User = null);


public class AccountService(AppDbContext db, IPasswordHasher<User> passwordHasher)
{
    private const int TokenBytes = 32;
    public async Task<User?> RegisterAsync(string name, string email, string password)
    {
        var user = new User
        {
            Name = name.Trim(),
            Email = User.NormalizeEmail(email),
            LastLoginAt = DateTime.UtcNow,
            ConfirmToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenBytes))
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

    public async Task<LoginResult> LoginAsync(string email, string password)
    {
        var cleanEmail = User.NormalizeEmail(email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == cleanEmail);

        if (user is null || !PasswordMatches(user, password))
        {
            return new LoginResult(LoginStatus.WrongCredentials);
        }
        if (user.IsBlocked)
        {
            return new LoginResult(LoginStatus.Blocked);
        }
        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return new LoginResult(LoginStatus.Success, user);
    }

    public async Task<bool> ConfirmAsync(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        var confirmed = await db.Users.Where(u => u.ConfirmToken == token).ExecuteUpdateAsync(set => set
                .SetProperty(u => u.EmailConfirmedAt, DateTime.UtcNow)
                .SetProperty(u => u.ConfirmToken, (string?)null));

        return confirmed == 1;
    }

    private bool PasswordMatches(User user, string password) => passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    private static bool IsDuplicateEmail(DbUpdateException error) => error.InnerException is PostgresException
    {
        SqlState: PostgresErrorCodes.UniqueViolation,
        ConstraintName: AppDbContext.EmailIndex
    };
}