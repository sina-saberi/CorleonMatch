using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class MatchConfiguration :
    IEntityTypeConfiguration<MapMatch>, IEntityTypeConfiguration<MatchAttempt>,
    IEntityTypeConfiguration<MatchPlayer>, IEntityTypeConfiguration<MatchCapture>,
    IEntityTypeConfiguration<MatchArtifact>, IEntityTypeConfiguration<MatchAnalysisRevision>,
    IEntityTypeConfiguration<MatchRound>, IEntityTypeConfiguration<MatchPlayerResult>
{
    public void Configure(EntityTypeBuilder<MapMatch> e)
    {
        e.ToTable("MapMatches");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.HasAlternateKey(x => new { x.TournamentId, x.Id });
        e.HasIndex(x => new { x.TournamentId, x.TournamentMapId }).IsUnique();
        e.Property(x => x.MapName).HasMaxLength(128);
        e.Property(x => x.MapSha256).HasMaxLength(64);
        e.Property(x => x.Version).IsConcurrencyToken();
        e.HasOne<TournamentMap>().WithMany()
            .HasForeignKey(x => new { x.TournamentId, x.TournamentMapId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MatchAttempt> e)
    {
        e.ToTable("MatchAttempts", t => t.HasCheckConstraint("CK_MatchAttempts_Number", "\"AttemptNumber\" > 0"));
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.HasAlternateKey(x => new { x.MapMatchId, x.Id });
        e.HasIndex(x => new { x.MapMatchId, x.AttemptNumber }).IsUnique();
        e.HasIndex(x => new { x.MapMatchId, x.TournamentRunId, x.AttemptNumber });
        e.Property(x => x.TerminationReason).HasMaxLength(512);
        e.HasOne<MapMatch>().WithMany().HasForeignKey(x => new { x.TournamentId, Id = x.MapMatchId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<TournamentRun>().WithMany().HasForeignKey(x => new { x.TournamentId, Id = x.TournamentRunId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MatchPlayer> e)
    {
        e.ToTable("MatchPlayers");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.HasAlternateKey(x => new { x.MapMatchId, x.Id });
        e.HasIndex(x => new { x.MapMatchId, x.TournamentParticipantId }).IsUnique();
        e.HasIndex(x => x.UserId);
        e.Property(x => x.UserId).HasMaxLength(450);
        e.Property(x => x.DisplayName).HasMaxLength(256);
        e.Property(x => x.SteamId64).HasMaxLength(20);
        e.HasOne<MapMatch>().WithMany().HasForeignKey(x => new { x.TournamentId, Id = x.MapMatchId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<TournamentParticipant>().WithMany().HasForeignKey(x => new { x.TournamentId, Id = x.TournamentParticipantId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<TournamentTeam>().WithMany().HasForeignKey(x => new { x.TournamentId, Id = x.TournamentTeamId })
            .HasPrincipalKey(x => new { x.TournamentId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MatchCapture> e)
    {
        e.ToTable("MatchCaptures");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.HasAlternateKey(x => new { x.MapMatchId, x.Id });
        e.HasIndex(x => new { x.MatchAttemptId, x.ManifestSha256 }).IsUnique();
        e.Property(x => x.ManifestSha256).HasMaxLength(64);
        e.HasOne<MatchAttempt>().WithMany().HasForeignKey(x => new { x.MapMatchId, Id = x.MatchAttemptId })
            .HasPrincipalKey(x => new { x.MapMatchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MatchArtifact> e)
    {
        e.ToTable("MatchArtifacts", t =>
        {
            t.HasCheckConstraint("CK_MatchArtifacts_Bytes", "\"Bytes\" > 0");
            t.HasCheckConstraint("CK_MatchArtifacts_Ordinal", "\"Ordinal\" >= 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.HasIndex(x => new { x.MatchCaptureId, x.Role, x.Ordinal }).IsUnique();
        e.Property(x => x.ObjectKey).HasMaxLength(1024);
        e.Property(x => x.Sha256).HasMaxLength(64);
        e.Property(x => x.ContentType).HasMaxLength(128);
        e.HasOne<MatchCapture>().WithMany().HasForeignKey(x => x.MatchCaptureId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MatchAnalysisRevision> e)
    {
        e.ToTable("MatchAnalysisRevisions");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.HasAlternateKey(x => new { x.MapMatchId, x.Id });
        e.HasIndex(x => new { x.MatchCaptureId, x.InputFingerprint, x.ExtractorVersion, x.SchemaVersion, x.PolicyVersion }).IsUnique();
        e.HasIndex(x => x.Status);
        e.Property(x => x.InputFingerprint).HasMaxLength(64);
        e.Property(x => x.ExtractorVersion).HasMaxLength(64);
        e.Property(x => x.PolicyVersion).HasMaxLength(64);
        e.Property(x => x.ResultObjectKey).HasMaxLength(1024);
        e.Property(x => x.Version).IsConcurrencyToken();
        e.HasOne<MatchCapture>().WithMany().HasForeignKey(x => new { x.MapMatchId, Id = x.MatchCaptureId })
            .HasPrincipalKey(x => new { x.MapMatchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MatchRound> e)
    {
        e.ToTable("MatchRounds", t => t.HasCheckConstraint("CK_MatchRounds_Sequence", "\"Sequence\" > 0 AND \"Segment\" >= 0"));
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.HasIndex(x => new { x.AnalysisRevisionId, x.Sequence }).IsUnique();
        e.Property(x => x.Reason).HasMaxLength(128);
        e.HasOne<MatchAnalysisRevision>().WithMany().HasForeignKey(x => x.AnalysisRevisionId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MatchPlayerResult> e)
    {
        e.ToTable("MatchPlayerResults");
        e.HasKey(x => new { x.AnalysisRevisionId, x.MatchPlayerId });
        e.HasOne<MatchAnalysisRevision>().WithMany().HasForeignKey(x => new { x.MapMatchId, Id = x.AnalysisRevisionId })
            .HasPrincipalKey(x => new { x.MapMatchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<MatchPlayer>().WithMany().HasForeignKey(x => new { x.MapMatchId, Id = x.MatchPlayerId })
            .HasPrincipalKey(x => new { x.MapMatchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
