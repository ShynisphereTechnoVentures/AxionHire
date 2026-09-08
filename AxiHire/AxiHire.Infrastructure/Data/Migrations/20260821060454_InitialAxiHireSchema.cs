using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiHire.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialAxiHireSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidatePassportSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AxiCoreUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Headline = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    PrimarySkill = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SkillSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ReadinessScore = table.Column<int>(type: "integer", nullable: false),
                    VerificationStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ProfilePhotoUrl = table.Column<string>(type: "text", nullable: false),
                    DateOfBirth = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Gender = table.Column<string>(type: "text", nullable: false),
                    Nationality = table.Column<string>(type: "text", nullable: false),
                    MobileNumber = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EmailAddress = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CurrentAddress = table.Column<string>(type: "text", nullable: false),
                    PermanentAddress = table.Column<string>(type: "text", nullable: false),
                    PreferredLanguage = table.Column<string>(type: "text", nullable: false),
                    GovernmentIdType = table.Column<string>(type: "text", nullable: false),
                    GovernmentIdReference = table.Column<string>(type: "text", nullable: false),
                    StudentIdNumber = table.Column<string>(type: "text", nullable: false),
                    CollegeIdNumber = table.Column<string>(type: "text", nullable: false),
                    HighestQualification = table.Column<string>(type: "text", nullable: false),
                    CurrentQualification = table.Column<string>(type: "text", nullable: false),
                    SchoolName = table.Column<string>(type: "text", nullable: false),
                    HigherSecondarySchool = table.Column<string>(type: "text", nullable: false),
                    Diploma = table.Column<string>(type: "text", nullable: false),
                    CollegeOrUniversity = table.Column<string>(type: "text", nullable: false),
                    Degree = table.Column<string>(type: "text", nullable: false),
                    BranchOrSpecialization = table.Column<string>(type: "text", nullable: false),
                    YearOfAdmission = table.Column<int>(type: "integer", nullable: true),
                    ExpectedGraduationYear = table.Column<int>(type: "integer", nullable: true),
                    GraduationYear = table.Column<int>(type: "integer", nullable: true),
                    CgpaOrPercentage = table.Column<string>(type: "text", nullable: false),
                    Backlogs = table.Column<string>(type: "text", nullable: false),
                    CurrentStatus = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CurrentCompany = table.Column<string>(type: "text", nullable: false),
                    PreviousCompanies = table.Column<string>(type: "text", nullable: false),
                    JobTitle = table.Column<string>(type: "text", nullable: false),
                    YearsOfExperience = table.Column<decimal>(type: "numeric", nullable: true),
                    EmploymentType = table.Column<string>(type: "text", nullable: false),
                    Industry = table.Column<string>(type: "text", nullable: false),
                    CurrentSalary = table.Column<decimal>(type: "numeric", nullable: true),
                    ExpectedSalary = table.Column<decimal>(type: "numeric", nullable: true),
                    NoticePeriod = table.Column<string>(type: "text", nullable: false),
                    WorkLocation = table.Column<string>(type: "text", nullable: false),
                    WorkMode = table.Column<string>(type: "text", nullable: false),
                    DesiredJobRole = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    PreferredTechnologyStack = table.Column<string>(type: "text", nullable: false),
                    PreferredIndustry = table.Column<string>(type: "text", nullable: false),
                    PreferredLocation = table.Column<string>(type: "text", nullable: false),
                    WorkPreference = table.Column<string>(type: "text", nullable: false),
                    WillingToRelocate = table.Column<bool>(type: "boolean", nullable: false),
                    PreferredCompanySize = table.Column<string>(type: "text", nullable: false),
                    ProgrammingLanguages = table.Column<string>(type: "text", nullable: false),
                    Frameworks = table.Column<string>(type: "text", nullable: false),
                    Databases = table.Column<string>(type: "text", nullable: false),
                    CloudPlatforms = table.Column<string>(type: "text", nullable: false),
                    Tools = table.Column<string>(type: "text", nullable: false),
                    Certifications = table.Column<string>(type: "text", nullable: false),
                    PreviousProjects = table.Column<string>(type: "text", nullable: false),
                    GitHubProfile = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    PortfolioWebsite = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    LinkedInProfile = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StackOverflowProfile = table.Column<string>(type: "text", nullable: false),
                    KaggleProfile = table.Column<string>(type: "text", nullable: false),
                    BehanceOrDribbbleProfile = table.Column<string>(type: "text", nullable: false),
                    ResumeUploaded = table.Column<bool>(type: "boolean", nullable: false),
                    PortfolioAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    MockInterviewCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    InternshipCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    PreferredJoiningDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EmergencyContactName = table.Column<string>(type: "text", nullable: false),
                    EmergencyContactRelationship = table.Column<string>(type: "text", nullable: false),
                    EmergencyContactPhone = table.Column<string>(type: "text", nullable: false),
                    EmergencyContactEmail = table.Column<string>(type: "text", nullable: false),
                    TermsAccepted = table.Column<bool>(type: "boolean", nullable: false),
                    PrivacyConsent = table.Column<bool>(type: "boolean", nullable: false),
                    DataProcessingConsent = table.Column<bool>(type: "boolean", nullable: false),
                    EducationVerificationConsent = table.Column<bool>(type: "boolean", nullable: false),
                    EmploymentVerificationConsent = table.Column<bool>(type: "boolean", nullable: false),
                    EmployerProfileSharingConsent = table.Column<bool>(type: "boolean", nullable: false),
                    CommunicationPreferences = table.Column<string>(type: "text", nullable: false),
                    MarketingPreferences = table.Column<bool>(type: "boolean", nullable: false),
                    DataSharingPreferences = table.Column<string>(type: "text", nullable: false),
                    PersonalIdentityStatus = table.Column<string>(type: "text", nullable: false),
                    VerifiedIdentityStatus = table.Column<string>(type: "text", nullable: false),
                    DynamicProfessionalStatus = table.Column<string>(type: "text", nullable: false),
                    LastSyncedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidatePassportSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: false),
                    DeduplicationKey = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RecruiterOrganizations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    ContactEmail = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    IsVerified = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecruiterOrganizations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiRecommendationSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    AxiCoreUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Model = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    InputHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RecommendationJson = table.Column<string>(type: "text", nullable: false),
                    GeneratedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiRecommendationSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiRecommendationSnapshots_CandidatePassportSnapshots_Candid~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AxiPassportAnalyticsSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    AxiCoreUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CalculationVersion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    EmployabilityScore = table.Column<int>(type: "integer", nullable: false),
                    PlacementReadinessPercent = table.Column<int>(type: "integer", nullable: false),
                    ProfileCompletionPercent = table.Column<int>(type: "integer", nullable: false),
                    TrustScore = table.Column<int>(type: "integer", nullable: false),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AxiPassportAnalyticsSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AxiPassportAnalyticsSnapshots_CandidatePassportSnapshots_Ca~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AxiPassportDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    FileName = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    FileUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    VerificationStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AxiPassportDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AxiPassportDocuments_CandidatePassportSnapshots_CandidatePa~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AxiPassportVerificationItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    InformationName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    VerificationStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    VerificationSource = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    VerifiedBy = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VerificationMethod = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AxiPassportVerificationItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AxiPassportVerificationItems_CandidatePassportSnapshots_Can~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateAccessAuditEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecruiterName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    RecruiterEmail = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    OrganizationName = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Action = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateAccessAuditEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateAccessAuditEntries_CandidatePassportSnapshots_Cand~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateRecruiterNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecruiterName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    RecruiterEmail = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    OrganizationName = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    NoteText = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Visibility = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateRecruiterNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateRecruiterNotes_CandidatePassportSnapshots_Candidat~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateShortlistEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecruiterName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    RecruiterEmail = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    OrganizationName = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ShortlistedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RemovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateShortlistEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateShortlistEntries_CandidatePassportSnapshots_Candid~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TalentEvidenceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CompetencyKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Title = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    Detail = table.Column<string>(type: "text", nullable: false),
                    EvidenceType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ConfidenceLevel = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SourceProduct = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Evaluator = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: true),
                    ObservationCount = table.Column<int>(type: "integer", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: true),
                    AttemptCount = table.Column<int>(type: "integer", nullable: true),
                    HintsUsed = table.Column<int>(type: "integer", nullable: true),
                    IntegrityStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ArtifactUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    MetadataJson = table.Column<string>(type: "text", nullable: false),
                    CandidateConsent = table.Column<bool>(type: "boolean", nullable: false),
                    ObservedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TalentEvidenceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TalentEvidenceRecords_CandidatePassportSnapshots_CandidateP~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AxiHireUserCredentials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    NormalizedUserName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Email = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    PasswordSalt = table.Column<string>(type: "text", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecruiterOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    MustChangePassword = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AxiHireUserCredentials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AxiHireUserCredentials_CandidatePassportSnapshots_Candidate~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AxiHireUserCredentials_RecruiterOrganizations_RecruiterOrga~",
                        column: x => x.RecruiterOrganizationId,
                        principalTable: "RecruiterOrganizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateVerificationInvites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecruiterOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    VerificationCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    AccessToken = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    VerificationUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    InvitedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AccessedByEmail = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateVerificationInvites", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateVerificationInvites_CandidatePassportSnapshots_Can~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidateVerificationInvites_RecruiterOrganizations_Recruit~",
                        column: x => x.RecruiterOrganizationId,
                        principalTable: "RecruiterOrganizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobPostings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RecruiterOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    RoleCategory = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    RequiredSkills = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: false),
                    TechnologyStack = table.Column<string>(type: "character varying(800)", maxLength: 800, nullable: false),
                    Location = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    WorkMode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    EmploymentType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ExperienceLevel = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SalaryRange = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    MinimumReadinessScore = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ClosesAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobPostings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobPostings_RecruiterOrganizations_RecruiterOrganizationId",
                        column: x => x.RecruiterOrganizationId,
                        principalTable: "RecruiterOrganizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    MatchScore = table.Column<int>(type: "integer", nullable: false),
                    CoverNote = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobApplications_CandidatePassportSnapshots_CandidatePasspor~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobApplications_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiRecommendationSnapshots_AxiCoreUserId_InputHash",
                table: "AiRecommendationSnapshots",
                columns: new[] { "AxiCoreUserId", "InputHash" });

            migrationBuilder.CreateIndex(
                name: "IX_AiRecommendationSnapshots_CandidatePassportSnapshotId_Gener~",
                table: "AiRecommendationSnapshots",
                columns: new[] { "CandidatePassportSnapshotId", "GeneratedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AxiHireUserCredentials_CandidatePassportSnapshotId",
                table: "AxiHireUserCredentials",
                column: "CandidatePassportSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_AxiHireUserCredentials_NormalizedEmail_Role",
                table: "AxiHireUserCredentials",
                columns: new[] { "NormalizedEmail", "Role" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AxiHireUserCredentials_NormalizedUserName",
                table: "AxiHireUserCredentials",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AxiHireUserCredentials_RecruiterOrganizationId",
                table: "AxiHireUserCredentials",
                column: "RecruiterOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_AxiPassportAnalyticsSnapshots_AxiCoreUserId",
                table: "AxiPassportAnalyticsSnapshots",
                column: "AxiCoreUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AxiPassportAnalyticsSnapshots_CandidatePassportSnapshotId_C~",
                table: "AxiPassportAnalyticsSnapshots",
                columns: new[] { "CandidatePassportSnapshotId", "CalculatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AxiPassportDocuments_CandidatePassportSnapshotId",
                table: "AxiPassportDocuments",
                column: "CandidatePassportSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_AxiPassportVerificationItems_CandidatePassportSnapshotId",
                table: "AxiPassportVerificationItems",
                column: "CandidatePassportSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateAccessAuditEntries_CandidatePassportSnapshotId",
                table: "CandidateAccessAuditEntries",
                column: "CandidatePassportSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidatePassportSnapshots_AxiCoreUserId",
                table: "CandidatePassportSnapshots",
                column: "AxiCoreUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateRecruiterNotes_CandidatePassportSnapshotId",
                table: "CandidateRecruiterNotes",
                column: "CandidatePassportSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateShortlistEntries_CandidatePassportSnapshotId_Recru~",
                table: "CandidateShortlistEntries",
                columns: new[] { "CandidatePassportSnapshotId", "RecruiterEmail" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateVerificationInvites_CandidatePassportSnapshotId",
                table: "CandidateVerificationInvites",
                column: "CandidatePassportSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateVerificationInvites_RecruiterOrganizationId",
                table: "CandidateVerificationInvites",
                column: "RecruiterOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationEvents_DeduplicationKey",
                table: "IntegrationEvents",
                column: "DeduplicationKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationEvents_Status_NextAttemptAt",
                table: "IntegrationEvents",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobApplications_CandidatePassportSnapshotId_AppliedAt",
                table: "JobApplications",
                columns: new[] { "CandidatePassportSnapshotId", "AppliedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobApplications_JobPostingId_CandidatePassportSnapshotId",
                table: "JobApplications",
                columns: new[] { "JobPostingId", "CandidatePassportSnapshotId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobPostings_RecruiterOrganizationId",
                table: "JobPostings",
                column: "RecruiterOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_JobPostings_Status_RoleCategory_Location",
                table: "JobPostings",
                columns: new[] { "Status", "RoleCategory", "Location" });

            migrationBuilder.CreateIndex(
                name: "IX_TalentEvidenceRecords_CandidatePassportSnapshotId_Category_~",
                table: "TalentEvidenceRecords",
                columns: new[] { "CandidatePassportSnapshotId", "Category", "CompetencyKey" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiRecommendationSnapshots");

            migrationBuilder.DropTable(
                name: "AxiHireUserCredentials");

            migrationBuilder.DropTable(
                name: "AxiPassportAnalyticsSnapshots");

            migrationBuilder.DropTable(
                name: "AxiPassportDocuments");

            migrationBuilder.DropTable(
                name: "AxiPassportVerificationItems");

            migrationBuilder.DropTable(
                name: "CandidateAccessAuditEntries");

            migrationBuilder.DropTable(
                name: "CandidateRecruiterNotes");

            migrationBuilder.DropTable(
                name: "CandidateShortlistEntries");

            migrationBuilder.DropTable(
                name: "CandidateVerificationInvites");

            migrationBuilder.DropTable(
                name: "IntegrationEvents");

            migrationBuilder.DropTable(
                name: "JobApplications");

            migrationBuilder.DropTable(
                name: "TalentEvidenceRecords");

            migrationBuilder.DropTable(
                name: "JobPostings");

            migrationBuilder.DropTable(
                name: "CandidatePassportSnapshots");

            migrationBuilder.DropTable(
                name: "RecruiterOrganizations");
        }
    }
}
