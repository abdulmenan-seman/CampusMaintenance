using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.UserId)
               .IsRequired();

        builder.Property(n => n.TicketId);

        builder.Property(n => n.Type)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(n => n.Title)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(n => n.Message)
               .IsRequired()
               .HasMaxLength(2000);

        builder.Property(n => n.TargetUrl)
               .HasMaxLength(500);

        builder.Property(n => n.IsRead)
               .IsRequired()
               .HasDefaultValue(false);

        builder.Property(n => n.ReadAtUtc);

        builder.Property(n => n.CreatedAtUtc)
               .IsRequired();

        // Index for querying unread and latest user notifications (Spec §8.1)
        builder.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAtUtc });

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(n => n.TicketId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
