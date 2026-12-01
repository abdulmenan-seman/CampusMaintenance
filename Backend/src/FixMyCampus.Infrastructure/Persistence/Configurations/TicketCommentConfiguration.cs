using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TicketCommentConfiguration : IEntityTypeConfiguration<TicketComment>
{
    public void Configure(EntityTypeBuilder<TicketComment> builder)
    {
        builder.HasKey(tc => tc.Id);

        builder.Property(tc => tc.TicketId)
               .IsRequired();

        builder.Property(tc => tc.AuthorUserId)
               .IsRequired();

        builder.Property(tc => tc.Content)
               .IsRequired()
               .HasMaxLength(5000);

        builder.Property(tc => tc.Visibility)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(tc => tc.CreatedAtUtc)
               .IsRequired();

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(tc => tc.TicketId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

