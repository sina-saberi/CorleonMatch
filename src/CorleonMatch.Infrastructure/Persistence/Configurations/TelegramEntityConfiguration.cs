using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class TelegramEntityConfiguration :
    IEntityTypeConfiguration<TelegramConfiguration>, IEntityTypeConfiguration<TelegramTournamentMessage>, IEntityTypeConfiguration<TelegramLinkTicket>
{
    public void Configure(EntityTypeBuilder<TelegramConfiguration> entity)
    {
        entity.ToTable("TelegramConfigurations", table =>
            table.HasCheckConstraint("CK_TelegramConfigurations_Singleton",
                "\"Id\" = '2fa309d2-2e9d-4f38-a701-ff70be4e1435'"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.ProxyAddress).HasMaxLength(512);
        entity.Property(x => x.ProtectedBotToken).IsConcurrencyToken();
        entity.Property(x => x.BotIdentity).HasMaxLength(32);
    }

    public void Configure(EntityTypeBuilder<TelegramTournamentMessage> entity)
    {
        entity.ToTable("TelegramTournamentMessages");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => x.TournamentId).IsUnique();
        entity.HasIndex(x => new { x.ChatId, x.MessageId }).IsUnique();
        entity.HasIndex(x => x.PollId).IsUnique();
        entity.Property(x => x.PollId).HasMaxLength(128);
        entity.Property(x => x.PollQuestion).HasMaxLength(300);
        entity.Property(x => x.AnnouncementHash).HasMaxLength(64);
        entity.Property(x => x.BotIdentity).HasMaxLength(32);
        entity.HasOne<Tournament>().WithOne().HasForeignKey<TelegramTournamentMessage>(x => x.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<TelegramLinkTicket> entity)
    {
        entity.ToTable("TelegramLinkTickets");
        entity.HasKey(x => x.UserId);
        entity.Property(x => x.CodeHash).HasMaxLength(64).IsConcurrencyToken();
        entity.HasIndex(x => x.CodeHash).IsUnique();
        entity.HasOne<ApplicationUser>().WithOne().HasForeignKey<TelegramLinkTicket>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
