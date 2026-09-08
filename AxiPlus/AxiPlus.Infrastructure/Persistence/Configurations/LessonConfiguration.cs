using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AxiPlus.Domain.Entities;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    /// <summary>
    /// Performs the configure operation for LessonConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Lesson> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Content)
            .HasColumnType("text");

        builder.Property(x => x.LessonCode)
            .HasMaxLength(80);

        builder.Property(x => x.LessonType)
            .IsRequired()
            .HasMaxLength(60)
            .HasDefaultValue("Theory");

        builder.Property(x => x.Difficulty)
            .IsRequired()
            .HasMaxLength(60)
            .HasDefaultValue("Beginner");

        builder.Property(x => x.EstimatedDurationMinutes)
            .HasDefaultValue(60);

        builder.Property(x => x.ThumbnailUrl)
            .HasMaxLength(1000);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(80)
            .HasDefaultValue("Draft");

        builder.Property(x => x.LearningOutcomesJson)
            .HasColumnType("text")
            .HasDefaultValue("[]");

        builder.Property(x => x.ContentBlocksJson)
            .HasColumnType("text")
            .HasDefaultValue("[]");

        builder.Property(x => x.CompletionRulesJson)
            .HasColumnType("text")
            .HasDefaultValue("[]");

        builder.Property(x => x.VersionNumber)
            .HasDefaultValue(1);

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdateReason)
            .HasMaxLength(1000);

        builder.HasMany(x => x.Versions)
            .WithOne(x => x.Lesson)
            .HasForeignKey(x => x.LessonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
