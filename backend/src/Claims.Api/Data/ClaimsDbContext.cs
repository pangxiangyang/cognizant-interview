using Claims.Api.Auth;
using Claims.Api.Claims;
using Claims.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Data;

/// <summary>
/// One database, with a schema per module, so each module's tables are easy to find and to split out later.
/// </summary>
public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<User> Users => Set<User>();

    protected override void ConfigureConventions(ModelConfigurationBuilder conventions)
    {
        conventions.Properties<decimal>().HavePrecision(18, 2);
        conventions.Properties<ClaimStatus>().HaveConversion<string>().HaveMaxLength(20);
        conventions.Properties<Role>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(user =>
        {
            user.ToTable("Users", "auth");
            user.Property(u => u.Username).HasMaxLength(50);
            user.Property(u => u.DisplayName).HasMaxLength(100);
            user.HasIndex(u => u.Username).IsUnique();
        });

        model.Entity<Policy>(policy =>
        {
            policy.ToTable("Policies", "claims");
            policy.HasKey(p => p.PolicyNumber);
            policy.Property(p => p.PolicyNumber).HasMaxLength(50);
            policy.Property(p => p.Market).HasMaxLength(2);
            policy.Property(p => p.Currency).HasMaxLength(3);
            policy.Property(p => p.Vehicle).HasMaxLength(100);
            policy.HasIndex(p => p.HolderId);
        });

        model.Entity<Claim>(claim =>
        {
            claim.ToTable("Claims", "claims");
            claim.Property(c => c.Id).ValueGeneratedNever();
            claim.Property(c => c.PolicyNumber).HasMaxLength(50);
            claim.Property(c => c.Market).HasMaxLength(2);
            claim.Property(c => c.Currency).HasMaxLength(3);
            claim.Property(c => c.Description).HasMaxLength(2000);
            claim.HasOne<Policy>().WithMany().HasForeignKey(c => c.PolicyNumber).OnDelete(DeleteBehavior.Restrict);
            claim.HasIndex(c => c.ClaimantId);
            claim.HasIndex(c => new { c.Status, c.SubmittedAt });
            claim.HasIndex(c => c.AssignedOfficerId);

            // SQL Server changes this on every update, so two people can't overwrite each other's changes
            claim.Property<byte[]>("RowVersion").IsRowVersion();

            claim.OwnsMany(c => c.History, history =>
            {
                history.ToTable("StatusChanges", "claims");
                history.WithOwner().HasForeignKey("ClaimId");
                history.Property<long>("Id");
                history.HasKey("Id");
                history.Property(h => h.Note).HasMaxLength(2000);
            });
        });
    }
}
