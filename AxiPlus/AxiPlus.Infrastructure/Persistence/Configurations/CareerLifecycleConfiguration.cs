using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace AxiPlus.Infrastructure.Persistence.Configurations;
public sealed class InternshipOpportunityConfiguration : IEntityTypeConfiguration<InternshipOpportunity>
{ /// <summary>
  /// Performs the configure operation for InternshipOpportunityConfiguration.
  /// </summary>
    public void Configure(EntityTypeBuilder<InternshipOpportunity> b) { b.Property(x => x.Organization).HasMaxLength(180).IsRequired(); b.Property(x => x.Role).HasMaxLength(180).IsRequired(); }
}
public sealed class InternshipApplicationConfiguration : IEntityTypeConfiguration<InternshipApplication>
{ /// <summary>
  /// Performs the configure operation for InternshipApplicationConfiguration.
  /// </summary>
    public void Configure(EntityTypeBuilder<InternshipApplication> b) { b.HasIndex(x => new { x.StudentId, x.InternshipOpportunityId }).IsUnique(); b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId); b.HasOne(x => x.Opportunity).WithMany().HasForeignKey(x => x.InternshipOpportunityId); }
}
public sealed class PlacementOpportunityConfiguration : IEntityTypeConfiguration<PlacementOpportunity>
{ /// <summary>
  /// Performs the configure operation for PlacementOpportunityConfiguration.
  /// </summary>
    public void Configure(EntityTypeBuilder<PlacementOpportunity> b) { b.Property(x => x.Organization).HasMaxLength(180).IsRequired(); b.Property(x => x.Role).HasMaxLength(180).IsRequired(); }
}
public sealed class PlacementApplicationConfiguration : IEntityTypeConfiguration<PlacementApplication>
{ /// <summary>
  /// Performs the configure operation for PlacementApplicationConfiguration.
  /// </summary>
    public void Configure(EntityTypeBuilder<PlacementApplication> b) { b.HasIndex(x => new { x.StudentId, x.PlacementOpportunityId }).IsUnique(); b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId); b.HasOne(x => x.Opportunity).WithMany().HasForeignKey(x => x.PlacementOpportunityId); }
}
public sealed class StudentCertificateConfiguration : IEntityTypeConfiguration<StudentCertificate>
{ /// <summary>
  /// Performs the configure operation for StudentCertificateConfiguration.
  /// </summary>
    public void Configure(EntityTypeBuilder<StudentCertificate> b) { b.HasIndex(x => x.VerificationCode).IsUnique(); b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId); }
}