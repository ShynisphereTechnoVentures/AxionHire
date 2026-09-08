using Microsoft.EntityFrameworkCore;

namespace AxiHire.Infrastructure.Data;

public static class AxiHireSchemaGuard
{
    /// <summary>
    /// Ensures data for AxiHireSchemaGuard.
    /// </summary>
    public static async Task EnsureAsync(AxiHireDbContext context)
    {
        if (!context.Database.IsNpgsql())
        {
            return;
        }

        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "VerificationCode" character varying(80) NOT NULL DEFAULT '';
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "AccessToken" character varying(160) NOT NULL DEFAULT '';
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "VerificationUrl" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "AccessedAt" timestamp with time zone NULL;
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "AccessedByEmail" character varying(240) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ProfilePhotoUrl" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DateOfBirth" timestamp with time zone NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Gender" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Nationality" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "MobileNumber" character varying(60) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmailAddress" character varying(256) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentAddress" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PermanentAddress" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredLanguage" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GovernmentIdType" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GovernmentIdReference" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "StudentIdNumber" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CollegeIdNumber" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "HighestQualification" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentQualification" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "SchoolName" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "HigherSecondarySchool" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Diploma" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CollegeOrUniversity" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Degree" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "BranchOrSpecialization" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "YearOfAdmission" integer NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ExpectedGraduationYear" integer NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GraduationYear" integer NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CgpaOrPercentage" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Backlogs" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentStatus" character varying(120) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentCompany" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreviousCompanies" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "JobTitle" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "YearsOfExperience" numeric NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmploymentType" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Industry" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentSalary" numeric NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ExpectedSalary" numeric NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "NoticePeriod" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WorkLocation" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WorkMode" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DesiredJobRole" character varying(160) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredTechnologyStack" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredIndustry" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredLocation" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WorkPreference" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WillingToRelocate" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredCompanySize" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ProgrammingLanguages" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Frameworks" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Databases" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CloudPlatforms" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Tools" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Certifications" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreviousProjects" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GitHubProfile" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PortfolioWebsite" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "LinkedInProfile" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "StackOverflowProfile" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "KaggleProfile" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "BehanceOrDribbbleProfile" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ResumeUploaded" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PortfolioAvailable" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "MockInterviewCompleted" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "InternshipCompleted" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredJoiningDate" timestamp with time zone NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactName" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactRelationship" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactPhone" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactEmail" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "TermsAccepted" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PrivacyConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DataProcessingConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EducationVerificationConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmploymentVerificationConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmployerProfileSharingConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CommunicationPreferences" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "MarketingPreferences" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DataSharingPreferences" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PersonalIdentityStatus" text NOT NULL DEFAULT 'Self-Declared';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "VerifiedIdentityStatus" text NOT NULL DEFAULT 'Self-Declared';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DynamicProfessionalStatus" text NOT NULL DEFAULT 'Platform Generated';
            CREATE TABLE IF NOT EXISTS "CandidateShortlistEntries" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "RecruiterName" character varying(160) NOT NULL,
                "RecruiterEmail" character varying(240) NOT NULL,
                "OrganizationName" character varying(180) NOT NULL,
                "IsActive" boolean NOT NULL,
                "ShortlistedAt" timestamp with time zone NOT NULL,
                "RemovedAt" timestamp with time zone NULL,
                CONSTRAINT "PK_CandidateShortlistEntries" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_CandidateShortlistEntries_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "CandidateRecruiterNotes" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "RecruiterName" character varying(160) NOT NULL,
                "RecruiterEmail" character varying(240) NOT NULL,
                "OrganizationName" character varying(180) NOT NULL,
                "NoteText" character varying(2000) NOT NULL,
                "Visibility" character varying(80) NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_CandidateRecruiterNotes" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_CandidateRecruiterNotes_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "CandidateAccessAuditEntries" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "RecruiterName" character varying(160) NOT NULL,
                "RecruiterEmail" character varying(240) NOT NULL,
                "OrganizationName" character varying(180) NOT NULL,
                "Action" character varying(80) NOT NULL,
                "Summary" character varying(500) NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_CandidateAccessAuditEntries" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_CandidateAccessAuditEntries_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "AxiPassportDocuments" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "DocumentType" character varying(120) NOT NULL,
                "FileName" character varying(240) NOT NULL,
                "FileUrl" character varying(1000) NOT NULL,
                "VerificationStatus" character varying(80) NOT NULL,
                "UploadedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_AxiPassportDocuments" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_AxiPassportDocuments_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "AxiPassportVerificationItems" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "InformationName" character varying(160) NOT NULL,
                "VerificationStatus" character varying(80) NOT NULL,
                "VerificationSource" character varying(160) NOT NULL,
                "VerifiedBy" character varying(160) NOT NULL,
                "VerifiedAt" timestamp with time zone NULL,
                "VerificationMethod" character varying(160) NOT NULL,
                "Notes" character varying(1000) NOT NULL,
                CONSTRAINT "PK_AxiPassportVerificationItems" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_AxiPassportVerificationItems_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "AxiPassportAnalyticsSnapshots" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "AxiCoreUserId" uuid NOT NULL,
                "CalculationVersion" character varying(40) NOT NULL,
                "EmployabilityScore" integer NOT NULL,
                "PlacementReadinessPercent" integer NOT NULL,
                "ProfileCompletionPercent" integer NOT NULL,
                "TrustScore" integer NOT NULL,
                "SnapshotJson" text NOT NULL,
                "CalculatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_AxiPassportAnalyticsSnapshots" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_AxiPassportAnalyticsSnapshots_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "JobPostings" (
                "Id" uuid NOT NULL,
                "RecruiterOrganizationId" uuid NOT NULL,
                "Title" character varying(180) NOT NULL,
                "RoleCategory" character varying(120) NOT NULL,
                "Description" character varying(3000) NOT NULL,
                "RequiredSkills" character varying(1200) NOT NULL,
                "TechnologyStack" character varying(800) NOT NULL,
                "Location" character varying(160) NOT NULL,
                "WorkMode" character varying(80) NOT NULL,
                "EmploymentType" character varying(80) NOT NULL,
                "ExperienceLevel" character varying(120) NOT NULL,
                "SalaryRange" character varying(120) NOT NULL,
                "MinimumReadinessScore" integer NOT NULL,
                "Status" character varying(80) NOT NULL,
                "PostedAt" timestamp with time zone NOT NULL,
                "ClosesAt" timestamp with time zone NULL,
                CONSTRAINT "PK_JobPostings" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_JobPostings_RecruiterOrganizations_RecruiterOrganizationId" FOREIGN KEY ("RecruiterOrganizationId") REFERENCES "RecruiterOrganizations" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "JobApplications" (
                "Id" uuid NOT NULL,
                "JobPostingId" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "Status" character varying(80) NOT NULL,
                "MatchScore" integer NOT NULL,
                "CoverNote" character varying(2000) NOT NULL,
                "AppliedAt" timestamp with time zone NOT NULL,
                "UpdatedAt" timestamp with time zone NULL,
                CONSTRAINT "PK_JobApplications" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_JobApplications_JobPostings_JobPostingId" FOREIGN KEY ("JobPostingId") REFERENCES "JobPostings" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_JobApplications_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "AxiHireUserCredentials" (
                "Id" uuid NOT NULL,
                "UserName" character varying(80) NOT NULL,
                "NormalizedUserName" character varying(80) NOT NULL,
                "Email" character varying(240) NOT NULL,
                "NormalizedEmail" character varying(240) NOT NULL,
                "DisplayName" character varying(160) NOT NULL,
                "Role" character varying(40) NOT NULL,
                "PasswordHash" text NOT NULL,
                "PasswordSalt" text NOT NULL,
                "CandidatePassportSnapshotId" uuid NULL,
                "RecruiterOrganizationId" uuid NULL,
                "IsActive" boolean NOT NULL,
                "MustChangePassword" boolean NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                "LastLoginAt" timestamp with time zone NULL,
                CONSTRAINT "PK_AxiHireUserCredentials" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_AxiHireUserCredentials_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_AxiHireUserCredentials_RecruiterOrganizations_RecruiterOrganizationId" FOREIGN KEY ("RecruiterOrganizationId") REFERENCES "RecruiterOrganizations" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_CandidateShortlistEntries_CandidatePassportSnapshotId_RecruiterEmail" ON "CandidateShortlistEntries" ("CandidatePassportSnapshotId", "RecruiterEmail");
            CREATE INDEX IF NOT EXISTS "IX_CandidateRecruiterNotes_CandidatePassportSnapshotId" ON "CandidateRecruiterNotes" ("CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_CandidateAccessAuditEntries_CandidatePassportSnapshotId" ON "CandidateAccessAuditEntries" ("CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_AxiPassportDocuments_CandidatePassportSnapshotId" ON "AxiPassportDocuments" ("CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_AxiPassportVerificationItems_CandidatePassportSnapshotId" ON "AxiPassportVerificationItems" ("CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_AxiPassportAnalyticsSnapshots_CandidatePassportSnapshotId_CalculatedAt" ON "AxiPassportAnalyticsSnapshots" ("CandidatePassportSnapshotId", "CalculatedAt");
            CREATE INDEX IF NOT EXISTS "IX_AxiPassportAnalyticsSnapshots_AxiCoreUserId" ON "AxiPassportAnalyticsSnapshots" ("AxiCoreUserId");
            CREATE INDEX IF NOT EXISTS "IX_JobPostings_Status_RoleCategory_Location" ON "JobPostings" ("Status", "RoleCategory", "Location");
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_JobApplications_JobPostingId_CandidatePassportSnapshotId" ON "JobApplications" ("JobPostingId", "CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_JobApplications_CandidatePassportSnapshotId_AppliedAt" ON "JobApplications" ("CandidatePassportSnapshotId", "AppliedAt");
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_AxiHireUserCredentials_NormalizedUserName" ON "AxiHireUserCredentials" ("NormalizedUserName");
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_AxiHireUserCredentials_NormalizedEmail_Role" ON "AxiHireUserCredentials" ("NormalizedEmail", "Role");
            """);
    }
}
