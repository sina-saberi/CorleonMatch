using CorleonMatch.Domain.Pulse.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class PulseEntityConfiguration : IEntityTypeConfiguration<PulsePost>, IEntityTypeConfiguration<PulseOption>,
    IEntityTypeConfiguration<PulseUserState>, IEntityTypeConfiguration<PulseVote>, IEntityTypeConfiguration<PulseDelivery>
{
    public void Configure(EntityTypeBuilder<PulsePost> entity)
    {
        entity.ToTable("PulsePosts"); entity.HasKey(p => p.Id);
        entity.Property(p => p.Version).IsConcurrencyToken();
        entity.Property(p => p.Title).HasMaxLength(180);
        entity.Property(p => p.Type).HasMaxLength(24); entity.Property(p => p.Status).HasMaxLength(24);
        entity.Property(p => p.SummaryJson).HasMaxLength(32768); entity.Property(p => p.SummaryText).HasMaxLength(2000);
        entity.Property(p => p.AuthorUserId).HasMaxLength(450); entity.Property(p => p.SourceKey).HasMaxLength(200);
        entity.Property(p => p.TelegramText).HasMaxLength(4096); entity.Property(p => p.TelegramKeyboardJson).HasMaxLength(32768);
        entity.HasIndex(p => p.SourceKey).IsUnique();
        entity.HasIndex(p => new { p.Status, p.PublicationDate, p.PublicationTime });
        entity.HasIndex(p => new { p.Website, p.Status, p.PublicationDate, p.PublicationTime });
        entity.HasMany(p => p.Options).WithOne().HasForeignKey(o => o.PulseId).OnDelete(DeleteBehavior.Cascade);
        entity.Navigation(p => p.Options).AutoInclude();
    }
    public void Configure(EntityTypeBuilder<PulseOption> entity)
    {
        entity.ToTable("PulseOptions"); entity.HasKey(o => o.Id); entity.Property(o => o.Text).HasMaxLength(180);
        entity.HasAlternateKey(o => new { o.PulseId, o.Id });
        entity.HasIndex(o => new { o.PulseId, o.Order }).IsUnique();
    }
    public void Configure(EntityTypeBuilder<PulseUserState> entity)
    {
        entity.ToTable("PulseUserStates"); entity.HasKey(s => new { s.PulseId, s.UserId });
        entity.Property(s => s.UserId).HasMaxLength(450); entity.Property(s => s.Version).IsConcurrencyToken();
        entity.HasIndex(s => new { s.UserId, s.SeenDate });
        entity.HasOne<PulsePost>().WithMany().HasForeignKey(s => s.PulseId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
    public void Configure(EntityTypeBuilder<PulseVote> entity)
    {
        entity.ToTable("PulseVotes"); entity.HasKey(v => new { v.PulseId, v.UserId });
        entity.Property(v => v.UserId).HasMaxLength(450); entity.Property(v => v.Channel).HasMaxLength(16);
        entity.HasIndex(v => new { v.PulseId, v.OptionId });
        entity.HasOne<PulseOption>().WithMany().HasForeignKey(v => new { v.PulseId, v.OptionId }).HasPrincipalKey(o => new { o.PulseId, o.Id }).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Cascade);
    }
    public void Configure(EntityTypeBuilder<PulseDelivery> entity)
    {
        entity.ToTable("PulseDeliveries"); entity.HasKey(d => d.Id); entity.Property(d => d.Version).IsConcurrencyToken();
        entity.Property(d => d.Destination).HasMaxLength(64); entity.Property(d => d.Status).HasMaxLength(24);
        entity.Property(d => d.BotIdentity).HasMaxLength(32); entity.Property(d => d.SentHash).HasMaxLength(64);
        entity.Property(d => d.ErrorCode).HasMaxLength(64);
        entity.HasIndex(d => new { d.PulseId, d.Destination }).IsUnique();
        entity.HasIndex(d => new { d.Status, d.RetryDate, d.RetryTime });
        entity.HasOne<PulsePost>().WithMany().HasForeignKey(d => d.PulseId).OnDelete(DeleteBehavior.Cascade);
    }
}
