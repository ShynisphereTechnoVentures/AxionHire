namespace AxiHire.Domain.Entities;

public sealed class CandidatePassportSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AxiCoreUserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Headline { get; set; } = string.Empty;

    public string PrimarySkill { get; set; } = string.Empty;

    public string SkillSummary { get; set; } = string.Empty;

    public int ReadinessScore { get; set; }

    public string VerificationStatus { get; set; } = "Draft";

    public string ProfilePhotoUrl { get; set; } = string.Empty;

    public DateTime? DateOfBirth { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string Nationality { get; set; } = string.Empty;

    public string MobileNumber { get; set; } = string.Empty;

    public string EmailAddress { get; set; } = string.Empty;

    public string CurrentAddress { get; set; } = string.Empty;

    public string PermanentAddress { get; set; } = string.Empty;

    public string PreferredLanguage { get; set; } = string.Empty;

    public string GovernmentIdType { get; set; } = string.Empty;

    public string GovernmentIdReference { get; set; } = string.Empty;

    public string StudentIdNumber { get; set; } = string.Empty;

    public string CollegeIdNumber { get; set; } = string.Empty;

    public string HighestQualification { get; set; } = string.Empty;

    public string CurrentQualification { get; set; } = string.Empty;

    public string SchoolName { get; set; } = string.Empty;

    public string HigherSecondarySchool { get; set; } = string.Empty;

    public string Diploma { get; set; } = string.Empty;

    public string CollegeOrUniversity { get; set; } = string.Empty;

    public string Degree { get; set; } = string.Empty;

    public string BranchOrSpecialization { get; set; } = string.Empty;

    public int? YearOfAdmission { get; set; }

    public int? ExpectedGraduationYear { get; set; }

    public int? GraduationYear { get; set; }

    public string CgpaOrPercentage { get; set; } = string.Empty;

    public string Backlogs { get; set; } = string.Empty;

    public string CurrentStatus { get; set; } = string.Empty;

    public string EmploymentStatus { get; set; } = "OpenToWork";

    public DateTime? HiredAt { get; set; }

    public Guid? HiredThroughJobApplicationId { get; set; }

    public string CurrentCompany { get; set; } = string.Empty;

    public string PreviousCompanies { get; set; } = string.Empty;

    public string JobTitle { get; set; } = string.Empty;

    public decimal? YearsOfExperience { get; set; }

    public string EmploymentType { get; set; } = string.Empty;

    public string Industry { get; set; } = string.Empty;

    public decimal? CurrentSalary { get; set; }

    public decimal? ExpectedSalary { get; set; }

    public string NoticePeriod { get; set; } = string.Empty;

    public string WorkLocation { get; set; } = string.Empty;

    public string WorkMode { get; set; } = string.Empty;

    public string DesiredJobRole { get; set; } = string.Empty;

    public string PreferredTechnologyStack { get; set; } = string.Empty;

    public string PreferredIndustry { get; set; } = string.Empty;

    public string PreferredLocation { get; set; } = string.Empty;

    public string WorkPreference { get; set; } = string.Empty;

    public bool WillingToRelocate { get; set; }

    public string PreferredCompanySize { get; set; } = string.Empty;

    public string ProgrammingLanguages { get; set; } = string.Empty;

    public string Frameworks { get; set; } = string.Empty;

    public string Databases { get; set; } = string.Empty;

    public string CloudPlatforms { get; set; } = string.Empty;

    public string Tools { get; set; } = string.Empty;

    public string Certifications { get; set; } = string.Empty;

    public string PreviousProjects { get; set; } = string.Empty;

    public string GitHubProfile { get; set; } = string.Empty;

    public string PortfolioWebsite { get; set; } = string.Empty;

    public string LinkedInProfile { get; set; } = string.Empty;

    public string StackOverflowProfile { get; set; } = string.Empty;

    public string KaggleProfile { get; set; } = string.Empty;

    public string BehanceOrDribbbleProfile { get; set; } = string.Empty;

    public bool ResumeUploaded { get; set; }

    public bool PortfolioAvailable { get; set; }

    public bool MockInterviewCompleted { get; set; }

    public bool InternshipCompleted { get; set; }

    public DateTime? PreferredJoiningDate { get; set; }

    public string EmergencyContactName { get; set; } = string.Empty;

    public string EmergencyContactRelationship { get; set; } = string.Empty;

    public string EmergencyContactPhone { get; set; } = string.Empty;

    public string EmergencyContactEmail { get; set; } = string.Empty;

    public bool TermsAccepted { get; set; }

    public bool PrivacyConsent { get; set; }

    public bool DataProcessingConsent { get; set; }

    public bool EducationVerificationConsent { get; set; }

    public bool EmploymentVerificationConsent { get; set; }

    public bool EmployerProfileSharingConsent { get; set; }

    public string CommunicationPreferences { get; set; } = string.Empty;

    public bool MarketingPreferences { get; set; }

    public string DataSharingPreferences { get; set; } = string.Empty;

    public string PersonalIdentityStatus { get; set; } = "Self-Declared";

    public string VerifiedIdentityStatus { get; set; } = "Self-Declared";

    public string DynamicProfessionalStatus { get; set; } = "Platform Generated";

    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
