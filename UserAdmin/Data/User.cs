namespace UserAdmin.Data;

public enum UserStatus { 
    Unverified, 
    Active, 
    Blocked 
}

public class User
{
    public Guid Id {get; set;}
    public required string Name { get; set; }
    public required string Email {get; set; }
    public string PasswordHash {get; set;} = "" ;
    public bool IsBlocked {get; set; }
    public DateTime? EmailConfirmedAt {get; set;} 
    public DateTime RegisteredAt {get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt {get; set; }
    public string? ConfirmToken { get; set; }
    public string? ResetTokenHash {get; set; }
    public DateTime? ResetExpiresAt {get; set;}

    public UserStatus Status => IsBlocked ? UserStatus.Blocked : EmailConfirmedAt is null ? UserStatus.Unverified : UserStatus.Active;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}