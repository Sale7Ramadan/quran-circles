using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence.Configurations;

namespace QuranCircles.Data.Persistence;

public sealed class QuranCirclesDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public QuranCirclesDbContext(DbContextOptions<QuranCirclesDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(x => x.UserName).IsRequired();
            user.Property(x => x.NormalizedUserName).IsRequired();
            user.Property(x => x.PasswordHash).IsRequired();
        });

        builder.Entity<IdentityRole<Guid>>(role =>
        {
            role.Property(x => x.Name).IsRequired();
            role.Property(x => x.NormalizedName).IsRequired();
        });

        builder.Entity<IdentityUserRole<Guid>>()
            .HasIndex(x => x.UserId).IsUnique();

        builder.ApplyConfiguration(new UserSessionConfiguration());
        builder.ApplyConfiguration(new RefreshTokenConfiguration());
    }
}
