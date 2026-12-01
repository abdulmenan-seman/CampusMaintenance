using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.HasKey(np => np.Id);

        builder.Property(np => np.UserId)
               .IsRequired();

        builder.Property(np => np.Channel)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(np => np.Type)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(np => np.IsEnabled)
               .IsRequired()
               .HasDefaultValue(true);

        builder.HasIndex(np => new { np.UserId, np.Channel, np.Type })
               .IsUnique();
    }
}
