using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class TelegramEntityConfiguration :
    IEntityTypeConfiguration<TelegramConfiguration>, IEntityTypeConfiguration<TelegramTournamentMessage>
{
    public void Configure(EntityTypeBuilder<TelegramConfiguration> entity)
    {
        entity.ToTable("TelegramConfigurations", table =>
            table.HasCheckConstraint("CK_TelegramConfigurations_Singleton",
                "\"Id\" = '2fa309d2-2e9d-4f38-a701-ff70be4e1435'"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.ProxyAddress).HasMaxLength(512);
    }

    public void Configure(EntityTypeBuilder<TelegramTournamentMessage> entity)
    {
        entity.ToTable("TelegramTournamentMessages");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => x.TournamentId).IsUnique();
        entity.HasIndex(x => new { x.ChatId, x.MessageId }).IsUnique();
        entity.HasOne<Tournament>().WithOne().HasForeignKey<TelegramTournamentMessage>(x => x.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
