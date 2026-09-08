using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AxiPlus.Infrastructure.Persistence.Configurations;

public class SalarySlipConfiguration : IEntityTypeConfiguration<SalarySlip>
{
    /// <summary>
    /// Performs the configure operation for SalarySlipConfiguration.
    /// </summary>
    public void Configure(EntityTypeBuilder<SalarySlip> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.GrossAmount).HasPrecision(18, 2);
        builder.Property(x => x.NetAmount).HasPrecision(18, 2);
        builder.Property(x => x.FileUrl).HasMaxLength(1000);

        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.UploadedByUserId);
    }
}
