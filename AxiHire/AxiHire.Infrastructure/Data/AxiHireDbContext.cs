using AxiHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AxiHire.Infrastructure.Data;

public sealed class AxiHireDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of AxiHireDbContext.
    /// </summary>
    public AxiHireDbContext(DbContextOptions<AxiHireDbContext> options)
        : base(options)
    {
    }

    public DbSet<CandidatePassportSnapshot> CandidatePassportSnapshots =>
        Set<CandidatePassportSnapshot>();

    public DbSet<RecruiterOrganization> RecruiterOrganizations =>
        Set<RecruiterOrganization>();

    public DbSet<CandidateVerificationInvite> CandidateVerificationInvites =>
        Set<CandidateVerificationInvite>();

    public DbSet<CandidateShortlistEntry> CandidateShortlistEntries =>
        Set<CandidateShortlistEntry>();

    public DbSet<CandidateRecruiterNote> CandidateRecruiterNotes =>
        Set<CandidateRecruiterNote>();

    public DbSet<CandidateAccessAuditEntry> CandidateAccessAuditEntries =>
        Set<CandidateAccessAuditEntry>();

    public DbSet<CandidateSharingGrant> CandidateSharingGrants =>
        Set<CandidateSharingGrant>();

    public DbSet<AxiPassportDocument> AxiPassportDocuments =>
        Set<AxiPassportDocument>();

    public DbSet<AxiPassportVerificationItem> AxiPassportVerificationItems =>
        Set<AxiPassportVerificationItem>();

    public DbSet<AxiPassportAnalyticsSnapshot> AxiPassportAnalyticsSnapshots =>
        Set<AxiPassportAnalyticsSnapshot>();

    public DbSet<JobPosting> JobPostings =>
        Set<JobPosting>();

    public DbSet<JobApplication> JobApplications =>
        Set<JobApplication>();

    public DbSet<JobInterview> JobInterviews =>
        Set<JobInterview>();

    public DbSet<OfferLetter> OfferLetters =>
        Set<OfferLetter>();

    public DbSet<JobApplicationStatusHistory> JobApplicationStatusHistory =>
        Set<JobApplicationStatusHistory>();

    public DbSet<AxiHireUserCredential> AxiHireUserCredentials =>
        Set<AxiHireUserCredential>();

    public DbSet<IntegrationEventRecord> IntegrationEvents =>
        Set<IntegrationEventRecord>();

    public DbSet<AiRecommendationSnapshot> AiRecommendationSnapshots =>
        Set<AiRecommendationSnapshot>();

    public DbSet<TalentEvidenceRecord> TalentEvidenceRecords =>
        Set<TalentEvidenceRecord>();

    /// <summary>
    /// Performs the on model creating operation for AxiHireDbContext.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CandidatePassportSnapshot>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.AxiCoreUserId).IsUnique();
            entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Headline).HasMaxLength(240).IsRequired();
            entity.Property(x => x.PrimarySkill).HasMaxLength(120).IsRequired();
            entity.Property(x => x.SkillSummary).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.VerificationStatus).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EmailAddress).HasMaxLength(256).IsRequired();
            entity.Property(x => x.MobileNumber).HasMaxLength(60).IsRequired();
            entity.Property(x => x.CurrentStatus).HasMaxLength(120).IsRequired();
            entity.Property(x => x.EmploymentStatus).HasMaxLength(80).HasDefaultValue("OpenToWork").IsRequired();
            entity.Property(x => x.DesiredJobRole).HasMaxLength(160).IsRequired();
            entity.Property(x => x.LinkedInProfile).HasMaxLength(500).IsRequired();
            entity.Property(x => x.GitHubProfile).HasMaxLength(500).IsRequired();
            entity.Property(x => x.PortfolioWebsite).HasMaxLength(500).IsRequired();
        });

        modelBuilder.Entity<RecruiterOrganization>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(180).IsRequired();
            entity.Property(x => x.ContactEmail).HasMaxLength(240).IsRequired();
        });

        modelBuilder.Entity<CandidateVerificationInvite>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasMaxLength(80).IsRequired();
            entity.Property(x => x.VerificationCode).HasMaxLength(80).IsRequired();
            entity.Property(x => x.AccessToken).HasMaxLength(160).IsRequired();
            entity.Property(x => x.VerificationUrl).HasMaxLength(500).IsRequired();
            entity.Property(x => x.AccessedByEmail).HasMaxLength(240).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.RecruiterOrganization)
                .WithMany()
                .HasForeignKey(x => x.RecruiterOrganizationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CandidateShortlistEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CandidatePassportSnapshotId, x.RecruiterOrganizationId }).IsUnique();
            entity.Property(x => x.RecruiterName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.RecruiterEmail).HasMaxLength(240).IsRequired();
            entity.Property(x => x.OrganizationName).HasMaxLength(180).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CandidateRecruiterNote>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CandidatePassportSnapshotId);
            entity.Property(x => x.RecruiterName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.RecruiterEmail).HasMaxLength(240).IsRequired();
            entity.Property(x => x.OrganizationName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.NoteText).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Visibility).HasMaxLength(80).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.RecruiterOrganization).WithMany().HasForeignKey(x => x.RecruiterOrganizationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CandidateAccessAuditEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CandidatePassportSnapshotId);
            entity.Property(x => x.RecruiterName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.RecruiterEmail).HasMaxLength(240).IsRequired();
            entity.Property(x => x.OrganizationName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Action).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Summary).HasMaxLength(500).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.RecruiterOrganization).WithMany().HasForeignKey(x => x.RecruiterOrganizationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CandidateSharingGrant>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CandidatePassportSnapshotId, x.RecruiterOrganizationId }).IsUnique();
            entity.Property(x => x.Scope).HasMaxLength(80).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot).WithMany().HasForeignKey(x => x.CandidatePassportSnapshotId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.RecruiterOrganization).WithMany().HasForeignKey(x => x.RecruiterOrganizationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AxiPassportDocument>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CandidatePassportSnapshotId);
            entity.Property(x => x.DocumentType).HasMaxLength(120).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(240).IsRequired();
            entity.Property(x => x.FileUrl).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.VerificationStatus).HasMaxLength(80).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AxiPassportVerificationItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CandidatePassportSnapshotId);
            entity.Property(x => x.InformationName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.VerificationStatus).HasMaxLength(80).IsRequired();
            entity.Property(x => x.VerificationSource).HasMaxLength(160).IsRequired();
            entity.Property(x => x.VerifiedBy).HasMaxLength(160).IsRequired();
            entity.Property(x => x.VerificationMethod).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AxiPassportAnalyticsSnapshot>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CandidatePassportSnapshotId, x.CalculatedAt });
            entity.HasIndex(x => x.AxiCoreUserId);
            entity.Property(x => x.CalculationVersion).HasMaxLength(40).IsRequired();
            entity.Property(x => x.SnapshotJson).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JobPosting>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.Status, x.RoleCategory, x.Location });
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.RoleCategory).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(3000).IsRequired();
            entity.Property(x => x.RequiredSkills).HasMaxLength(1200).IsRequired();
            entity.Property(x => x.TechnologyStack).HasMaxLength(800).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(160).IsRequired();
            entity.Property(x => x.WorkMode).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EmploymentType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ExperienceLevel).HasMaxLength(120).IsRequired();
            entity.Property(x => x.SalaryRange).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CloseReasonCode).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CloseReasonText).HasMaxLength(500).IsRequired();
            entity.Property(x => x.VacancyCount).HasDefaultValue(1);
            entity.HasOne(x => x.RecruiterOrganization)
                .WithMany()
                .HasForeignKey(x => x.RecruiterOrganizationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JobApplication>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.JobPostingId, x.CandidatePassportSnapshotId }).IsUnique();
            entity.HasIndex(x => new { x.CandidatePassportSnapshotId, x.AppliedAt });
            entity.Property(x => x.Status).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CoverNote).HasMaxLength(2000).IsRequired();
            entity.HasOne(x => x.JobPosting)
                .WithMany()
                .HasForeignKey(x => x.JobPostingId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JobInterview>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.JobApplicationId).IsUnique();
            entity.Property(x => x.Mode).HasMaxLength(80).IsRequired();
            entity.Property(x => x.LocationOrMeetingLink).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EmployerStatus).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CandidateStatus).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EmployerFeedback).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.CandidateFeedback).HasMaxLength(2000).IsRequired();
            entity.HasOne(x => x.JobApplication)
                .WithOne(x => x.Interview)
                .HasForeignKey<JobInterview>(x => x.JobApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OfferLetter>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.JobApplicationId).IsUnique();
            entity.HasIndex(x => x.OfferNumber).IsUnique();
            entity.Property(x => x.OfferNumber).HasMaxLength(80).IsRequired();
            entity.Property(x => x.SalaryDetails).HasMaxLength(240).IsRequired();
            entity.Property(x => x.Terms).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.LetterBody).HasMaxLength(12000).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(80).IsRequired();
            entity.HasOne(x => x.JobApplication)
                .WithOne(x => x.OfferLetter)
                .HasForeignKey<OfferLetter>(x => x.JobApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JobApplicationStatusHistory>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.JobApplicationId, x.CreatedAt });
            entity.Property(x => x.FromStatus).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ToStatus).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ChangedByRole).HasMaxLength(40).IsRequired();
            entity.Property(x => x.ChangedByName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.ReasonCode).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ReasonText).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Feedback).HasMaxLength(2000).IsRequired();
            entity.HasOne(x => x.JobApplication)
                .WithMany(x => x.StatusHistory)
                .HasForeignKey(x => x.JobApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AxiHireUserCredential>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.NormalizedUserName).IsUnique();
            entity.HasIndex(x => new { x.NormalizedEmail, x.Role }).IsUnique();
            entity.Property(x => x.UserName).HasMaxLength(80).IsRequired();
            entity.Property(x => x.NormalizedUserName).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(240).IsRequired();
            entity.Property(x => x.NormalizedEmail).HasMaxLength(240).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(40).IsRequired();
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.PasswordSalt).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.RecruiterOrganization)
                .WithMany()
                .HasForeignKey(x => x.RecruiterOrganizationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<IntegrationEventRecord>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.DeduplicationKey).IsUnique();
            entity.HasIndex(x => new { x.Status, x.NextAttemptAt });
            entity.Property(x => x.EventType).HasMaxLength(120).IsRequired();
            entity.Property(x => x.DeduplicationKey).HasMaxLength(240).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(40).IsRequired();
            entity.Property(x => x.PayloadJson).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(2000).IsRequired();
        });

        modelBuilder.Entity<AiRecommendationSnapshot>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CandidatePassportSnapshotId, x.GeneratedAt });
            entity.HasIndex(x => new { x.AxiCoreUserId, x.InputHash });
            entity.Property(x => x.Provider).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Model).HasMaxLength(160).IsRequired();
            entity.Property(x => x.InputHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.RecommendationJson).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot)
                .WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<TalentEvidenceRecord>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CandidatePassportSnapshotId, x.Category, x.CompetencyKey });
            entity.Property(x => x.Category).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CompetencyKey).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(240).IsRequired();
            entity.Property(x => x.EvidenceType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ConfidenceLevel).HasMaxLength(80).IsRequired();
            entity.Property(x => x.SourceProduct).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Evaluator).HasMaxLength(160).IsRequired();
            entity.Property(x => x.IntegrityStatus).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ArtifactUrl).HasMaxLength(1000).IsRequired();
            entity.HasOne(x => x.CandidatePassportSnapshot).WithMany()
                .HasForeignKey(x => x.CandidatePassportSnapshotId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
