using CorleonMatch.Domain.Audit.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CorleonMatch.Infrastructure.Persistence.Configurations;

public sealed class AuditLogEntityConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> entity)
    {
        entity.ToTable("AuditLogs");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ActorUserId).HasMaxLength(450).IsRequired();
        entity.Property(x => x.ActorName).HasMaxLength(256).IsRequired();
        entity.Property(x => x.TargetId).HasMaxLength(450).IsRequired();
        entity.Property(x => x.TargetName).HasMaxLength(256).IsRequired();
        entity.Property(x => x.BeforeJson).HasMaxLength(32768);
        entity.Property(x => x.AfterJson).HasMaxLength(32768);
        entity.HasIndex(x => new { x.CreatedDate, x.CreatedTime });
        entity.HasIndex(x => new { x.Resource, x.TargetId });
        entity.HasIndex(x => x.ActorUserId);
        // Historical actor and target references intentionally survive deletion.
    }
}
