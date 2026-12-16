using CorleonMatch.Domain.Tournaments.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CorleonMatch.Infrastructure.Persistence.Configurations;
public sealed class TournamentRunConfiguration : IEntityTypeConfiguration<TournamentRun>
{
    public void Configure(EntityTypeBuilder<TournamentRun> e)
    {
        e.HasKey(x=>x.Id); e.Property(x=>x.Version).IsConcurrencyToken();
        e.HasIndex(x=>x.ActiveSlot).IsUnique();
        e.Property(x=>x.OwnerUserId).HasMaxLength(450); e.Property(x=>x.Phase).HasMaxLength(32); e.Property(x=>x.Endpoint).HasMaxLength(256);
        e.HasOne<Tournament>().WithMany().HasForeignKey(x=>x.TournamentId).OnDelete(DeleteBehavior.Restrict);
    }
}
