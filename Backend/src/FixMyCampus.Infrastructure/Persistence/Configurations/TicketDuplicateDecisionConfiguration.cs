using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TicketDuplicateDecisionConfiguration : IEntityTypeConfiguration<TicketDuplicateDecision>
{
    public void Configure(EntityTypeBuilder<TicketDuplicateDecision> builder)
    {
        builder.HasKey(tdd => tdd.Id);

        builder.Property(tdd => tdd.TicketId)
               .IsRequired();

        builder.Property(tdd => tdd.Decision)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(tdd => tdd.Reason)
               .HasMaxLength(2000);

        builder.Property(tdd => tdd.DecidedByUserId)
               .IsRequired();

        builder.Property(tdd => tdd.DecidedAtUtc)
               .IsRequired();

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(tdd => tdd.TicketId)
               .OnDelete(DeleteBehavior.Cascade);

        // Self-referencing FK to canonical ticket — no action to avoid circular cascade
        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(tdd => tdd.CanonicalTicketId)
               .OnDelete(DeleteBehavior.NoAction)
               .IsRequired(false);
    }
}

