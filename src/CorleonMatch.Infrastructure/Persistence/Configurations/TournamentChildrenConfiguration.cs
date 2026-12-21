using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class TournamentChildrenConfiguration :
    IEntityTypeConfiguration<TournamentParticipant>, IEntityTypeConfiguration<TournamentMap>,
    IEntityTypeConfiguration<TournamentTeam>, IEntityTypeConfiguration<TournamentTeamMember>
{
    public void Configure(EntityTypeBuilder<TournamentParticipant> entity)
    {
        entity.ToTable("TournamentParticipants");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.HasAlternateKey(x => new { x.TournamentId, x.Id });
        entity.HasIndex(x => new { x.TournamentId, x.UserId }).IsUnique();
        entity.HasOne<CorleonMatch.Domain.Players.Player>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<TournamentMap> entity)
    {
        entity.ToTable("TournamentMaps");
        entity.Property(x => x.WarmupMapName).HasMaxLength(128);
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.MapName).HasMaxLength(128).IsRequired();
        entity.HasIndex(x => new { x.TournamentId, x.Order }).IsUnique();
        // Map names are validated by the aggregate; a unique index would prevent swapping map slots in a single save.
    }

    public void Configure(EntityTypeBuilder<TournamentTeam> entity)
    {
        entity.ToTable("TournamentTeams");
        entity.HasKey(x => x.Id);
        entity.HasAlternateKey(x => new { x.TournamentId, x.Id });
        entity.HasIndex(x => new { x.TournamentId, x.Side }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<TournamentTeamMember> entity)
    {
        entity.ToTable("TournamentTeamMembers");
        entity.HasKey(x => new { x.TournamentId, x.ParticipantId });
        entity.HasOne<TournamentParticipant>().WithMany()
            .HasForeignKey(x => new { x.TournamentId, x.ParticipantId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<TournamentTeam>().WithMany()
            .HasForeignKey(x => new { x.TournamentId, x.TeamId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Cascade);
    }
}
