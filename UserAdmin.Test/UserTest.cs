using UserAdmin.Data;

namespace UserAdmin.Test;

public class UserTests
{
    private static User NewUser() => new() { Name = "Den", Email = "den@example.com" };

    [Fact]
    public void Status_NewUser_IsUnverified()
    {
        Assert.Equal(UserStatus.Unverified, NewUser().Status);
    }

    [Fact]
    public void Status_BlockedWinsOverConfirmed()
    {
        var user = NewUser();
        user.EmailConfirmedAt = DateTime.UtcNow;
        user.IsBlocked = true;

        Assert.Equal(UserStatus.Blocked, user.Status);
    }

    [Fact]
    public void Status_UnblockedUnconfirmed_IsUnverified()
    {
        var user = NewUser();
        user.IsBlocked = true;
        user.IsBlocked = false;

        Assert.Equal(UserStatus.Unverified, user.Status);
    }

    [Fact]
    public void NormalizeEmail_TrimsAndLowers()
    {
        Assert.Equal("den@example.com", User.NormalizeEmail("  Den@Example.COM "));
    }
}