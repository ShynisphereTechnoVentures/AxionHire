using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class AttendanceDiscrepancyConfiguration :
    IEntityTypeConfiguration<AttendanceDiscrepancy>
{
    /// <summary>
    /// Performs the configure operation for AttendanceDiscrepancyConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<AttendanceDiscrepancy> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.ResolutionNote).HasMaxLength(1000);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Session)
            .WithMany()
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ReviewedByUserId);
    }
}
