using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TicketHistoryConfiguration : IEntityTypeConfiguration<TicketHistory>
{
    public void Configure(EntityTypeBuilder<TicketHistory> builder)
    {
        builder.HasKey(th => th.Id);

        builder.Property(th => th.TicketId)
               .IsRequired();

        builder.Property(th => th.ActorUserId)
               .IsRequired();

        builder.Property(th => th.EventType)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(th => th.OldValue)
               .HasMaxLength(500);

        builder.Property(th => th.NewValue)
               .HasMaxLength(500);

        builder.Property(th => th.Description)
               .HasMaxLength(2000);

        builder.Property(th => th.CreatedAtUtc)
               .IsRequired();

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(th => th.TicketId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

