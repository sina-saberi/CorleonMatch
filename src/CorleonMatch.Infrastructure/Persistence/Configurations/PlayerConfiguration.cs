using CorleonMatch.Domain.Players;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CorleonMatch.Infrastructure.Persistence.Configurations;
public sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> entity)
    {
        entity.ToTable("Players");
        entity.HasKey(p => p.Id);
        entity.Property(p => p.DisplayName).HasMaxLength(256).IsRequired();
        entity.Property(p => p.IsBot).HasDefaultValue(false);
        var names = new[] { "Vito", "Michael", "Sonny", "Fredo", "Tom", "Barzini", "Tattaglia", "Sollozzo", "Clemenza", "Tessio" };
        entity.HasData(names.Select((name, i) => new { Id = $"corleon-bot-{i + 1:D2}", DisplayName = name, IsBot = true }));
    }
}
