using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class TrackConfiguration : IEntityTypeConfiguration<Track>
{
    /// <summary>
    /// Performs the configure operation for TrackConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Track> builder)
    {
        builder.Property(x => x.TargetJobRoles)
            .HasMaxLength(500);

        builder.Property(x => x.CourseDuration)
            .HasMaxLength(80);
    }
}
