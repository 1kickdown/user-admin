using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UserAdmin.Data;

namespace UserAdmin.Services;

public class PasswordResetService(AppDbContext db, IPasswordHasher<User> passwordHasher, EmailQueue emails, IConfiguration configuration)
{
    private const string Subject = "Reset your password";
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    public async Task RequestResetAsync(string email)
    {
        var cleanEmail = User.NormalizeEmail(email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == cleanEmail);

        if (user is null)
        {
            return;
        }

        var token = SecureToken.New();
        user.ResetTokenHash = SecureToken.Hash(token);
        user.ResetExpiresAt = DateTime.UtcNow + Lifetime;
        await db.SaveChangesAsync();

        var link = $"{configuration["App:PublicUrl"]}/ResetPassword?token={token}";
        emails.Enqueue(new EmailMessage(user.Email, Subject, $"<p><a href=\"{link}\">Set a new password</a></p>"));
    }

    public async Task<bool> ResetPasswordAsync(string? token, string newPassword)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        var tokenHash = SecureToken.Hash(token);
        var user = await db.Users.SingleOrDefaultAsync(u => u.ResetTokenHash == tokenHash && u.ResetExpiresAt > DateTime.UtcNow);

        if (user is null)
        {
            return false;
        }

        user.PasswordHash = passwordHasher.HashPassword(user, newPassword);
        user.ResetTokenHash = null;
        user.ResetExpiresAt = null;
        await db.SaveChangesAsync();
        return true;
    }
}