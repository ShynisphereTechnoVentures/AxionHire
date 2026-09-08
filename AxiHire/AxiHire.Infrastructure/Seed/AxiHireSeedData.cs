using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using AxiHire.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace AxiHire.Infrastructure.Seed;

public static class AxiHireSeedData
{
    private static readonly Guid DemoAxiCoreUserId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const string StudentUserName = "student1";
    private const string StudentEmail = "student1@axionora.local";
    private const string StudentInitialPassword = "Student1@123";
    private const string RecruiterUserName = "recruiter";
    private const string RecruiterEmail = "recruiter@axionora.local";
    private const string RecruiterInitialPassword = "Recruiter@123";

    /// <summary>
    /// Performs the seed operation for AxiHireSeedData.
    /// </summary>
    public static async Task SeedAsync(
        AxiHireDbContext context,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Entering -> AxiHire.Infrastructure -> Seed -> AxiHireSeedData.cs -> SeedAsync");
        try
        {
            var candidate = await context.CandidatePassportSnapshots
                .FirstOrDefaultAsync(x => x.AxiCoreUserId == DemoAxiCoreUserId, cancellationToken);

            if (candidate == null)
            {
                candidate = new CandidatePassportSnapshot
                {
                    AxiCoreUserId = DemoAxiCoreUserId,
                    CreatedAt = DateTime.UtcNow
                };
                context.CandidatePassportSnapshots.Add(candidate);
            }

            ApplyCandidateProfile(candidate);
            await context.SaveChangesAsync(cancellationToken);

            await EnsureEvidenceAsync(context, candidate, cancellationToken);
            await EnsureRecruiterWorkflowAsync(context, candidate, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AxiHire.Infrastructure -> Seed -> AxiHireSeedData.cs -> SeedAsync -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AxiHire.Infrastructure -> Seed -> AxiHireSeedData.cs -> SeedAsync");
        }
    }

    /// <summary>
    /// Applies candidate profile for AxiHireSeedData.
    /// </summary>
    private static void ApplyCandidateProfile(CandidatePassportSnapshot candidate)
    {
        candidate.DisplayName = "Student1";
        candidate.Headline = "Junior full-stack learner ready for verification";
        candidate.PrimarySkill = "C# / Blazor";
        candidate.SkillSummary = "Evidence-backed learner profile combining AxiPlus training signals, AxiForge coding evidence, profile documents, and recruiter-safe verification history.";
        candidate.ReadinessScore = 72;
        candidate.VerificationStatus = "Verified";
        candidate.MobileNumber = "+91 90000 00000";
        candidate.EmailAddress = StudentEmail;
        candidate.CurrentAddress = "Bengaluru, Karnataka";
        candidate.PreferredLanguage = "English";
        candidate.CollegeOrUniversity = "Axionora Demo Institute";
        candidate.Degree = "B.Tech";
        candidate.BranchOrSpecialization = "Computer Science";
        candidate.ExpectedGraduationYear = DateTime.UtcNow.Year + 1;
        candidate.CgpaOrPercentage = "8.4 CGPA";
        candidate.CurrentStatus = "Undergraduate";
        candidate.DesiredJobRole = "Full Stack Developer";
        candidate.PreferredTechnologyStack = ".NET, Blazor, PostgreSQL, Azure";
        candidate.PreferredLocation = "Bengaluru / Remote";
        candidate.WorkPreference = "Remote/Hybrid";
        candidate.WillingToRelocate = true;
        candidate.ProgrammingLanguages = "C#, JavaScript, SQL";
        candidate.Frameworks = ".NET, Blazor, ASP.NET Core";
        candidate.Databases = "PostgreSQL, SQL Server";
        candidate.CloudPlatforms = "Azure";
        candidate.Tools = "Git, Docker, Visual Studio, VS Code";
        candidate.Certifications = "AxiForge Coding Readiness";
        candidate.PreviousProjects = "Student learning dashboard; Coding practice IDE; Placement readiness tracker";
        candidate.GitHubProfile = "https://github.com/axionora/student1";
        candidate.PortfolioWebsite = "https://portfolio.axionora.local/student1";
        candidate.LinkedInProfile = "https://linkedin.com/in/axionora-student1";
        candidate.ResumeUploaded = true;
        candidate.PortfolioAvailable = true;
        candidate.MockInterviewCompleted = true;
        candidate.InternshipCompleted = true;
        candidate.TermsAccepted = true;
        candidate.PrivacyConsent = true;
        candidate.DataProcessingConsent = true;
        candidate.EducationVerificationConsent = true;
        candidate.EmploymentVerificationConsent = true;
        candidate.EmployerProfileSharingConsent = true;
        candidate.PersonalIdentityStatus = "Self-Declared";
        candidate.VerifiedIdentityStatus = "Document Verified";
        candidate.DynamicProfessionalStatus = "Platform Generated";
        candidate.LastSyncedAt = DateTime.UtcNow;
        candidate.UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Ensures evidence for AxiHireSeedData.
    /// </summary>
    private static async Task EnsureEvidenceAsync(
        AxiHireDbContext context,
        CandidatePassportSnapshot candidate,
        CancellationToken cancellationToken)
    {
        if (!await context.AxiPassportDocuments.AnyAsync(
                x => x.CandidatePassportSnapshotId == candidate.Id,
                cancellationToken))
        {
            context.AxiPassportDocuments.AddRange(
                Document(candidate.Id, "Resume", "regression-candidate-resume.pdf", "Document Verified", -8),
                Document(candidate.Id, "Academic Certificates", "academic-certificate.pdf", "Verification Requested", -6),
                Document(candidate.Id, "Portfolio Documents", "portfolio-evidence.pdf", "Self-Declared", -4));
        }

        if (!await context.AxiPassportVerificationItems.AnyAsync(
                x => x.CandidatePassportSnapshotId == candidate.Id,
                cancellationToken))
        {
            context.AxiPassportVerificationItems.AddRange(
                Verification(candidate.Id, "Email", "Verified", "AxiCore", "Axionora", "Email confirmation", -10),
                Verification(candidate.Id, "Degree", "Verification Requested", "Axionora Demo Institute", "Academic Ops", "Document review", -5),
                Verification(candidate.Id, "Skills", "Platform Generated", "AxiForge", "AxiForge Judge", "Coding practice and assessments", -2),
                Verification(candidate.Id, "Internship", "Mentor Verified", "Axionora Mentor", "Demo Mentor", "Mentor evaluation", -1));
        }
    }

    /// <summary>
    /// Ensures recruiter workflow for AxiHireSeedData.
    /// </summary>
    private static async Task EnsureRecruiterWorkflowAsync(
        AxiHireDbContext context,
        CandidatePassportSnapshot candidate,
        CancellationToken cancellationToken)
    {
        var organization = await context.RecruiterOrganizations
            .FirstOrDefaultAsync(
                x => x.ContactEmail == RecruiterEmail ||
                    x.ContactEmail == "recruiter.demo@axionora.com" ||
                    x.Name == "Axionora Demo Recruiter",
                cancellationToken);

        if (organization == null)
        {
            organization = new RecruiterOrganization
            {
                IsVerified = true,
                CreatedAt = DateTime.UtcNow
            };
            context.RecruiterOrganizations.Add(organization);
        }

        organization.Name = "Recruiter";
        organization.ContactEmail = RecruiterEmail;
        organization.IsVerified = true;

        if (!await context.CandidateVerificationInvites.AnyAsync(
                x => x.CandidatePassportSnapshotId == candidate.Id,
                cancellationToken))
        {
            context.CandidateVerificationInvites.Add(new CandidateVerificationInvite
            {
                CandidatePassportSnapshot = candidate,
                RecruiterOrganization = organization,
                Status = "Invited",
                VerificationCode = "AXH-DEMO",
                AccessToken = "demo-access-token",
                VerificationUrl = "http://localhost:5268/verify/AXH-DEMO",
                InvitedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(14)
            });
        }

        if (!await context.CandidateShortlistEntries.AnyAsync(
                x => x.CandidatePassportSnapshotId == candidate.Id,
                cancellationToken))
        {
            context.CandidateShortlistEntries.Add(new CandidateShortlistEntry
            {
                CandidatePassportSnapshot = candidate,
                RecruiterOrganization = organization,
                RecruiterName = "Demo Recruiter",
                RecruiterEmail = organization.ContactEmail,
                OrganizationName = organization.Name,
                IsActive = true,
                ShortlistedAt = DateTime.UtcNow
            });
        }

        if (!await context.CandidateRecruiterNotes.AnyAsync(
                x => x.CandidatePassportSnapshotId == candidate.Id,
                cancellationToken))
        {
            context.CandidateRecruiterNotes.Add(new CandidateRecruiterNote
            {
                CandidatePassportSnapshot = candidate,
                RecruiterOrganization = organization,
                RecruiterName = "Demo Recruiter",
                RecruiterEmail = organization.ContactEmail,
                OrganizationName = organization.Name,
                NoteText = "Strong fundamentals and verified readiness score. Schedule first technical screen.",
                Visibility = "RecruiterPrivate",
                CreatedAt = DateTime.UtcNow
            });
        }

        if (!await context.CandidateAccessAuditEntries.AnyAsync(
                x => x.CandidatePassportSnapshotId == candidate.Id,
                cancellationToken))
        {
            context.CandidateAccessAuditEntries.Add(new CandidateAccessAuditEntry
            {
                CandidatePassportSnapshot = candidate,
                RecruiterOrganization = organization,
                RecruiterName = "System",
                RecruiterEmail = "system@axionora.local",
                OrganizationName = "AxiHire",
                Action = "SnapshotSynced",
                Summary = "Initial recruiter-safe candidate snapshot synced.",
                CreatedAt = DateTime.UtcNow
            });
        }

        await EnsureHiringMarketAsync(context, organization, candidate, cancellationToken);
        await EnsureCredentialsAsync(context, candidate, organization, cancellationToken);
    }

    /// <summary>
    /// Ensures credentials for AxiHireSeedData.
    /// </summary>
    private static async Task EnsureCredentialsAsync(
        AxiHireDbContext context,
        CandidatePassportSnapshot candidate,
        RecruiterOrganization organization,
        CancellationToken cancellationToken)
    {
        await EnsureCredentialAsync(
            context,
            StudentUserName,
            StudentEmail,
            "Student1",
            "Student",
            StudentInitialPassword,
            candidate.Id,
            null,
            cancellationToken);

        await EnsureCredentialAsync(
            context,
            RecruiterUserName,
            RecruiterEmail,
            "Recruiter",
            "Employer",
            RecruiterInitialPassword,
            null,
            organization.Id,
            cancellationToken);
    }

    /// <summary>
    /// Ensures credential for AxiHireSeedData.
    /// </summary>
    private static async Task EnsureCredentialAsync(
        AxiHireDbContext context,
        string userName,
        string email,
        string displayName,
        string role,
        string initialPassword,
        Guid? candidateId,
        Guid? organizationId,
        CancellationToken cancellationToken)
    {
        var normalizedUserName = Normalize(userName);
        var normalizedEmail = Normalize(email);
        var credential = await context.AxiHireUserCredentials
            .FirstOrDefaultAsync(
                x => x.NormalizedUserName == normalizedUserName ||
                    (x.NormalizedEmail == normalizedEmail && x.Role == role),
                cancellationToken);

        if (credential == null)
        {
            credential = new AxiHireUserCredential
            {
                CreatedAt = DateTime.UtcNow,
                MustChangePassword = true
            };
            AxiHireCredentialHasher.SetPassword(credential, initialPassword);
            context.AxiHireUserCredentials.Add(credential);
        }

        credential.UserName = userName;
        credential.NormalizedUserName = normalizedUserName;
        credential.Email = email;
        credential.NormalizedEmail = normalizedEmail;
        credential.DisplayName = displayName;
        credential.Role = role;
        credential.CandidatePassportSnapshotId = candidateId;
        credential.RecruiterOrganizationId = organizationId;
        credential.IsActive = true;
    }

    /// <summary>
    /// Ensures hiring market for AxiHireSeedData.
    /// </summary>
    private static async Task EnsureHiringMarketAsync(
        AxiHireDbContext context,
        RecruiterOrganization organization,
        CandidatePassportSnapshot candidate,
        CancellationToken cancellationToken)
    {
        if (!await context.JobPostings.AnyAsync(cancellationToken))
        {
            var fullStackJob = Job(
                organization,
                "Junior Full Stack Developer",
                "Software Engineering",
                "Build student-facing workflow tools, Blazor dashboards, and API integrations for education products.",
                "C#, Blazor, ASP.NET Core, SQL, Git",
                ".NET, Blazor, PostgreSQL, Azure",
                "Bengaluru",
                "Hybrid",
                "Full-time",
                "Fresher / 0-1 years",
                "4-6 LPA",
                60,
                -12,
                30);

            context.JobPostings.AddRange(
                fullStackJob,
                Job(
                    organization,
                    "AxiForge Coding Practice Intern",
                    "Coding Platform",
                    "Support coding challenge validation, problem tagging, and learner analytics for AxiForge.",
                    "C#, JavaScript, Problem Solving, SQL",
                    "C#, JavaScript, Judge0, PostgreSQL",
                    "Remote",
                    "Remote",
                    "Internship",
                    "Student / Internship",
                    "Stipend",
                    45,
                    -8,
                    21),
                Job(
                    organization,
                    "Placement Readiness Analyst",
                    "Career Operations",
                    "Review AxiPassport evidence, profile quality, and placement readiness signals for employer matching.",
                    "Excel, SQL, Communication, Analytics",
                    "SQL, Analytics, AxiPassport",
                    "Chennai",
                    "On-site",
                    "Full-time",
                    "Fresher",
                    "3-5 LPA",
                    50,
                    -5,
                    45));

            context.JobApplications.Add(new JobApplication
            {
                JobPosting = fullStackJob,
                CandidatePassportSnapshot = candidate,
                Status = "Applied",
                MatchScore = 82,
                CoverNote = "I want to work on Blazor dashboards and education workflow tools.",
                AppliedAt = DateTime.UtcNow.AddDays(-2)
            });

            return;
        }

        var firstJob = await context.JobPostings
            .OrderByDescending(x => x.PostedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (firstJob != null &&
            !await context.JobApplications.AnyAsync(
                x => x.CandidatePassportSnapshotId == candidate.Id,
                cancellationToken))
        {
            context.JobApplications.Add(new JobApplication
            {
                JobPostingId = firstJob.Id,
                CandidatePassportSnapshotId = candidate.Id,
                Status = "Applied",
                MatchScore = 78,
                CoverNote = "I am interested in roles that match my .NET, Blazor, and SQL profile.",
                AppliedAt = DateTime.UtcNow.AddDays(-1)
            });
        }
    }

    /// <summary>
    /// Performs the job operation for AxiHireSeedData.
    /// </summary>
    private static JobPosting Job(
        RecruiterOrganization organization,
        string title,
        string roleCategory,
        string description,
        string requiredSkills,
        string technologyStack,
        string location,
        string workMode,
        string employmentType,
        string experienceLevel,
        string salaryRange,
        int minimumReadinessScore,
        int postedDaysOffset,
        int closesInDays)
    {
        return new JobPosting
        {
            RecruiterOrganization = organization,
            Title = title,
            RoleCategory = roleCategory,
            Description = description,
            RequiredSkills = requiredSkills,
            TechnologyStack = technologyStack,
            Location = location,
            WorkMode = workMode,
            EmploymentType = employmentType,
            ExperienceLevel = experienceLevel,
            SalaryRange = salaryRange,
            MinimumReadinessScore = minimumReadinessScore,
            Status = "Open",
            PostedAt = DateTime.UtcNow.AddDays(postedDaysOffset),
            ClosesAt = DateTime.UtcNow.AddDays(closesInDays)
        };
    }

    /// <summary>
    /// Performs the document operation for AxiHireSeedData.
    /// </summary>
    private static AxiPassportDocument Document(
        Guid candidateId,
        string type,
        string fileName,
        string status,
        int daysOffset)
    {
        return new AxiPassportDocument
        {
            CandidatePassportSnapshotId = candidateId,
            DocumentType = type,
            FileName = fileName,
            FileUrl = $"https://docs.axionora.local/demo/{fileName}",
            VerificationStatus = status,
            UploadedAt = DateTime.UtcNow.AddDays(daysOffset)
        };
    }

    /// <summary>
    /// Performs the verification operation for AxiHireSeedData.
    /// </summary>
    private static AxiPassportVerificationItem Verification(
        Guid candidateId,
        string informationName,
        string status,
        string source,
        string verifiedBy,
        string method,
        int daysOffset)
    {
        return new AxiPassportVerificationItem
        {
            CandidatePassportSnapshotId = candidateId,
            InformationName = informationName,
            VerificationStatus = status,
            VerificationSource = source,
            VerifiedBy = verifiedBy,
            VerifiedAt = DateTime.UtcNow.AddDays(daysOffset),
            VerificationMethod = method
        };
    }

    /// <summary>
    /// Normalizes data for AxiHireSeedData.
    /// </summary>
    private static string Normalize(string value) =>
        value.Trim().ToUpperInvariant();
}
