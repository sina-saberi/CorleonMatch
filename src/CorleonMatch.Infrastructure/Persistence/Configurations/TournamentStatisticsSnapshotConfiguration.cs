using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class TournamentStatisticsSnapshotConfiguration : IEntityTypeConfiguration<TournamentStatisticsSnapshot>
{
    public void Configure(EntityTypeBuilder<TournamentStatisticsSnapshot> e)
    {
        e.ToTable("TournamentStatisticsSnapshots");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasMaxLength(64).ValueGeneratedNever();
        e.Property(x => x.FormulaVersion).HasMaxLength(64);
        e.HasIndex(x => new { x.TournamentId, x.CreatedDate, x.CreatedTime });
        e.HasOne<Tournament>().WithMany().HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Restrict);
    }
}
