using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class WorkLogConfiguration : IEntityTypeConfiguration<WorkLog>
{
    public void Configure(EntityTypeBuilder<WorkLog> builder)
    {
        builder.HasKey(w => w.Id);

        builder.Property(w => w.TicketId)
               .IsRequired();

        builder.Property(w => w.TechnicianProfileId)
               .IsRequired();

        builder.Property(w => w.Description)
               .IsRequired()
               .HasMaxLength(5000);

        builder.Property(w => w.CreatedAtUtc)
               .IsRequired();

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(w => w.TicketId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TechnicianProfile>()
               .WithMany()
               .HasForeignKey(w => w.TechnicianProfileId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

