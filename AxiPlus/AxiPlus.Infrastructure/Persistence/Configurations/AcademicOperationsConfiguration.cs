using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public sealed class StudentAcademicStateHistoryConfiguration : IEntityTypeConfiguration<StudentAcademicStateHistory>
{
    /// <summary>
    /// Performs the configure operation for StudentAcademicStateHistoryConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<StudentAcademicStateHistory> b) { b.HasKey(x => x.Id); b.HasIndex(x => new { x.StudentId, x.ChangedAt }); b.Property(x => x.FromState).HasMaxLength(80); b.Property(x => x.ToState).HasMaxLength(80).IsRequired(); b.Property(x => x.Reason).HasMaxLength(1000); b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade); }
}
public sealed class StudentPerformanceReviewConfiguration : IEntityTypeConfiguration<StudentPerformanceReview>
{
    /// <summary>
    /// Performs the configure operation for StudentPerformanceReviewConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<StudentPerformanceReview> b) { b.HasKey(x => x.Id); b.HasIndex(x => new { x.StudentId, x.ReviewedAt }); b.Property(x => x.RiskLevel).HasMaxLength(40); b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade); }
}
public sealed class StudentRecoveryPlanConfiguration : IEntityTypeConfiguration<StudentRecoveryPlan>
{
    /// <summary>
    /// Performs the configure operation for StudentRecoveryPlanConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<StudentRecoveryPlan> b) { b.HasKey(x => x.Id); b.HasIndex(x => new { x.StudentId, x.Status }); b.Property(x => x.Status).HasMaxLength(40); b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.Module).WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.SetNull); }
}
public sealed class StudentReallocationHistoryConfiguration : IEntityTypeConfiguration<StudentReallocationHistory>
{
    /// <summary>
    /// Performs the configure operation for StudentReallocationHistoryConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<StudentReallocationHistory> b) { b.HasKey(x => x.Id); b.HasIndex(x => new { x.StudentId, x.ChangedAt }); b.Property(x => x.ReallocationType).HasMaxLength(60); b.Property(x => x.Reason).HasMaxLength(1000); b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade); }
}
