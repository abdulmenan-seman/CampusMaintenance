using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Property(o => o.EventType)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(o => o.PayloadJson)
               .IsRequired();

        builder.Property(o => o.CreatedAtUtc)
               .IsRequired();

        builder.Property(o => o.ProcessedAtUtc);

        builder.Property(o => o.RetryCount)
               .IsRequired()
               .HasDefaultValue(0);

        builder.Property(o => o.LastError)
               .HasMaxLength(4000);

        builder.Property(o => o.NextAttemptAtUtc);

        builder.Property(o => o.ClaimedAtUtc);

        builder.Property(o => o.ClaimedByWorkerId)
               .HasMaxLength(100);

        // Performance indexes for worker sweep queries (Spec §19.2)
        builder.HasIndex(o => new { o.ProcessedAtUtc, o.CreatedAtUtc });
        builder.HasIndex(o => new { o.ProcessedAtUtc, o.ClaimedAtUtc });
        builder.HasIndex(o => new { o.ProcessedAtUtc, o.NextAttemptAtUtc });
    }
}
