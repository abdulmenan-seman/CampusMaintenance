using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TicketAssignmentConfiguration : IEntityTypeConfiguration<TicketAssignment>
{
    public void Configure(EntityTypeBuilder<TicketAssignment> builder)
    {
        builder.HasKey(ta => ta.Id);

        builder.Property(ta => ta.TicketId)
               .IsRequired();

        builder.Property(ta => ta.TechnicianProfileId)
               .IsRequired();

        builder.Property(ta => ta.AssignedByUserId)
               .IsRequired();

        builder.Property(ta => ta.AssignmentStatus)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(ta => ta.AssignedAtUtc)
               .IsRequired();

        builder.Property(ta => ta.AssignmentReason)
               .HasMaxLength(1000);

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(ta => ta.TicketId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TechnicianProfile>()
               .WithMany()
               .HasForeignKey(ta => ta.TechnicianProfileId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

