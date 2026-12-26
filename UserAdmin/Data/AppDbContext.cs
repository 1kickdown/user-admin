using Microsoft.EntityFrameworkCore;

namespace UserAdmin.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public const string EmailIndex = "users_email_uniq";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();

        user.HasIndex(u => u.Email).IsUnique().HasDatabaseName(EmailIndex);

        user.ToTable("users", table => table.HasCheckConstraint("users_email_lowercase", "email = lower(email)"));
    }
}