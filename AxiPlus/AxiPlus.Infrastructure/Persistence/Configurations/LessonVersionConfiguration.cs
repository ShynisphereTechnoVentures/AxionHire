using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class LessonVersionConfiguration : IEntityTypeConfiguration<LessonVersion>
{
    /// <summary>
    /// Performs the configure operation for LessonVersionConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<LessonVersion> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.LessonId, x.VersionNumber })
            .IsUnique();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(x => x.SnapshotJson)
            .HasColumnType("text");

        builder.Property(x => x.ReasonForUpdate)
            .HasMaxLength(1000);

        builder.Property(x => x.ChangedSections)
            .HasMaxLength(1000);
    }
}
