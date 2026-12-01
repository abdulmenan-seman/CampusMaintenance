using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TicketCompletionConfiguration : IEntityTypeConfiguration<TicketCompletion>
{
    public void Configure(EntityTypeBuilder<TicketCompletion> builder)
    {
        builder.HasKey(tc => tc.Id);

        builder.Property(tc => tc.TicketId)
               .IsRequired();

        builder.Property(tc => tc.TechnicianProfileId)
               .IsRequired();

        builder.Property(tc => tc.CompletionNotes)
               .HasMaxLength(5000);

        builder.Property(tc => tc.SubmittedAtUtc)
               .IsRequired();

        builder.Property(tc => tc.VerificationStatus)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(tc => tc.VerificationNotes)
               .HasMaxLength(2000);

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(tc => tc.TicketId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TechnicianProfile>()
               .WithMany()
               .HasForeignKey(tc => tc.TechnicianProfileId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

