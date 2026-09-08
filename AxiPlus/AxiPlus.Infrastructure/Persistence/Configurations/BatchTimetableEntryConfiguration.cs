using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class BatchTimetableEntryConfiguration
    : IEntityTypeConfiguration<BatchTimetableEntry>
{
    /// <summary>
    /// Configures timetable persistence, ordering indexes and batch ownership.
    /// </summary>
    public void Configure(EntityTypeBuilder<BatchTimetableEntry> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(160)
            .IsRequired();
        builder.Property(x => x.ActivityType)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();
        builder.Property(x => x.Format).HasMaxLength(120);
        builder.Property(x => x.Purpose).HasMaxLength(500);
        builder.Property(x => x.Location).HasMaxLength(240);
        builder.Property(x => x.MeetingLink).HasMaxLength(1000);

        builder.HasIndex(x => new { x.BatchId, x.DayOfWeek, x.StartTime });

        builder.HasOne(x => x.Batch)
            .WithMany(x => x.TimetableEntries)
            .HasForeignKey(x => x.BatchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

