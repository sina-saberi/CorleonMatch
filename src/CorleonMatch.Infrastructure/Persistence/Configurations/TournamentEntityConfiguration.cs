using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class TournamentEntityConfiguration : IEntityTypeConfiguration<Tournament>
{
    public void Configure(EntityTypeBuilder<Tournament> entity)
    {
        entity.ToTable("Tournaments");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.HostUserId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(x => new { x.Status, x.ScheduledDate, x.ScheduledTime });
        // Ongoing is 2. This also protects legacy active tournaments that predate operational run records.
        entity.HasIndex(x=>x.Status).IsUnique().HasFilter("\"Status\" = 2");
        entity.Property(x => x.Version).IsConcurrencyToken();
        entity.OwnsOne(x => x.Configuration, c => c.Ignore(x => x.RecordSourceTv));
        entity.Navigation(x => x.Configuration).IsRequired();
        entity.OwnsOne(x => x.Warmup, c =>
        {
            c.Ignore(x => x.Mode); c.Ignore(x => x.InstantRespawn);
            c.Ignore(x => x.UnlimitedMoney); c.Ignore(x => x.RandomWeapons);
        });
        entity.Navigation(x => x.Warmup).IsRequired();
        entity.PrimitiveCollection<List<string>>("_restrictedWeapons").HasColumnName("RestrictedWeapons");
        entity.PrimitiveCollection<List<string>>("_warmupWeapons").HasColumnName("WarmupWeapons");
        entity.Ignore(x => x.RestrictedWeapons);
        entity.Ignore(x => x.WarmupWeapons);

        entity.HasMany(x => x.Participants).WithOne().HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Cascade);
        entity.HasMany(x => x.Maps).WithOne().HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Cascade);
        entity.HasMany(x => x.Teams).WithOne().HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Cascade);
        entity.HasMany(x => x.TeamMembers).WithOne().HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Cascade);
        foreach (var name in new[] { nameof(Tournament.Participants), nameof(Tournament.Maps), nameof(Tournament.Teams), nameof(Tournament.TeamMembers) })
        {
            entity.Navigation(name).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        }
    }
}
