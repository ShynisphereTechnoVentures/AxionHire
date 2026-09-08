using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class AdminNotificationConfiguration
    : IEntityTypeConfiguration<AdminNotification>
{
    /// <summary>
    /// Configures persistent administrator notifications and optional batch links.
    /// </summary>
    public void Configure(EntityTypeBuilder<AdminNotification> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(160)
            .IsRequired();
        builder.Property(x => x.Message)
            .HasMaxLength(1000)
            .IsRequired();
        builder.Property(x => x.Type)
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(x => new { x.IsRead, x.CreatedAt });

        builder.HasOne(x => x.RelatedBatch)
            .WithMany()
            .HasForeignKey(x => x.RelatedBatchId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

