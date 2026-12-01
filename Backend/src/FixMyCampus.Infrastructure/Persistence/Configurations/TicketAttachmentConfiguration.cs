using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TicketAttachmentConfiguration : IEntityTypeConfiguration<TicketAttachment>
{
    public void Configure(EntityTypeBuilder<TicketAttachment> builder)
    {
        builder.HasKey(ta => ta.Id);

        builder.Property(ta => ta.TicketId)
               .IsRequired();

        builder.Property(ta => ta.UploadedByUserId)
               .IsRequired();

        builder.Property(ta => ta.StorageKey)
               .IsRequired()
               .HasMaxLength(500);

        builder.HasIndex(ta => ta.StorageKey)
               .IsUnique();

        builder.Property(ta => ta.FileName)
               .IsRequired()
               .HasMaxLength(260);

        builder.Property(ta => ta.ContentType)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(ta => ta.FileSize)
               .IsRequired();

        builder.Property(ta => ta.CreatedAtUtc)
               .IsRequired();

        builder.HasOne<Ticket>()
               .WithMany()
               .HasForeignKey(ta => ta.TicketId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TicketCompletion>()
               .WithMany()
               .HasForeignKey(ta => ta.CompletionId)
               .OnDelete(DeleteBehavior.Restrict)
               .IsRequired(false);
    }
}

