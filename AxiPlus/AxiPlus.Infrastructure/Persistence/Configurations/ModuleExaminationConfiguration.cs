using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public sealed class ModuleExaminationConfiguration : IEntityTypeConfiguration<ModuleExamination>
{
    /// <summary>
    /// Performs the configure operation for ModuleExaminationConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ModuleExamination> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.ModuleId).IsUnique();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.HasOne(x => x.Module).WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ModuleExaminationQuestionConfiguration : IEntityTypeConfiguration<ModuleExaminationQuestion>
{
    /// <summary>
    /// Performs the configure operation for ModuleExaminationQuestionConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ModuleExaminationQuestion> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.QuestionText).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.CorrectAnswer).HasMaxLength(500).IsRequired();
        builder.HasOne(x => x.ModuleExamination).WithMany(x => x.Questions).HasForeignKey(x => x.ModuleExaminationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ModuleExaminationAttemptConfiguration : IEntityTypeConfiguration<ModuleExaminationAttempt>
{
    /// <summary>
    /// Performs the configure operation for ModuleExaminationAttemptConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ModuleExaminationAttempt> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ModuleExaminationId, x.StudentId, x.AttemptNumber }).IsUnique();
        builder.HasOne(x => x.ModuleExamination).WithMany(x => x.Attempts).HasForeignKey(x => x.ModuleExaminationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
    }
}
