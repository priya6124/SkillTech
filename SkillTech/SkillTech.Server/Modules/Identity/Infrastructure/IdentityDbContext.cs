using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkillTech.Server.Modules.Identity.Domain;

namespace SkillTech.Server.Modules.Identity.Infrastructure;

public sealed class IdentityDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
        : base(options)
    {
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserRoleScope> UserRoleScopes => Set<UserRoleScope>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema("identity");

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.DisplayName).HasMaxLength(120).IsRequired();
            entity.Property(u => u.TimeZoneId).HasMaxLength(64).IsRequired();
            entity.Property(u => u.TrainerApprovalStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(u => u.TrainerReviewedByUserId).HasMaxLength(450);
            entity.Property(u => u.TrainerRejectionReason).HasMaxLength(500);
        });

        builder.Entity<ApplicationRole>(entity =>
        {
            entity.Property(r => r.Description).HasMaxLength(256);
        });

        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(rt => rt.Id);
            entity.Property(rt => rt.UserId).HasMaxLength(450).IsRequired();
            entity.Property(rt => rt.TokenHash).HasMaxLength(128).IsRequired();
            entity.Property(rt => rt.ReplacedByTokenHash).HasMaxLength(128);
            entity.Property(rt => rt.RevokedReason).HasMaxLength(256);

            entity.HasIndex(rt => rt.TokenHash).IsUnique();
            entity.HasIndex(rt => new { rt.UserId, rt.TokenFamilyId });
        });

        builder.Entity<UserRoleScope>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.UserId).HasMaxLength(450).IsRequired();
            entity.Property(s => s.RoleName).HasMaxLength(64).IsRequired();
            entity.Property(s => s.ScopeType).HasMaxLength(64).IsRequired();
            entity.Property(s => s.ScopeId).HasMaxLength(128).IsRequired();

            entity.HasIndex(s => new { s.UserId, s.RoleName, s.ScopeType, s.ScopeId }).IsUnique();
        });
    }
}
