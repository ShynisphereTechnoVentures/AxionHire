using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AxiPlus.Domain.Entities;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class StudentLessonProgressConfiguration
    : IEntityTypeConfiguration<StudentLessonProgress>
{
    /// <summary>
    /// Performs the configure operation for StudentLessonProgressConfiguration.
    /// </summary>
    public void Configure(
        EntityTypeBuilder<StudentLessonProgress> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Student)
            .WithMany(x => x.LessonProgresses)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Lesson)
            .WithMany(x => x.Progresses)
            .HasForeignKey(x => x.LessonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.ReviewedBlockIdsJson)
            .HasColumnType("text")
            .HasDefaultValue("[]");

        builder.HasIndex(x => x.ReviewedById);
    }
}
