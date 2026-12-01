using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TicketNumber)
               .IsRequired()
               .HasMaxLength(50);

        builder.HasIndex(t => t.TicketNumber)
               .IsUnique();

        builder.Property(t => t.Title)
               .IsRequired()
               .HasMaxLength(300);

        builder.Property(t => t.Description)
               .IsRequired()
               .HasMaxLength(5000);

        builder.Property(t => t.ReporterId)
               .IsRequired();

        builder.Property(t => t.Room)
               .HasMaxLength(100);

        builder.Property(t => t.Priority)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(t => t.Status)
               .IsRequired()
               .HasConversion<int>();

        builder.HasIndex(t => new { t.CampusId, t.Status });

        builder.HasOne<Campus>()
               .WithMany()
               .HasForeignKey(t => t.CampusId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Building>()
               .WithMany()
               .HasForeignKey(t => t.BuildingId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>()
               .WithMany()
               .HasForeignKey(t => t.CategoryId)
               .OnDelete(DeleteBehavior.Restrict);

        // Self-referencing FK for duplicate tickets — no action to avoid circular cascade
        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(t => t.DuplicateOfTicketId)
               .OnDelete(DeleteBehavior.NoAction)
               .IsRequired(false);

        builder.Property(t => t.CreatedAt)
               .IsRequired();
    }
}

