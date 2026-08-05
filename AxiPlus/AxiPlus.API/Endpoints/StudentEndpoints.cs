using AxiPlus.Application.DTOs.Students;
using AxiPlus.API.Filters;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using AxiPlus.API.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using AxiPlus.Domain.Enums;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using System.Security.Cryptography;

namespace AxiPlus.API.Endpoints;

public static class StudentEndpoints
{        
    public static void MapStudentEndpoints(
        this WebApplication app)
   {
        var group = app.MapGroup("/api/students");
        group.AddEndpointFilter<FunctionTraceEndpointFilter>();

        group.MapPost("/register", async (
    RegisterStudentDto dto,
    AppDbContext context,
    BatchAllocationService batchService,
    AxiCoreAccountProvisioningService axiCoreProvisioningService,
    IAxiPassportService passportService,
    RegistrationCredentialEmailService credentialEmailService,
    CancellationToken cancellationToken) =>
       {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var plan = StudentRegistrationPlan.Find(dto.PlanCode);

            if (plan == null)
           {
                return Results.BadRequest(
                    "Choose a valid plan: Basic, Training, or Premium.");
            }

            if (string.IsNullOrWhiteSpace(dto.FullName) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.PhoneNumber))
           {
                return Results.BadRequest(
                    "Full name, email, and mobile number are required.");
            }

            if (!dto.TermsAccepted ||
                !dto.PrivacyPolicyAccepted ||
                !dto.DataProcessingConsent)
           {
                return Results.BadRequest(
                    "Terms, privacy policy, and data processing consent are required.");
            }

            var exists = await context.Users
                .AnyAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken);

            if (exists)
           {
                return Results.BadRequest(
                    "Email already exists");
            }

            var selectedTrack = await ResolveRegistrationTrackAsync(
                context,
                dto.TrackId,
                cancellationToken);

            if (selectedTrack == null)
           {
                return Results.BadRequest(
                    "Selected track not found.");
            }

            var studentRole = await context.Roles
                .FirstOrDefaultAsync(x => x.Name == "Student", cancellationToken);

            if (studentRole == null)
           {
                return Results.BadRequest(
                    "Student role not found. Run seed data before registration.");
            }

            var allocatedBatch = plan.IncludesAxiPlus
                ? await batchService.AllocateBatchAsync(selectedTrack)
                : null;

            var temporaryPassword = GenerateTemporaryPassword();
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(temporaryPassword);

            var user = new User
           {        
                Id = Guid.NewGuid(),

                FullName = dto.FullName.Trim(),

                Email = normalizedEmail,

                PasswordHash = passwordHash,

                RoleId = studentRole.Id,

                IsActive = true,

                MustResetPassword = true,

                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);

            var student = new Student
           {      
                Id = Guid.NewGuid(),

                UserId = user.Id,

                BatchId = allocatedBatch?.Id,

                TrackId = selectedTrack.Id,

                FullName = dto.FullName.Trim(),

                Email = normalizedEmail,

                PhoneNumber = dto.PhoneNumber.Trim(),

                CollegeName = dto.CollegeName.Trim(),

                JoinedDate = DateTime.UtcNow,

                Gender = dto.Gender.Trim(),

                Address = dto.CurrentAddress.Trim(),

                CreatedAt = DateTime.UtcNow,

                UpdatedAt = DateTime.UtcNow
            };

            context.Students.Add(student);

            context.StudentBillingAccounts.Add(
                CreateBillingAccount(student.Id, plan));

            await AssignTrackModulesAsync(
                context,
                student,
                selectedTrack.Id,
                plan.IncludesAxiPlus,
                cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            var axiCoreUserId = await axiCoreProvisioningService.ProvisionStudentAsync(
                dto.FullName.Trim(),
                normalizedEmail,
                passwordHash,
                plan.GetProductStatuses(),
                true,
                cancellationToken);

            await passportService.SaveAsync(
                axiCoreUserId,
                ToInitialPassportRequest(dto, axiCoreUserId, student),
                cancellationToken);

            await credentialEmailService.SendTemporaryCredentialsAsync(
                normalizedEmail,
                dto.FullName.Trim(),
                temporaryPassword,
                plan,
                cancellationToken);

            return Results.Ok(new
           {
                message = "Student registered successfully. Temporary login credentials have been generated and first-login password reset is required.",
                plan = plan.Name,
                axiPlusStatus = plan.IncludesAxiPlus
                    ? AxiCoreProductAccessStatuses.Active
                    : AxiCoreProductAccessStatuses.Inactive,
                axiForgeStatus = plan.IncludesAxiForge
                    ? AxiCoreProductAccessStatuses.Active
                    : AxiCoreProductAccessStatuses.Inactive,
                track = selectedTrack.Name,
                batch = allocatedBatch?.Name
            });
        });

        group.MapGet("/me",
        [Authorize(Roles = "Student")]
        async (
        ClaimsPrincipal user,
        AppDbContext context) =>
   {
        var email = user
            .FindFirst(ClaimTypes.Email)
            ?.Value;

        if (string.IsNullOrEmpty(email))
       {
            return Results.Unauthorized();
        }

        var student = await context.Students
            .Include(x => x.Batch)
            .Include(x => x.Track)
            .Include(x => x.BillingAccount)
            .FirstOrDefaultAsync(x =>
                x.Email == email);

        if (student == null)
       {
            return Results.NotFound();
        }

        var billing = await EnsureBillingAccountAsync(context, student);

        return Results.Ok(
            new StudentProfileDto
           {       
                FullName = student.FullName,

                Email = student.Email,

                Batch = student.Batch?.Name ?? "Pending upgrade",

                Track = student.Track.Name,

                JoinedDate = student.JoinedDate,

                PhoneNumber = student.PhoneNumber,

                Billing = MapBilling(billing)
            });
    });

        group.MapGet("/me/onboarding",
        [Authorize(Roles = "Student")]
        async (
        ClaimsPrincipal user,
        AppDbContext context,
        AxiCoreDbContext axiCoreContext,
        IAxiPassportService passportService,
        CancellationToken cancellationToken) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        var coreUser = await axiCoreContext.Users
            .FirstOrDefaultAsync(x => x.Email.ToLower() == student.Email.ToLower(), cancellationToken);

        var passport = coreUser == null
            ? null
            : await passportService.GetOrCreateAsync(
                coreUser.Id,
                student.FullName,
                student.Email,
                cancellationToken);

        return Results.Ok(ToOnboardingDto(student, passport));
    });

        group.MapPut("/me/onboarding",
        [Authorize(Roles = "Student")]
        async (
        StudentOnboardingDto dto,
        ClaimsPrincipal user,
        AppDbContext context,
        AxiCoreDbContext axiCoreContext,
        IAxiPassportService passportService,
        CancellationToken cancellationToken) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        var accountEmail = student.Email;

        student.FullName = Clean(dto.FullName, student.FullName);
        student.PhoneNumber = Clean(dto.MobileNumber, student.PhoneNumber);
        student.Email = accountEmail;
        student.CollegeName = Clean(dto.CollegeOrUniversity, student.CollegeName);
        student.Gender = Clean(dto.Gender, student.Gender);
        student.Address = Clean(dto.CurrentAddress, student.Address);
        student.UpdatedAt = DateTime.UtcNow;

        var coreUser = await axiCoreContext.Users
            .FirstOrDefaultAsync(x => x.Email.ToLower() == accountEmail.ToLower(), cancellationToken);

        if (coreUser == null)
       {
            return Results.BadRequest("AxiCore account not found for this student.");
        }

        coreUser.FullName = student.FullName;
        coreUser.Email = accountEmail;

        var passportRequest = ToPassportRequest(dto, coreUser.Id, student);
        var passport = await passportService.SaveAsync(coreUser.Id, passportRequest, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
        await axiCoreContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(ToOnboardingDto(student, passport));
    });

        group.MapPut("/me/billing",
        [Authorize(Roles = "Student")]
        async (
        UpdateStudentBillingDto dto,
        ClaimsPrincipal user,
        AppDbContext context) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        var billing = await EnsureBillingAccountAsync(context, student);
        billing.AutoPayEnabled = dto.AutoPayEnabled;
        billing.UpiId = dto.UpiId.Trim();
        billing.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        return Results.Ok(MapBilling(billing));
    });

        group.MapGet("/me/payments",
        [Authorize(Roles = "Student")]
        async (
        ClaimsPrincipal user,
        AppDbContext context) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        var payments = await context.StudentPayments
            .Where(x => x.StudentId == student.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => MapPayment(x))
            .ToListAsync();

        return Results.Ok(payments);
    });

        group.MapGet("/me/payments/upcoming",
        [Authorize(Roles = "Student")]
        async (
        ClaimsPrincipal user,
        AppDbContext context) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        var billing = await EnsureBillingAccountAsync(context, student);

        return Results.Ok(new StudentPaymentDto
       {      
            PaymentId = Guid.Empty,
            Amount = billing.MonthlyFee,
            Currency = billing.Currency,
            Status = PaymentStatus.Pending,
            Method = billing.AutoPayEnabled ? "UPI Autopay" : "UPI",
            UpiId = billing.UpiId,
            ProviderReference = "Upcoming",
            DueDate = billing.NextDueDate,
            GraceEndsAt = billing.GraceEndsAt,
            CreatedAt = DateTime.UtcNow
        });
    });

        group.MapGet("/me/plans",
        [Authorize(Roles = "Student")]
        async (
        ClaimsPrincipal user,
        AppDbContext context) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        var billing = await EnsureBillingAccountAsync(context, student);

        return Results.Ok(GetPlans(billing));
    });

        group.MapPost("/me/plans/{planCode}",
        [Authorize(Roles = "Student")]
        async (
        string planCode,
        ClaimsPrincipal user,
        AppDbContext context,
        AxiCoreDbContext axiCoreContext,
        BatchAllocationService batchService,
        CancellationToken cancellationToken) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        var plan = StudentRegistrationPlan.Find(planCode);

        if (plan == null)
       {
            return Results.BadRequest("Plan not found.");
        }

        var normalizedEmail = student.Email.Trim().ToLowerInvariant();
        var coreUser = await axiCoreContext.Users
            .FirstOrDefaultAsync(
                x => x.Email.ToLower() == normalizedEmail,
                cancellationToken);

        if (coreUser == null)
       {
            return Results.BadRequest("AxiCore account not found for this student.");
        }

        await ApplyProductAccessAsync(
            axiCoreContext,
            coreUser.Id,
            plan,
            cancellationToken);

        if (plan.IncludesAxiPlus)
       {
            await ActivateAxiPlusTrainingAsync(
                context,
                batchService,
                student,
                cancellationToken);
        }
        else
       {
            await LockAxiPlusModulesAsync(
                context,
                student.Id,
                cancellationToken);
        }

        var billing = await EnsureBillingAccountAsync(context, student);
        billing.MonthlyFee = plan.MonthlyFee;
        billing.Currency = "INR";
        billing.Status = BillingStatus.PaymentDue;
        billing.NextDueDate = DateTime.UtcNow.Date.AddDays(15);
        billing.GraceEndsAt = billing.NextDueDate.AddDays(15);
        billing.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        await axiCoreContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(MapBilling(billing));
    });

        group.MapPost("/me/payments/upi",
        [Authorize(Roles = "Student")]
        async (
        UpdateStudentBillingDto dto,
        ClaimsPrincipal user,
        AppDbContext context) =>
   {
        var student = await GetStudentAsync(user, context);

        if (student == null)
       {
            return Results.NotFound();
        }

        if (string.IsNullOrWhiteSpace(dto.UpiId))
       {
            return Results.BadRequest("UPI ID is required.");
        }

        var billing = await EnsureBillingAccountAsync(context, student);
        billing.UpiId = dto.UpiId.Trim();
        billing.AutoPayEnabled = dto.AutoPayEnabled;
        billing.Status = BillingStatus.GracePeriod;
        billing.GraceEndsAt = billing.NextDueDate.AddDays(15);
        billing.UpdatedAt = DateTime.UtcNow;

        var payment = new StudentPayment
       {      
            StudentId = student.Id,
            Amount = billing.MonthlyFee,
            Currency = billing.Currency,
            Status = PaymentStatus.Pending,
            UpiId = billing.UpiId,
            DueDate = billing.NextDueDate,
            GraceEndsAt = billing.GraceEndsAt,
            ProviderReference = $"UPI-{DateTime.UtcNow:yyyyMMddHHmmss}"
        };

        context.StudentPayments.Add(payment);
        await context.SaveChangesAsync();

        return Results.Ok(MapPayment(payment));
    });

    }

    private static async Task<Track?> ResolveRegistrationTrackAsync(
        AppDbContext context,
        int? trackId,
        CancellationToken cancellationToken)
    {
        if (trackId.HasValue)
        {
            return await context.Tracks
                .FirstOrDefaultAsync(
                    x => x.Id == trackId.Value && x.IsActive,
                    cancellationToken);
        }

        return await context.Tracks
            .FirstOrDefaultAsync(
                x => x.Name == "Foundation" && x.IsActive,
                cancellationToken);
    }

    private static async Task AssignTrackModulesAsync(
        AppDbContext context,
        Student student,
        int trackId,
        bool unlockFirstModule,
        CancellationToken cancellationToken)
    {
        var moduleIds = await context.TrackModules
            .Where(x => x.TrackId == trackId)
            .OrderBy(x => x.Order)
            .Select(x => x.ModuleId)
            .ToListAsync(cancellationToken);

        for (var index = 0; index < moduleIds.Count; index++)
        {
            var isFirstUnlockedModule = unlockFirstModule && index == 0;
            context.StudentModules.Add(new StudentModule
            {
                Id = Guid.NewGuid(),
                Student = student,
                ModuleId = moduleIds[index],
                IsUnlocked = isFirstUnlockedModule,
                IsCompleted = false,
                ExamPassed = false,
                ExamAttempts = 0,
                ProgressPercentage = 0,
                Status = isFirstUnlockedModule
                    ? ModuleStatus.Active
                    : ModuleStatus.Locked,
                AssignedAt = DateTime.UtcNow
            });
        }
    }

    private static string GenerateTemporaryPassword()
    {
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string digits = "23456789";
        const string symbols = "!@#$%";
        const string all = lower + upper + digits + symbols;

        var password = new char[12];
        password[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        password[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        password[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        password[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];

        for (var index = 4; index < password.Length; index++)
        {
            password[index] = all[RandomNumberGenerator.GetInt32(all.Length)];
        }

        return new string(password.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToArray());
    }

    private static async Task<Student?> GetStudentAsync(
        ClaimsPrincipal user,
        AppDbContext context)
   {
        var email = user.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrWhiteSpace(email))
       {
            return null;
        }

        return await context.Students
            .Include(x => x.Track)
            .Include(x => x.BillingAccount)
            .FirstOrDefaultAsync(x => x.Email == email);
    }

    private static StudentBillingAccount CreateBillingAccount(
        Guid studentId,
        StudentRegistrationPlan? plan = null)
   {
        var dueDate = DateTime.UtcNow.Date.AddDays(15);

        return new StudentBillingAccount
       {      
            StudentId = studentId,
            MonthlyFee = plan?.MonthlyFee ?? 0,
            NextDueDate = dueDate,
            GraceEndsAt = dueDate.AddDays(15),
            Status = BillingStatus.Trial
        };
    }

    private static async Task<StudentBillingAccount> EnsureBillingAccountAsync(
        AppDbContext context,
        Student student)
   {
        var billing = student.BillingAccount ??
            await context.StudentBillingAccounts
                .FirstOrDefaultAsync(x => x.StudentId == student.Id);

        if (billing != null)
       {
            NormalizeBillingStatus(billing);
            return billing;
        }

        billing = CreateBillingAccount(student.Id);
        context.StudentBillingAccounts.Add(billing);
        await context.SaveChangesAsync();

        return billing;
    }

    private static void NormalizeBillingStatus(StudentBillingAccount billing)
   {
        var now = DateTime.UtcNow;

        if (billing.Status is BillingStatus.Active or BillingStatus.Trial)
       {
            return;
        }

        billing.Status = now > billing.GraceEndsAt
            ? BillingStatus.Locked
            : BillingStatus.GracePeriod;
    }

    private static StudentBillingDto MapBilling(StudentBillingAccount billing)
   {
        NormalizeBillingStatus(billing);

        return new StudentBillingDto
       {       
            CurrentPlanCode = GetCurrentPlanCode(billing.MonthlyFee),
            CurrentPlanName = GetCurrentPlanName(billing.MonthlyFee),
            MonthlyFee = billing.MonthlyFee,
            Currency = billing.Currency,
            NextDueDate = billing.NextDueDate,
            GraceEndsAt = billing.GraceEndsAt,
            Status = billing.Status,
            AutoPayEnabled = billing.AutoPayEnabled,
            UpiId = billing.UpiId,
            DaysRemaining = Math.Max(
                0,
                (billing.GraceEndsAt.Date - DateTime.UtcNow.Date).Days),
            IsLocked = billing.Status == BillingStatus.Locked
        };
    }

    private static StudentPaymentDto MapPayment(StudentPayment payment)
   {
        return new StudentPaymentDto
       {     
            PaymentId = payment.Id,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Status = payment.Status,
            Method = payment.Method,
            UpiId = payment.UpiId,
            ProviderReference = payment.ProviderReference,
            DueDate = payment.DueDate,
            GraceEndsAt = payment.GraceEndsAt,
            CreatedAt = payment.CreatedAt,
            PaidAt = payment.PaidAt
        };
    }

    private static StudentOnboardingDto ToOnboardingDto(
        Student student,
        AxiPassportProfileDto? passport)
    {
        return new StudentOnboardingDto
       {
            FullName = Clean(passport?.DisplayName, student.FullName),
            Email = student.Email,
            MobileNumber = Clean(passport?.MobileNumber, student.PhoneNumber),
            ProfilePhotoUrl = Clean(passport?.ProfilePhotoUrl),
            DateOfBirth = passport?.DateOfBirth,
            Gender = Clean(passport?.Gender, student.Gender),
            Nationality = Clean(passport?.Nationality),
            CurrentAddress = Clean(passport?.CurrentAddress, student.Address),
            PermanentAddress = Clean(passport?.PermanentAddress),
            PreferredLanguage = Clean(passport?.PreferredLanguage),
            GovernmentIdType = Clean(passport?.GovernmentIdType),
            GovernmentIdReference = Clean(passport?.GovernmentIdReference),
            StudentIdNumber = Clean(passport?.StudentIdNumber),
            CollegeIdNumber = Clean(passport?.CollegeIdNumber),
            HighestQualification = Clean(passport?.HighestQualification),
            CurrentQualification = Clean(passport?.CurrentQualification),
            SchoolName = Clean(passport?.SchoolName),
            HigherSecondarySchool = Clean(passport?.HigherSecondarySchool),
            Diploma = Clean(passport?.Diploma),
            CollegeOrUniversity = Clean(passport?.CollegeOrUniversity, student.CollegeName),
            Degree = Clean(passport?.Degree),
            BranchOrSpecialization = Clean(passport?.BranchOrSpecialization),
            YearOfAdmission = passport?.YearOfAdmission,
            ExpectedGraduationYear = passport?.ExpectedGraduationYear,
            GraduationYear = passport?.GraduationYear,
            CgpaOrPercentage = Clean(passport?.CgpaOrPercentage),
            Backlogs = Clean(passport?.Backlogs),
            CurrentStatus = Clean(passport?.CurrentStatus),
            CurrentCompany = Clean(passport?.CurrentCompany),
            PreviousCompanies = Clean(passport?.PreviousCompanies),
            JobTitle = Clean(passport?.JobTitle),
            YearsOfExperience = passport?.YearsOfExperience,
            EmploymentType = Clean(passport?.EmploymentType),
            Industry = Clean(passport?.Industry),
            CurrentSalary = passport?.CurrentSalary,
            ExpectedSalary = passport?.ExpectedSalary,
            NoticePeriod = Clean(passport?.NoticePeriod),
            WorkLocation = Clean(passport?.WorkLocation),
            WorkMode = Clean(passport?.WorkMode),
            DesiredJobRole = Clean(passport?.DesiredJobRole),
            PreferredTechnologyStack = Clean(passport?.PreferredTechnologyStack),
            PreferredIndustry = Clean(passport?.PreferredIndustry),
            PreferredLocation = Clean(passport?.PreferredLocation),
            WorkPreference = Clean(passport?.WorkPreference),
            WillingToRelocate = passport?.WillingToRelocate ?? false,
            PreferredCompanySize = Clean(passport?.PreferredCompanySize),
            ProgrammingLanguages = Clean(passport?.ProgrammingLanguages),
            Frameworks = Clean(passport?.Frameworks),
            Databases = Clean(passport?.Databases),
            CloudPlatforms = Clean(passport?.CloudPlatforms),
            Tools = Clean(passport?.Tools),
            Certifications = Clean(passport?.Certifications),
            PreviousProjects = Clean(passport?.PreviousProjects),
            GitHubProfile = Clean(passport?.GitHubProfile),
            PortfolioWebsite = Clean(passport?.PortfolioWebsite),
            LinkedInProfile = Clean(passport?.LinkedInProfile),
            StackOverflowProfile = Clean(passport?.StackOverflowProfile),
            KaggleProfile = Clean(passport?.KaggleProfile),
            BehanceOrDribbbleProfile = Clean(passport?.BehanceOrDribbbleProfile),
            ResumeUploaded = passport?.ResumeUploaded ?? false,
            PortfolioAvailable = passport?.PortfolioAvailable ?? false,
            MockInterviewCompleted = passport?.MockInterviewCompleted ?? false,
            InternshipCompleted = passport?.InternshipCompleted ?? false,
            PreferredJoiningDate = passport?.PreferredJoiningDate,
            ResumeUrl = FindDocumentUrl(passport, "Resume"),
            AcademicCertificatesUrl = FindDocumentUrl(passport, "Academic Certificates"),
            MarkSheetsUrl = FindDocumentUrl(passport, "Mark Sheets"),
            InternshipCertificatesUrl = FindDocumentUrl(passport, "Internship Certificates"),
            ExperienceLettersUrl = FindDocumentUrl(passport, "Experience Letters"),
            IdentityProofUrl = FindDocumentUrl(passport, "Identity Proof"),
            PortfolioDocumentUrl = FindDocumentUrl(passport, "Portfolio Documents"),
            EmergencyContactName = Clean(passport?.EmergencyContactName),
            EmergencyContactRelationship = Clean(passport?.EmergencyContactRelationship),
            EmergencyContactPhone = Clean(passport?.EmergencyContactPhone),
            EmergencyContactEmail = Clean(passport?.EmergencyContactEmail),
            TermsAccepted = passport?.TermsAccepted ?? true,
            PrivacyConsent = passport?.PrivacyConsent ?? true,
            DataProcessingConsent = passport?.DataProcessingConsent ?? true,
            EducationVerificationConsent = passport?.EducationVerificationConsent ?? false,
            EmploymentVerificationConsent = passport?.EmploymentVerificationConsent ?? false,
            EmployerProfileSharingConsent = passport?.EmployerProfileSharingConsent ?? false,
            CommunicationPreferences = Clean(passport?.CommunicationPreferences),
            MarketingPreferences = passport?.MarketingPreferences ?? false,
            DataSharingPreferences = Clean(passport?.DataSharingPreferences)
        };
    }

    private static SaveAxiPassportProfileRequestDto ToInitialPassportRequest(
        RegisterStudentDto dto,
        Guid axiCoreUserId,
        Student student)
    {
        return ToPassportRequest(
            new StudentOnboardingDto
           {
                FullName = dto.FullName,
                Email = dto.Email,
                MobileNumber = dto.PhoneNumber,
                Gender = dto.Gender,
                CurrentAddress = dto.CurrentAddress,
                CollegeOrUniversity = dto.CollegeName,
                TermsAccepted = dto.TermsAccepted,
                PrivacyConsent = dto.PrivacyPolicyAccepted,
                DataProcessingConsent = dto.DataProcessingConsent,
                CommunicationPreferences = "Email",
                CurrentStatus = "Student"
            },
            axiCoreUserId,
            student);
    }

    private static SaveAxiPassportProfileRequestDto ToPassportRequest(
        StudentOnboardingDto dto,
        Guid axiCoreUserId,
        Student student)
    {
        var request = new SaveAxiPassportProfileRequestDto
       {
            AxiCoreUserId = axiCoreUserId,
            DisplayName = Clean(dto.FullName, student.FullName),
            Headline = Clean(dto.DesiredJobRole, Clean(dto.CurrentStatus, "Student profile")),
            PrimarySkill = Clean(
                dto.PreferredTechnologyStack,
                Clean(dto.ProgrammingLanguages, "Learning")),
            SkillSummary = BuildSkillSummary(dto),
            VerificationStatus = "Self-Declared",
            ProfilePhotoUrl = Clean(dto.ProfilePhotoUrl),
            DateOfBirth = dto.DateOfBirth,
            Gender = Clean(dto.Gender),
            Nationality = Clean(dto.Nationality),
            MobileNumber = Clean(dto.MobileNumber, student.PhoneNumber),
            EmailAddress = student.Email,
            CurrentAddress = Clean(dto.CurrentAddress),
            PermanentAddress = Clean(dto.PermanentAddress),
            PreferredLanguage = Clean(dto.PreferredLanguage),
            GovernmentIdType = Clean(dto.GovernmentIdType),
            GovernmentIdReference = Clean(dto.GovernmentIdReference),
            StudentIdNumber = Clean(dto.StudentIdNumber),
            CollegeIdNumber = Clean(dto.CollegeIdNumber),
            HighestQualification = Clean(dto.HighestQualification),
            CurrentQualification = Clean(dto.CurrentQualification),
            SchoolName = Clean(dto.SchoolName),
            HigherSecondarySchool = Clean(dto.HigherSecondarySchool),
            Diploma = Clean(dto.Diploma),
            CollegeOrUniversity = Clean(dto.CollegeOrUniversity, student.CollegeName),
            Degree = Clean(dto.Degree),
            BranchOrSpecialization = Clean(dto.BranchOrSpecialization),
            YearOfAdmission = dto.YearOfAdmission,
            ExpectedGraduationYear = dto.ExpectedGraduationYear,
            GraduationYear = dto.GraduationYear,
            CgpaOrPercentage = Clean(dto.CgpaOrPercentage),
            Backlogs = Clean(dto.Backlogs),
            CurrentStatus = Clean(dto.CurrentStatus),
            CurrentCompany = Clean(dto.CurrentCompany),
            PreviousCompanies = Clean(dto.PreviousCompanies),
            JobTitle = Clean(dto.JobTitle),
            YearsOfExperience = dto.YearsOfExperience,
            EmploymentType = Clean(dto.EmploymentType),
            Industry = Clean(dto.Industry),
            CurrentSalary = dto.CurrentSalary,
            ExpectedSalary = dto.ExpectedSalary,
            NoticePeriod = Clean(dto.NoticePeriod),
            WorkLocation = Clean(dto.WorkLocation),
            WorkMode = Clean(dto.WorkMode),
            DesiredJobRole = Clean(dto.DesiredJobRole),
            PreferredTechnologyStack = Clean(dto.PreferredTechnologyStack),
            PreferredIndustry = Clean(dto.PreferredIndustry),
            PreferredLocation = Clean(dto.PreferredLocation),
            WorkPreference = Clean(dto.WorkPreference),
            WillingToRelocate = dto.WillingToRelocate,
            PreferredCompanySize = Clean(dto.PreferredCompanySize),
            ProgrammingLanguages = Clean(dto.ProgrammingLanguages),
            Frameworks = Clean(dto.Frameworks),
            Databases = Clean(dto.Databases),
            CloudPlatforms = Clean(dto.CloudPlatforms),
            Tools = Clean(dto.Tools),
            Certifications = Clean(dto.Certifications),
            PreviousProjects = Clean(dto.PreviousProjects),
            GitHubProfile = Clean(dto.GitHubProfile),
            PortfolioWebsite = Clean(dto.PortfolioWebsite),
            LinkedInProfile = Clean(dto.LinkedInProfile),
            StackOverflowProfile = Clean(dto.StackOverflowProfile),
            KaggleProfile = Clean(dto.KaggleProfile),
            BehanceOrDribbbleProfile = Clean(dto.BehanceOrDribbbleProfile),
            ResumeUploaded = dto.ResumeUploaded || !string.IsNullOrWhiteSpace(dto.ResumeUrl),
            PortfolioAvailable = dto.PortfolioAvailable ||
                !string.IsNullOrWhiteSpace(dto.PortfolioWebsite) ||
                !string.IsNullOrWhiteSpace(dto.PortfolioDocumentUrl),
            MockInterviewCompleted = dto.MockInterviewCompleted,
            InternshipCompleted = dto.InternshipCompleted,
            PreferredJoiningDate = dto.PreferredJoiningDate,
            EmergencyContactName = Clean(dto.EmergencyContactName),
            EmergencyContactRelationship = Clean(dto.EmergencyContactRelationship),
            EmergencyContactPhone = Clean(dto.EmergencyContactPhone),
            EmergencyContactEmail = Clean(dto.EmergencyContactEmail),
            TermsAccepted = dto.TermsAccepted,
            PrivacyConsent = dto.PrivacyConsent,
            DataProcessingConsent = dto.DataProcessingConsent,
            EducationVerificationConsent = dto.EducationVerificationConsent,
            EmploymentVerificationConsent = dto.EmploymentVerificationConsent,
            EmployerProfileSharingConsent = dto.EmployerProfileSharingConsent,
            CommunicationPreferences = Clean(dto.CommunicationPreferences),
            MarketingPreferences = dto.MarketingPreferences,
            DataSharingPreferences = Clean(dto.DataSharingPreferences),
            PersonalIdentityStatus = "Self-Declared",
            VerifiedIdentityStatus = "Self-Declared",
            DynamicProfessionalStatus = "Platform Generated"
        };

        request.Documents = BuildDocumentDtos(dto);
        request.VerificationItems = BuildVerificationItems(dto);
        return request;
    }

    private static async Task ApplyProductAccessAsync(
        AxiCoreDbContext context,
        Guid userId,
        StudentRegistrationPlan plan,
        CancellationToken cancellationToken)
    {
        foreach (var productAccess in plan.GetProductStatuses())
       {
            var access = await context.UserProductAccess
                .FirstOrDefaultAsync(
                    x => x.UserId == userId && x.ProductCode == productAccess.Key,
                    cancellationToken);

            if (access == null)
           {
                context.UserProductAccess.Add(new AxiCoreProductAccess
               {
                    UserId = userId,
                    ProductCode = productAccess.Key,
                    Status = productAccess.Value,
                    GrantedAt = DateTime.UtcNow
                });
                continue;
            }

            access.Status = productAccess.Value;
            access.ExpiresAt = null;

            if (productAccess.Value == AxiCoreProductAccessStatuses.Active)
           {
                access.GrantedAt = DateTime.UtcNow;
            }
        }
    }

    private static async Task ActivateAxiPlusTrainingAsync(
        AppDbContext context,
        BatchAllocationService batchService,
        Student student,
        CancellationToken cancellationToken)
    {
        var track = student.Track ??
            await context.Tracks.FirstAsync(x => x.Id == student.TrackId, cancellationToken);

        if (!student.BatchId.HasValue)
       {
            var allocatedBatch = await batchService.AllocateBatchAsync(track);
            student.BatchId = allocatedBatch.Id;
        }

        await EnsureStudentTrackModulesAsync(
            context,
            student,
            true,
            cancellationToken);
    }

    private static async Task EnsureStudentTrackModulesAsync(
        AppDbContext context,
        Student student,
        bool unlockFirstModule,
        CancellationToken cancellationToken)
    {
        var moduleIds = await context.TrackModules
            .Where(x => x.TrackId == student.TrackId)
            .OrderBy(x => x.Order)
            .Select(x => x.ModuleId)
            .ToListAsync(cancellationToken);

        var existingModules = await context.StudentModules
            .Where(x => x.StudentId == student.Id)
            .ToListAsync(cancellationToken);

        for (var index = 0; index < moduleIds.Count; index++)
       {
            var moduleId = moduleIds[index];
            var existing = existingModules.FirstOrDefault(x => x.ModuleId == moduleId);
            var isFirstUnlockedModule = unlockFirstModule && index == 0;

            if (existing == null)
           {
                context.StudentModules.Add(new StudentModule
               {
                    Id = Guid.NewGuid(),
                    StudentId = student.Id,
                    ModuleId = moduleId,
                    IsUnlocked = isFirstUnlockedModule,
                    IsCompleted = false,
                    ExamPassed = false,
                    ExamAttempts = 0,
                    ProgressPercentage = 0,
                    Status = isFirstUnlockedModule
                        ? ModuleStatus.Active
                        : ModuleStatus.Locked,
                    AssignedAt = DateTime.UtcNow
                });
                continue;
            }

            if (isFirstUnlockedModule && !existing.IsCompleted)
           {
                existing.IsUnlocked = true;
                existing.Status = ModuleStatus.Active;
            }
        }
    }

    private static async Task LockAxiPlusModulesAsync(
        AppDbContext context,
        Guid studentId,
        CancellationToken cancellationToken)
    {
        var modules = await context.StudentModules
            .Where(x => x.StudentId == studentId && !x.IsCompleted)
            .ToListAsync(cancellationToken);

        foreach (var module in modules)
       {
            module.IsUnlocked = false;
            module.Status = ModuleStatus.Locked;
        }
    }

    private static List<AxiPassportDocumentDto> BuildDocumentDtos(StudentOnboardingDto dto)
    {
        var documents = new List<AxiPassportDocumentDto>();
        AddDocument(documents, "Resume", dto.ResumeUrl);
        AddDocument(documents, "Academic Certificates", dto.AcademicCertificatesUrl);
        AddDocument(documents, "Mark Sheets", dto.MarkSheetsUrl);
        AddDocument(documents, "Internship Certificates", dto.InternshipCertificatesUrl);
        AddDocument(documents, "Experience Letters", dto.ExperienceLettersUrl);
        AddDocument(documents, "Identity Proof", dto.IdentityProofUrl);
        AddDocument(documents, "Portfolio Documents", dto.PortfolioDocumentUrl);
        return documents;
    }

    private static List<AxiPassportVerificationItemDto> BuildVerificationItems(
        StudentOnboardingDto dto)
    {
        return
        [
            new()
           {
                InformationName = "Name",
                VerificationStatus = "Self-Declared",
                VerificationSource = "Student",
                VerificationMethod = "AxiPlus onboarding"
            },
            new()
           {
                InformationName = "Email",
                VerificationStatus = "Self-Declared",
                VerificationSource = "Student",
                VerificationMethod = "AxiPlus onboarding"
            },
            new()
           {
                InformationName = "Mobile",
                VerificationStatus = "Self-Declared",
                VerificationSource = "Student",
                VerificationMethod = "AxiPlus onboarding"
            },
            new()
           {
                InformationName = "Education",
                VerificationStatus = dto.EducationVerificationConsent
                    ? "Verification Requested"
                    : "Self-Declared",
                VerificationSource = Clean(dto.CollegeOrUniversity, "Student"),
                VerificationMethod = dto.EducationVerificationConsent
                    ? "Consent captured for institution or document verification"
                    : "Self-declared profile"
            },
            new()
           {
                InformationName = "Work Experience",
                VerificationStatus = dto.EmploymentVerificationConsent
                    ? "Verification Requested"
                    : "Self-Declared",
                VerificationSource = Clean(dto.CurrentCompany, "Student"),
                VerificationMethod = dto.EmploymentVerificationConsent
                    ? "Consent captured for employer verification"
                    : "Self-declared profile"
            },
            new()
           {
                InformationName = "Skills",
                VerificationStatus = "Platform Generated",
                VerificationSource = "Axionora",
                VerificationMethod = "Learning, assessment, project, and practice data"
            }
        ];
    }

    private static string BuildSkillSummary(StudentOnboardingDto dto)
    {
        var parts = new[]
       {
            dto.ProgrammingLanguages,
            dto.Frameworks,
            dto.Databases,
            dto.CloudPlatforms,
            dto.Tools,
            dto.PreviousProjects
        }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .ToList();

        return parts.Count == 0
            ? "Profile details collected from AxiPlus onboarding."
            : string.Join(" | ", parts);
    }

    private static void AddDocument(
        List<AxiPassportDocumentDto> documents,
        string documentType,
        string fileUrl)
    {
        if (string.IsNullOrWhiteSpace(fileUrl))
       {
            return;
        }

        documents.Add(new AxiPassportDocumentDto
       {
            DocumentType = documentType,
            FileName = Path.GetFileName(fileUrl.Trim()),
            FileUrl = fileUrl.Trim(),
            VerificationStatus = "Self-Declared",
            UploadedAt = DateTime.UtcNow
        });
    }

    private static string FindDocumentUrl(
        AxiPassportProfileDto? passport,
        string documentType)
    {
        return passport?.Documents
            .FirstOrDefault(x => x.DocumentType.Equals(
                documentType,
                StringComparison.OrdinalIgnoreCase))
            ?.FileUrl ?? string.Empty;
    }

    private static List<StudentPlanDto> GetPlans(StudentBillingAccount? billing)
   {
        var currentCode = billing == null
            ? string.Empty
            : GetCurrentPlanCode(billing.MonthlyFee);

        var plans = StudentRegistrationPlan.All
            .Select(plan => new StudentPlanDto
           {
                Code = plan.Code,
                Name = plan.Name,
                Description = plan.Description,
                MonthlyFee = plan.MonthlyFee,
                Features = plan.Features.ToList()
            })
            .ToList();

        foreach (var plan in plans)
       {
            plan.IsCurrent = plan.Code == currentCode;
        }

        return plans;
    }

    private static string GetCurrentPlanCode(decimal monthlyFee)
   {
        return StudentRegistrationPlan.All
            .OrderByDescending(x => x.MonthlyFee)
            .FirstOrDefault(x => monthlyFee >= x.MonthlyFee)
            ?.Code ?? "basic";
    }

    private static string GetCurrentPlanName(decimal monthlyFee)
   {
        var code = GetCurrentPlanCode(monthlyFee);
        return StudentRegistrationPlan.Find(code)?.Name ?? "Basic";
    }

    private static string Clean(string? value, string fallback = "") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

}
