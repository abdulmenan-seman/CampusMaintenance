using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.HasKey(ae => ae.Id);

        builder.Property(ae => ae.ActorUserId);

        builder.Property(ae => ae.EventType)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(ae => ae.ResourceType)
               .HasMaxLength(100);

        builder.Property(ae => ae.ResourceId);

        builder.Property(ae => ae.Details)
               .HasMaxLength(4000);

        builder.Property(ae => ae.IpAddress)
               .HasMaxLength(50);

        builder.Property(ae => ae.OccurredAtUtc)
               .IsRequired();

        builder.HasIndex(ae => new { ae.OccurredAtUtc, ae.EventType });
        builder.HasIndex(ae => ae.ActorUserId);
    }
}
