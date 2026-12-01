using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> builder)
    {
        builder.HasKey(nd => nd.Id);

        builder.Property(nd => nd.NotificationId)
               .IsRequired();

        builder.Property(nd => nd.Channel)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(nd => nd.Status)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(nd => nd.AttemptCount)
               .IsRequired()
               .HasDefaultValue(0);

        builder.Property(nd => nd.ErrorMessage)
               .HasMaxLength(2000);

        builder.Property(nd => nd.SentAtUtc);

        builder.HasIndex(nd => new { nd.NotificationId, nd.Channel });

        builder.HasOne<Notification>()
               .WithMany()
               .HasForeignKey(nd => nd.NotificationId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
