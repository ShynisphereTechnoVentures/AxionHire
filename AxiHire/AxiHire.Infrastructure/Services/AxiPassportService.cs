using AxiCore.Diagnostics;
using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AxiHire.Infrastructure.Services;

public sealed class AxiPassportService : IAxiPassportService
{
    private readonly AxiHireDbContext _context;
    private readonly ILogger<AxiPassportService> _logger;
    private readonly IIntegrationEventService _integrationEvents;

    /// <summary>
    /// Initializes a new instance of AxiPassportService.
    /// </summary>
    public AxiPassportService(
        AxiHireDbContext context,
        IIntegrationEventService integrationEvents,
        ILogger<AxiPassportService> logger)
    {
        _context = context;
        _integrationEvents = integrationEvents;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves or create for AxiPassportService.
    /// </summary>
    public async Task<AxiPassportProfileDto> GetOrCreateAsync(
        Guid axiCoreUserId,
        string displayName,
        string email,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AxiPassportService), nameof(GetOrCreateAsync));
        try
        {
            var passport = await _context.CandidatePassportSnapshots
                .FirstOrDefaultAsync(x => x.AxiCoreUserId == axiCoreUserId, cancellationToken);

            if (passport == null)
            {
                passport = new CandidatePassportSnapshot
                {
                    AxiCoreUserId = axiCoreUserId,
                    DisplayName = Clean(displayName),
                    EmailAddress = Clean(email).ToLowerInvariant(),
                    Headline = "Student profile",
                    PrimarySkill = "Learning",
                    SkillSummary = "AxiPassport profile created from AxiPlus registration.",
                    VerificationStatus = "Self-Declared",
                    PersonalIdentityStatus = "Self-Declared",
                    VerifiedIdentityStatus = "Self-Declared",
                    DynamicProfessionalStatus = "Platform Generated",
                    LastSyncedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };

                _context.CandidatePassportSnapshots.Add(passport);
                await _context.SaveChangesAsync(cancellationToken);
                await _integrationEvents.EnqueuePassportRefreshAsync(axiCoreUserId, "PassportCreated", cancellationToken);
            }

            return await MapAsync(passport, cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Retrieves by axi core user id for AxiPassportService.
    /// </summary>
    public async Task<AxiPassportProfileDto?> GetByAxiCoreUserIdAsync(
        Guid axiCoreUserId,
        CancellationToken cancellationToken = default)
    {
        var passport = await _context.CandidatePassportSnapshots
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AxiCoreUserId == axiCoreUserId, cancellationToken);

        return passport == null
            ? null
            : await MapAsync(passport, cancellationToken);
    }

    /// <summary>
    /// Saves data for AxiPassportService.
    /// </summary>
    public async Task<AxiPassportProfileDto> SaveAsync(
        Guid axiCoreUserId,
        SaveAxiPassportProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AxiPassportService), nameof(SaveAsync));
        try
        {
            var passport = await _context.CandidatePassportSnapshots
                .FirstOrDefaultAsync(x => x.AxiCoreUserId == axiCoreUserId, cancellationToken);

            if (passport == null)
            {
                passport = new CandidatePassportSnapshot
                {
                    AxiCoreUserId = axiCoreUserId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.CandidatePassportSnapshots.Add(passport);
            }

            Apply(passport, request);
            passport.ReadinessScore = CalculateReadinessScore(passport);
            passport.LastSyncedAt = DateTime.UtcNow;
            passport.UpdatedAt = DateTime.UtcNow;

            await ReplaceDocumentsAsync(passport.Id, request.Documents, cancellationToken);
            await ReplaceVerificationItemsAsync(passport.Id, request.VerificationItems, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await _integrationEvents.EnqueuePassportRefreshAsync(axiCoreUserId, "PassportProfileUpdated", cancellationToken);

            return await MapAsync(passport, cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Performs the replace documents operation for AxiPassportService.
    /// </summary>
    private async Task ReplaceDocumentsAsync(
        Guid passportId,
        List<AxiPassportDocumentDto> documents,
        CancellationToken cancellationToken)
    {
        var existing = await _context.AxiPassportDocuments
            .Where(x => x.CandidatePassportSnapshotId == passportId)
            .ToListAsync(cancellationToken);

        _context.AxiPassportDocuments.RemoveRange(existing);

        foreach (var document in documents.Where(x => !string.IsNullOrWhiteSpace(x.DocumentType)))
        {
            _context.AxiPassportDocuments.Add(new AxiPassportDocument
            {
                CandidatePassportSnapshotId = passportId,
                DocumentType = Clean(document.DocumentType),
                FileName = Clean(document.FileName),
                FileUrl = Clean(document.FileUrl),
                VerificationStatus = Clean(document.VerificationStatus, "Self-Declared"),
                UploadedAt = document.UploadedAt == default ? DateTime.UtcNow : document.UploadedAt
            });
        }
    }

    /// <summary>
    /// Performs the replace verification items operation for AxiPassportService.
    /// </summary>
    private async Task ReplaceVerificationItemsAsync(
        Guid passportId,
        List<AxiPassportVerificationItemDto> items,
        CancellationToken cancellationToken)
    {
        var existing = await _context.AxiPassportVerificationItems
            .Where(x => x.CandidatePassportSnapshotId == passportId)
            .ToListAsync(cancellationToken);

        _context.AxiPassportVerificationItems.RemoveRange(existing);

        foreach (var item in items.Where(x => !string.IsNullOrWhiteSpace(x.InformationName)))
        {
            _context.AxiPassportVerificationItems.Add(new AxiPassportVerificationItem
            {
                CandidatePassportSnapshotId = passportId,
                InformationName = Clean(item.InformationName),
                VerificationStatus = Clean(item.VerificationStatus, "Self-Declared"),
                VerificationSource = Clean(item.VerificationSource),
                VerifiedBy = Clean(item.VerifiedBy),
                VerifiedAt = NormalizeUtcDate(item.VerifiedAt),
                VerificationMethod = Clean(item.VerificationMethod),
                Notes = Clean(item.Notes)
            });
        }
    }

    /// <summary>
    /// Maps data for AxiPassportService.
    /// </summary>
    private async Task<AxiPassportProfileDto> MapAsync(
        CandidatePassportSnapshot passport,
        CancellationToken cancellationToken)
    {
        var documents = await _context.AxiPassportDocuments
            .AsNoTracking()
            .Where(x => x.CandidatePassportSnapshotId == passport.Id)
            .OrderByDescending(x => x.UploadedAt)
            .Select(x => new AxiPassportDocumentDto
            {
                Id = x.Id,
                DocumentType = x.DocumentType,
                FileName = x.FileName,
                FileUrl = x.FileUrl,
                VerificationStatus = x.VerificationStatus,
                UploadedAt = x.UploadedAt
            })
            .ToListAsync(cancellationToken);

        var verificationItems = await _context.AxiPassportVerificationItems
            .AsNoTracking()
            .Where(x => x.CandidatePassportSnapshotId == passport.Id)
            .OrderBy(x => x.InformationName)
            .Select(x => new AxiPassportVerificationItemDto
            {
                Id = x.Id,
                InformationName = x.InformationName,
                VerificationStatus = x.VerificationStatus,
                VerificationSource = x.VerificationSource,
                VerifiedBy = x.VerifiedBy,
                VerifiedAt = x.VerifiedAt,
                VerificationMethod = x.VerificationMethod,
                Notes = x.Notes
            })
            .ToListAsync(cancellationToken);

        var dto = new AxiPassportProfileDto();
        Copy(passport, dto);
        dto.Documents = documents;
        dto.VerificationItems = verificationItems;
        return dto;
    }

    /// <summary>
    /// Applies data for AxiPassportService.
    /// </summary>
    public static void Apply(CandidatePassportSnapshot passport, AxiPassportProfileDto request)
    {
        passport.DisplayName = Clean(request.DisplayName);
        passport.Headline = Clean(request.Headline, "Student profile");
        passport.PrimarySkill = Clean(request.PrimarySkill, "Learning");
        passport.SkillSummary = Clean(request.SkillSummary);
        passport.VerificationStatus = Clean(request.VerificationStatus, "Self-Declared");
        passport.ProfilePhotoUrl = Clean(request.ProfilePhotoUrl);
        passport.DateOfBirth = NormalizeUtcDate(request.DateOfBirth);
        passport.Gender = Clean(request.Gender);
        passport.Nationality = Clean(request.Nationality);
        passport.MobileNumber = Clean(request.MobileNumber);
        passport.EmailAddress = Clean(request.EmailAddress).ToLowerInvariant();
        passport.CurrentAddress = Clean(request.CurrentAddress);
        passport.PermanentAddress = Clean(request.PermanentAddress);
        passport.PreferredLanguage = Clean(request.PreferredLanguage);
        passport.GovernmentIdType = Clean(request.GovernmentIdType);
        passport.GovernmentIdReference = Clean(request.GovernmentIdReference);
        passport.StudentIdNumber = Clean(request.StudentIdNumber);
        passport.CollegeIdNumber = Clean(request.CollegeIdNumber);
        passport.HighestQualification = Clean(request.HighestQualification);
        passport.CurrentQualification = Clean(request.CurrentQualification);
        passport.SchoolName = Clean(request.SchoolName);
        passport.HigherSecondarySchool = Clean(request.HigherSecondarySchool);
        passport.Diploma = Clean(request.Diploma);
        passport.CollegeOrUniversity = Clean(request.CollegeOrUniversity);
        passport.Degree = Clean(request.Degree);
        passport.BranchOrSpecialization = Clean(request.BranchOrSpecialization);
        passport.YearOfAdmission = request.YearOfAdmission;
        passport.ExpectedGraduationYear = request.ExpectedGraduationYear;
        passport.GraduationYear = request.GraduationYear;
        passport.CgpaOrPercentage = Clean(request.CgpaOrPercentage);
        passport.Backlogs = Clean(request.Backlogs);
        passport.CurrentStatus = Clean(request.CurrentStatus);
        passport.CurrentCompany = Clean(request.CurrentCompany);
        passport.PreviousCompanies = Clean(request.PreviousCompanies);
        passport.JobTitle = Clean(request.JobTitle);
        passport.YearsOfExperience = request.YearsOfExperience;
        passport.EmploymentType = Clean(request.EmploymentType);
        passport.Industry = Clean(request.Industry);
        passport.CurrentSalary = request.CurrentSalary;
        passport.ExpectedSalary = request.ExpectedSalary;
        passport.NoticePeriod = Clean(request.NoticePeriod);
        passport.WorkLocation = Clean(request.WorkLocation);
        passport.WorkMode = Clean(request.WorkMode);
        passport.DesiredJobRole = Clean(request.DesiredJobRole);
        passport.PreferredTechnologyStack = Clean(request.PreferredTechnologyStack);
        passport.PreferredIndustry = Clean(request.PreferredIndustry);
        passport.PreferredLocation = Clean(request.PreferredLocation);
        passport.WorkPreference = Clean(request.WorkPreference);
        passport.WillingToRelocate = request.WillingToRelocate;
        passport.PreferredCompanySize = Clean(request.PreferredCompanySize);
        passport.ProgrammingLanguages = Clean(request.ProgrammingLanguages);
        passport.Frameworks = Clean(request.Frameworks);
        passport.Databases = Clean(request.Databases);
        passport.CloudPlatforms = Clean(request.CloudPlatforms);
        passport.Tools = Clean(request.Tools);
        passport.Certifications = Clean(request.Certifications);
        passport.PreviousProjects = Clean(request.PreviousProjects);
        passport.GitHubProfile = Clean(request.GitHubProfile);
        passport.PortfolioWebsite = Clean(request.PortfolioWebsite);
        passport.LinkedInProfile = Clean(request.LinkedInProfile);
        passport.StackOverflowProfile = Clean(request.StackOverflowProfile);
        passport.KaggleProfile = Clean(request.KaggleProfile);
        passport.BehanceOrDribbbleProfile = Clean(request.BehanceOrDribbbleProfile);
        passport.ResumeUploaded = request.ResumeUploaded;
        passport.PortfolioAvailable = request.PortfolioAvailable;
        passport.MockInterviewCompleted = request.MockInterviewCompleted;
        passport.InternshipCompleted = request.InternshipCompleted;
        passport.PreferredJoiningDate = NormalizeUtcDate(request.PreferredJoiningDate);
        passport.EmergencyContactName = Clean(request.EmergencyContactName);
        passport.EmergencyContactRelationship = Clean(request.EmergencyContactRelationship);
        passport.EmergencyContactPhone = Clean(request.EmergencyContactPhone);
        passport.EmergencyContactEmail = Clean(request.EmergencyContactEmail);
        passport.TermsAccepted = request.TermsAccepted;
        passport.PrivacyConsent = request.PrivacyConsent;
        passport.DataProcessingConsent = request.DataProcessingConsent;
        passport.EducationVerificationConsent = request.EducationVerificationConsent;
        passport.EmploymentVerificationConsent = request.EmploymentVerificationConsent;
        passport.EmployerProfileSharingConsent = request.EmployerProfileSharingConsent;
        passport.CommunicationPreferences = Clean(request.CommunicationPreferences);
        passport.MarketingPreferences = request.MarketingPreferences;
        passport.DataSharingPreferences = Clean(request.DataSharingPreferences);
        passport.PersonalIdentityStatus = Clean(request.PersonalIdentityStatus, "Self-Declared");
        passport.VerifiedIdentityStatus = Clean(request.VerifiedIdentityStatus, "Self-Declared");
        passport.DynamicProfessionalStatus = Clean(request.DynamicProfessionalStatus, "Platform Generated");
    }

    /// <summary>
    /// Performs the copy operation for AxiPassportService.
    /// </summary>
    public static void Copy(CandidatePassportSnapshot passport, AxiPassportProfileDto dto)
    {
        dto.Id = passport.Id;
        dto.AxiCoreUserId = passport.AxiCoreUserId;
        dto.DisplayName = passport.DisplayName;
        dto.Headline = passport.Headline;
        dto.PrimarySkill = passport.PrimarySkill;
        dto.SkillSummary = passport.SkillSummary;
        dto.ReadinessScore = passport.ReadinessScore;
        dto.VerificationStatus = passport.VerificationStatus;
        dto.ProfilePhotoUrl = passport.ProfilePhotoUrl;
        dto.DateOfBirth = passport.DateOfBirth;
        dto.Gender = passport.Gender;
        dto.Nationality = passport.Nationality;
        dto.MobileNumber = passport.MobileNumber;
        dto.EmailAddress = passport.EmailAddress;
        dto.CurrentAddress = passport.CurrentAddress;
        dto.PermanentAddress = passport.PermanentAddress;
        dto.PreferredLanguage = passport.PreferredLanguage;
        dto.GovernmentIdType = passport.GovernmentIdType;
        dto.GovernmentIdReference = passport.GovernmentIdReference;
        dto.StudentIdNumber = passport.StudentIdNumber;
        dto.CollegeIdNumber = passport.CollegeIdNumber;
        dto.HighestQualification = passport.HighestQualification;
        dto.CurrentQualification = passport.CurrentQualification;
        dto.SchoolName = passport.SchoolName;
        dto.HigherSecondarySchool = passport.HigherSecondarySchool;
        dto.Diploma = passport.Diploma;
        dto.CollegeOrUniversity = passport.CollegeOrUniversity;
        dto.Degree = passport.Degree;
        dto.BranchOrSpecialization = passport.BranchOrSpecialization;
        dto.YearOfAdmission = passport.YearOfAdmission;
        dto.ExpectedGraduationYear = passport.ExpectedGraduationYear;
        dto.GraduationYear = passport.GraduationYear;
        dto.CgpaOrPercentage = passport.CgpaOrPercentage;
        dto.Backlogs = passport.Backlogs;
        dto.CurrentStatus = passport.CurrentStatus;
        dto.EmploymentStatus = passport.EmploymentStatus;
        dto.HiredAt = passport.HiredAt;
        dto.CurrentCompany = passport.CurrentCompany;
        dto.PreviousCompanies = passport.PreviousCompanies;
        dto.JobTitle = passport.JobTitle;
        dto.YearsOfExperience = passport.YearsOfExperience;
        dto.EmploymentType = passport.EmploymentType;
        dto.Industry = passport.Industry;
        dto.CurrentSalary = passport.CurrentSalary;
        dto.ExpectedSalary = passport.ExpectedSalary;
        dto.NoticePeriod = passport.NoticePeriod;
        dto.WorkLocation = passport.WorkLocation;
        dto.WorkMode = passport.WorkMode;
        dto.DesiredJobRole = passport.DesiredJobRole;
        dto.PreferredTechnologyStack = passport.PreferredTechnologyStack;
        dto.PreferredIndustry = passport.PreferredIndustry;
        dto.PreferredLocation = passport.PreferredLocation;
        dto.WorkPreference = passport.WorkPreference;
        dto.WillingToRelocate = passport.WillingToRelocate;
        dto.PreferredCompanySize = passport.PreferredCompanySize;
        dto.ProgrammingLanguages = passport.ProgrammingLanguages;
        dto.Frameworks = passport.Frameworks;
        dto.Databases = passport.Databases;
        dto.CloudPlatforms = passport.CloudPlatforms;
        dto.Tools = passport.Tools;
        dto.Certifications = passport.Certifications;
        dto.PreviousProjects = passport.PreviousProjects;
        dto.GitHubProfile = passport.GitHubProfile;
        dto.PortfolioWebsite = passport.PortfolioWebsite;
        dto.LinkedInProfile = passport.LinkedInProfile;
        dto.StackOverflowProfile = passport.StackOverflowProfile;
        dto.KaggleProfile = passport.KaggleProfile;
        dto.BehanceOrDribbbleProfile = passport.BehanceOrDribbbleProfile;
        dto.ResumeUploaded = passport.ResumeUploaded;
        dto.PortfolioAvailable = passport.PortfolioAvailable;
        dto.MockInterviewCompleted = passport.MockInterviewCompleted;
        dto.InternshipCompleted = passport.InternshipCompleted;
        dto.PreferredJoiningDate = passport.PreferredJoiningDate;
        dto.EmergencyContactName = passport.EmergencyContactName;
        dto.EmergencyContactRelationship = passport.EmergencyContactRelationship;
        dto.EmergencyContactPhone = passport.EmergencyContactPhone;
        dto.EmergencyContactEmail = passport.EmergencyContactEmail;
        dto.TermsAccepted = passport.TermsAccepted;
        dto.PrivacyConsent = passport.PrivacyConsent;
        dto.DataProcessingConsent = passport.DataProcessingConsent;
        dto.EducationVerificationConsent = passport.EducationVerificationConsent;
        dto.EmploymentVerificationConsent = passport.EmploymentVerificationConsent;
        dto.EmployerProfileSharingConsent = passport.EmployerProfileSharingConsent;
        dto.CommunicationPreferences = passport.CommunicationPreferences;
        dto.MarketingPreferences = passport.MarketingPreferences;
        dto.DataSharingPreferences = passport.DataSharingPreferences;
        dto.PersonalIdentityStatus = passport.PersonalIdentityStatus;
        dto.VerifiedIdentityStatus = passport.VerifiedIdentityStatus;
        dto.DynamicProfessionalStatus = passport.DynamicProfessionalStatus;
        dto.LastSyncedAt = passport.LastSyncedAt;
    }

    /// <summary>
    /// Calculates readiness score for AxiPassportService.
    /// </summary>
    public static int CalculateReadinessScore(CandidatePassportSnapshot passport)
    {
        var score = 0;
        score += Has(passport.DisplayName) ? 8 : 0;
        score += Has(passport.MobileNumber) ? 8 : 0;
        score += Has(passport.EmailAddress) ? 8 : 0;
        score += Has(passport.CollegeOrUniversity) || Has(passport.Degree) ? 12 : 0;
        score += Has(passport.DesiredJobRole) ? 10 : 0;
        score += Has(passport.ProgrammingLanguages) ? 10 : 0;
        score += Has(passport.PreviousProjects) ? 10 : 0;
        score += Has(passport.GitHubProfile) || Has(passport.PortfolioWebsite) ? 10 : 0;
        score += passport.ResumeUploaded ? 10 : 0;
        score += passport.MockInterviewCompleted ? 8 : 0;
        score += passport.EducationVerificationConsent ? 3 : 0;
        score += passport.EmployerProfileSharingConsent ? 3 : 0;
        return Math.Clamp(score, 0, 100);
    }

    /// <summary>
    /// Determines whether has for AxiPassportService.
    /// </summary>
    private static bool Has(string value) => !string.IsNullOrWhiteSpace(value);

    /// <summary>
    /// Performs the clean operation for AxiPassportService.
    /// </summary>
    private static string Clean(string value, string fallback = "") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    /// <summary>
    /// Normalizes utc date for AxiPassportService.
    /// </summary>
    private static DateTime? NormalizeUtcDate(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return value.Value.Kind == DateTimeKind.Utc
            ? value.Value
            : DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Utc);
    }
}
