using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Authentication;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>, IUnitOfWork
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    protected ApplicationDbContext(DbContextOptions options) : base(options) { }

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<ConnectedAccount> ConnectedAccounts => Set<ConnectedAccount>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        builder.Entity<ApplicationUser>().Property(x => x.AvatarObjectKey).HasMaxLength(512);
        builder.Entity<ApplicationRole>().Property(x => x.Description).HasMaxLength(512);

        builder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(x => new { x.RoleId, x.Permission });
            entity.Property(x => x.Permission).HasMaxLength(128);
            entity.HasOne<ApplicationRole>().WithMany().HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ConnectedAccount>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ExternalId).HasMaxLength(128).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(256);
            entity.HasIndex(x => new { x.Provider, x.ExternalId }).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.Provider }).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GameAdmissionTicket>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.GameId).HasMaxLength(17);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsConcurrencyToken();
            entity.Property(x => x.Attempts).IsConcurrencyToken();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.RunId, x.MapIndex, x.GameId }).IsUnique();
            entity.HasOne<CorleonMatch.Domain.Tournaments.Entities.TournamentRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
