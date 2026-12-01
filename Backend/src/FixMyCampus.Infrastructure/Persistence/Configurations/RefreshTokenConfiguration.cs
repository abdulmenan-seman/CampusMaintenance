using FixMyCampus.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TokenHash)
               .IsRequired()
               .HasMaxLength(88);  // Base64 of 64-byte SHA-256 hash

        builder.HasIndex(t => t.TokenHash)
               .IsUnique();

        builder.Property(t => t.FamilyId)
               .IsRequired()
               .HasMaxLength(36);  // GUID string

        builder.Property(t => t.UserId)
               .IsRequired();

        builder.Property(t => t.CreatedByIp)
               .IsRequired()
               .HasMaxLength(45);  // Max IPv6 length

        builder.Property(t => t.RevokedByIp)
               .HasMaxLength(45);

        builder.Property(t => t.ReplacedByTokenHash)
               .HasMaxLength(88);

        // Ignore computed properties — they have no database column
        builder.Ignore(t => t.IsExpired);
        builder.Ignore(t => t.IsRevoked);
        builder.Ignore(t => t.IsActive);

        builder.HasOne(t => t.User)
               .WithMany(u => u.RefreshTokens)
               .HasForeignKey(t => t.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

