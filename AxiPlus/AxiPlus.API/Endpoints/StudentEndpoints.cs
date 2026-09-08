using AxiPlus.Application.DTOs.Students;
using AxiPlus.API.Filters;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using AxiPlus.Infrastructure.Services;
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

namespace AxiPlus.API.Endpoints;

public static class StudentEndpoints
{
    /// <summary>
    /// Maps student endpoints for StudentEndpoints.
    /// </summary>
    public static void MapStudentEndpoints(
        this WebApplication app)
   {
        var group = app.MapGroup("/api/students");
        group.AddEndpointFilter<FunctionTraceEndpointFilter>();

        group.MapPost("/register", async (
    RegisterStudentDto dto,
    AppDbContext context,
    AxiCoreDbContext axiCoreContext,
    BatchAllocationService batchService,
    AxiCoreAccountProvisioningService axiCoreProvisioningService,
    IAxiPassportService passportService,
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

           var passwordValidationMessage = ValidateRegistrationPassword(dto.Password);
           if (!string.IsNullOrWhiteSpace(passwordValidationMessage))
           {
               return Results.BadRequest(passwordValidationMessage);
           }

            if (!dto.TermsAccepted ||
                !dto.PrivacyPolicyAccepted ||
                !dto.DataProcessingConsent)
           {
                return Results.BadRequest(
                    "Terms, privacy policy, and data processing consent are required.");
            }

           var exists = await axiCoreContext.Users
               .AnyAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken) ||
               await context.Students
                .AnyAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken);

            if (exists)
           {
                return Results.BadRequest(
                    "Email already exists");
            }

            var selectedTrack = await ResolveRegistrationTrackAsync(
                context,
                cancellationToken);

            if (selectedTrack == null)
           {
                return Results.BadRequest(
                   "Foundation track not found.");
            }

           var batchAllocation =
               await batchService.AllocateBatchWithDetailsAsync(selectedTrack);
           var allocatedBatch = batchAllocation.Batch;

           var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
           var axiCoreUserId = await axiCoreProvisioningService.ProvisionStudentAsync(
               dto.FullName.Trim(),
               normalizedEmail,
               passwordHash,
               plan.GetProductStatuses(),
               false,
               cancellationToken);

            var student = new Student
           {
                Id = Guid.NewGuid(),

               UserId = axiCoreUserId,

               BatchId = allocatedBatch.Id,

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

            await passportService.SaveAsync(
                axiCoreUserId,
                ToInitialPassportRequest(dto, axiCoreUserId, student),
                cancellationToken);

            return Results.Ok(new
           {
               message = "Student registered successfully. Foundation track modules and lessons are assigned automatically. Please login with the password you created.",
                plan = plan.Name,
                axiPlusStatus = plan.IncludesAxiPlus
                    ? AxiCoreProductAccessStatuses.Active
                    : AxiCoreProductAccessStatuses.Inactive,
                axiForgeStatus = plan.IncludesAxiForge
                    ? AxiCoreProductAccessStatuses.Active
                    : AxiCoreProductAccessStatuses.Inactive,
                track = selectedTrack.Name,
               batch = allocatedBatch.Name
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

        group.MapGet("/me/track-advancement/options",
        [Authorize(Roles = "Student")]
        async (
        ClaimsPrincipal user,
        AppDbContext context,
        CancellationToken cancellationToken) =>
   {
       var student = await GetStudentAsync(user, context);

       if (student == null)
       {
           return Results.NotFound();
       }

       var tracks = await context.Tracks
           .Include(x => x.TrackModules)
               .ThenInclude(x => x.Module)
                   .ThenInclude(x => x.Lessons)
           .Where(x => x.IsActive)
           .OrderBy(x => x.Priority == 0 ? int.MaxValue : x.Priority)
           .ThenBy(x => x.Name)
           .Select(x => new TrackAdvancementOptionDto
           {
               TrackId = x.Id,
               TrackName = x.Name,
               Level = x.Level,
               Priority = x.Priority,
               TargetJobRoles = x.TargetJobRoles,
               CourseDuration = x.CourseDuration,
               IsCurrentTrack = x.Id == student.TrackId,
               ModuleCount = x.TrackModules.Count,
               LessonCount = x.TrackModules.Sum(tm => tm.Module.Lessons.Count)
           })
           .ToListAsync(cancellationToken);

       return Results.Ok(tracks);
   });

        group.MapGet("/me/track-advancement/test/{targetTrackId:int}",
        [Authorize(Roles = "Student")]
        async (
        int targetTrackId,
        ClaimsPrincipal user,
        AppDbContext context,
        CancellationToken cancellationToken) =>
   {
       var student = await GetStudentAsync(user, context);

       if (student == null)
       {
           return Results.NotFound();
       }

       var targetTrack = await context.Tracks
           .FirstOrDefaultAsync(
               x => x.Id == targetTrackId && x.IsActive,
               cancellationToken);

       if (targetTrack == null)
       {
           return Results.NotFound();
       }

       if (targetTrack.Id == student.TrackId)
       {
           return Results.BadRequest("You are already assigned to this track.");
       }

       return Results.Ok(BuildTrackAdvancementTest(targetTrack));
   });

        group.MapPost("/me/track-advancement/submit",
        [Authorize(Roles = "Student")]
        async (
        SubmitTrackAdvancementTestDto dto,
        ClaimsPrincipal user,
        AppDbContext context,
        BatchAllocationService batchService,
        CancellationToken cancellationToken) =>
   {
       var student = await GetStudentAsync(user, context);

       if (student == null)
       {
           return Results.NotFound();
       }

       var targetTrack = await context.Tracks
           .FirstOrDefaultAsync(
               x => x.Id == dto.TargetTrackId && x.IsActive,
               cancellationToken);

       if (targetTrack == null)
       {
           return Results.NotFound();
       }

       if (targetTrack.Id == student.TrackId)
       {
           return Results.BadRequest("You are already assigned to this track.");
       }

       var currentTrackName = student.Track.Name;
       var answers = dto.Answers ?? new List<TrackAdvancementAnswerDto>();
       var questions = GetTrackAdvancementQuestionSeeds(targetTrack);
       var answerMap = answers
           .GroupBy(x => x.QuestionId)
           .ToDictionary(
               x => x.Key,
               x => x.Last().SelectedAnswer?.Trim() ?? string.Empty,
               EqualityComparer<int>.Default);

       var correctCount = questions.Count(question =>
           answerMap.TryGetValue(question.QuestionId, out var selected) &&
           selected.Equals(question.CorrectAnswer, StringComparison.OrdinalIgnoreCase));

       var score = questions.Count == 0
           ? 0
           : (int)Math.Round(correctCount * 100m / questions.Count);
       const int requiredScore = 80;

       if (score < requiredScore)
       {
           return Results.Ok(new TrackAdvancementResultDto
           {
               Passed = false,
               Score = score,
               RequiredScore = requiredScore,
               CurrentTrackName = currentTrackName,
               TargetTrackName = targetTrack.Name,
               Message = "The test score is below the required threshold. Continue the assigned lessons and try again when ready."
           });
       }

       var previousBatchId = student.BatchId;
       var previousBatch = previousBatchId.HasValue
           ? await context.Batches.FirstOrDefaultAsync(
               x => x.Id == previousBatchId.Value,
               cancellationToken)
           : null;

       var allocatedBatch = await batchService.AllocateBatchAsync(targetTrack);

       if (previousBatch != null &&
           previousBatch.Id != allocatedBatch.Id &&
           previousBatch.CurrentStrength > 0)
       {
           previousBatch.CurrentStrength--;
       }

       student.TrackId = targetTrack.Id;
       student.BatchId = allocatedBatch.Id;
       student.UpdatedAt = DateTime.UtcNow;

       await MoveStudentToTrackModulesAsync(
           context,
           student,
           targetTrack.Id,
           cancellationToken);

       await context.SaveChangesAsync(cancellationToken);

       return Results.Ok(new TrackAdvancementResultDto
       {
           Passed = true,
           Score = score,
           RequiredScore = requiredScore,
           CurrentTrackName = currentTrackName,
           TargetTrackName = targetTrack.Name,
           Message = $"You passed with {score}% and moved to {targetTrack.Name}."
       });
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

    /// <summary>
    /// Resolves registration track for StudentEndpoints.
    /// </summary>
    private static async Task<Track?> ResolveRegistrationTrackAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        // New students always begin in Foundation; paid product access controls
        // whether those Foundation modules are unlocked immediately.
        return await context.Tracks
            .FirstOrDefaultAsync(
                x => x.Name == "Foundation" && x.IsActive,
                cancellationToken);
    }


    /// <summary>
    /// Assigns track modules for StudentEndpoints.
    /// </summary>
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

            await StudentCurriculumSynchronizer.SynchronizeModuleLessonsAsync(
                context,
                student.Id,
                moduleIds[index],
                cancellationToken);
        }
    }

    /// <summary>
    /// Validates registration password for StudentEndpoints.
    /// </summary>
    private static string? ValidateRegistrationPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
    {
            return "Password is required.";
        }

        if (password.Length < 8)
        {
            return "Password must be at least 8 characters.";
        }

        if (!password.Any(char.IsUpper))
        {
            return "Password must include at least one uppercase letter.";
        }

        if (!password.Any(char.IsLower))
        {
            return "Password must include at least one lowercase letter.";
    }

        if (!password.Any(char.IsDigit))
        {
            return "Password must include at least one number.";
        }

        if (!password.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            return "Password must include at least one special character.";
        }

        return null;
    }

    /// <summary>
    /// Retrieves student for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Creates billing account for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Ensures billing account for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Normalizes billing status for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Maps billing for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Maps payment for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Performs the to onboarding dto operation for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Performs the to initial passport request operation for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Performs the to passport request operation for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Applies product access for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Performs the activate axi plus training operation for StudentEndpoints.
    /// </summary>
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

        await StudentCurriculumSynchronizer.SynchronizeStudentAsync(
            context,
            student,
            true,
            cancellationToken);
    }

    /// <summary>
    /// Performs the move student to track modules operation for StudentEndpoints.
    /// </summary>
    private static async Task MoveStudentToTrackModulesAsync(
        AppDbContext context,
        Student student,
        int targetTrackId,
        CancellationToken cancellationToken)
    {
        var targetModuleIds = await context.TrackModules
            .Where(x => x.TrackId == targetTrackId)
            .OrderBy(x => x.Order)
            .Select(x => x.ModuleId)
            .ToListAsync(cancellationToken);

        var existingModules = await context.StudentModules
            .Where(x => x.StudentId == student.Id)
            .ToListAsync(cancellationToken);

        foreach (var module in existingModules
            .Where(x => !targetModuleIds.Contains(x.ModuleId) && !x.IsCompleted))
        {
            module.IsUnlocked = false;
            module.Status = ModuleStatus.Locked;
        }

        for (var index = 0; index < targetModuleIds.Count; index++)
       {
            var moduleId = targetModuleIds[index];
            var existing = existingModules.FirstOrDefault(x => x.ModuleId == moduleId);
            var shouldUnlock = index == 0;

            if (existing == null)
           {
                context.StudentModules.Add(new StudentModule
               {
                    Id = Guid.NewGuid(),
                    StudentId = student.Id,
                    ModuleId = moduleId,
                    IsUnlocked = shouldUnlock,
                    IsCompleted = false,
                    ExamPassed = false,
                    ExamAttempts = 0,
                    ProgressPercentage = 0,
                    Status = shouldUnlock
                        ? ModuleStatus.Active
                        : ModuleStatus.Locked,
                    AssignedAt = DateTime.UtcNow
                });
            }
            else if (!existing.IsCompleted)
            {
                existing.IsUnlocked = shouldUnlock;
                existing.Status = shouldUnlock
                    ? ModuleStatus.Active
                    : ModuleStatus.Locked;
                existing.AssignedAt = DateTime.UtcNow;
            }

            await StudentCurriculumSynchronizer.SynchronizeModuleLessonsAsync(
                context,
                student.Id,
                moduleId,
                cancellationToken);
        }
    }

    /// <summary>
    /// Builds track advancement test for StudentEndpoints.
    /// </summary>
    private static TrackAdvancementTestDto BuildTrackAdvancementTest(Track targetTrack)
    {
        return new TrackAdvancementTestDto
        {
            TargetTrackId = targetTrack.Id,
            TargetTrackName = targetTrack.Name,
            RequiredScore = 80,
            Questions = GetTrackAdvancementQuestionSeeds(targetTrack)
                .Select(x => new TrackAdvancementQuestionDto
                {
                    QuestionId = x.QuestionId,
                    QuestionText = x.QuestionText,
                    Options = x.Options
                })
                .ToList()
        };
            }

    /// <summary>
    /// Retrieves track advancement question seeds for StudentEndpoints.
    /// </summary>
    private static List<TrackAdvancementQuestionSeed> GetTrackAdvancementQuestionSeeds(
        Track targetTrack)
           {
        var name = targetTrack.Name.ToLowerInvariant();

        if (name.Contains("full stack"))
        {
            return
            [
                new(1, "Which HTTP method is normally used to create a new resource?", "POST", ["GET", "POST", "TRACE", "HEAD"]),
                new(2, "Which JavaScript concept allows a function to wait for an asynchronous operation?", "async/await", ["boxing", "async/await", "inheritance only", "static binding"]),
                new(3, "Which database feature helps connect records across two tables?", "Foreign key", ["Foreign key", "CSS selector", "Route parameter", "Package lock"]),
                new(4, "What is the main purpose of Git branching?", "Work on changes independently", ["Compress files", "Work on changes independently", "Encrypt passwords", "Host a database"]),
                new(5, "In a web API, what should validation protect first?", "Incoming request data", ["Only CSS files", "Incoming request data", "Browser bookmarks", "Image alt text"])
            ];
            }

        if (name.Contains("data science"))
        {
            return
            [
                new(1, "What is the usual first step before training a model?", "Clean and understand the data", ["Deploy to production", "Clean and understand the data", "Delete all outliers", "Skip validation"]),
                new(2, "Which metric is commonly used for classification quality?", "Accuracy", ["Latency only", "Accuracy", "File size", "Pixel width"]),
                new(3, "What does overfitting mean?", "The model performs well on training data but poorly on new data", ["The app has too many pages", "The model performs well on training data but poorly on new data", "The database is offline", "The chart has no legend"]),
                new(4, "Which Python library is commonly used for tabular data analysis?", "pandas", ["pandas", "MudBlazor", "SignalR", "Swagger"]),
                new(5, "Why do we split data into train and test sets?", "To evaluate generalization", ["To reduce monitor brightness", "To evaluate generalization", "To rename columns", "To create passwords"])
            ];
        }

        if (name.Contains("ai") || name.Contains("ml"))
        {
            return
            [
                new(1, "What is a feature in machine learning?", "An input variable used by a model", ["A button color", "An input variable used by a model", "A database backup", "A browser tab"]),
                new(2, "Why is validation data used?", "To check model performance during development", ["To check model performance during development", "To hide errors", "To store invoices", "To replace source control"]),
                new(3, "What does model inference mean?", "Using a trained model to make predictions", ["Deleting a model", "Using a trained model to make predictions", "Writing CSS", "Creating a batch"]),
                new(4, "Which issue happens when training data is not representative?", "Biased or unreliable results", ["Biased or unreliable results", "Faster CSS loading", "More database tables", "Automatic deployment"]),
                new(5, "What should AI-generated scores include for trust?", "Clear explanation", ["Clear explanation", "Only a random number", "No audit trail", "Hidden prompts only"])
            ];
        }

        if (name.Contains("placement") || name.Contains("interview"))
        {
            return
            [
                new(1, "What should a project explanation include in an interview?", "Problem, approach, contribution, and result", ["Only the title", "Problem, approach, contribution, and result", "Salary expectation only", "Random code snippets"]),
                new(2, "What does the STAR method help structure?", "Behavioral interview answers", ["Database indexes", "Behavioral interview answers", "CSS layouts", "Git commits"]),
                new(3, "What is the purpose of a resume summary?", "Show relevant strengths quickly", ["Hide work history", "Show relevant strengths quickly", "Replace interviews", "List passwords"]),
                new(4, "What is best when you do not know an interview answer?", "Explain your thought process honestly", ["Stay silent", "Explain your thought process honestly", "Invent experience", "Blame the question"]),
                new(5, "What should coding interview practice improve?", "Problem solving and communication", ["Only typing speed", "Problem solving and communication", "Logo design", "Payment setup"])
            ];
    }

        return
        [
            new(1, "What is the safest way to move to a harder track?", "Pass a readiness test and start the new track modules", ["Skip all checks", "Pass a readiness test and start the new track modules", "Delete previous progress", "Use another account"]),
            new(2, "What should a student understand before moving beyond Foundation?", "Core concepts and practice basics", ["Only the login page", "Core concepts and practice basics", "Payment screens", "Profile photo upload"]),
            new(3, "Why are modules linked to tracks?", "So the correct curriculum is assigned to students", ["To hide lessons", "So the correct curriculum is assigned to students", "To remove mentors", "To block registrations"]),
            new(4, "What happens after passing a track movement test?", "The student is moved to the selected track", ["The student is moved to the selected track", "The account is deleted", "The mentor role changes", "The database is reset"]),
            new(5, "What should students do if they do not pass?", "Continue current lessons and retry later", ["Continue current lessons and retry later", "Stop learning", "Create duplicate emails", "Remove the batch"])
        ];
    }

    private sealed record TrackAdvancementQuestionSeed(
        int QuestionId,
        string QuestionText,
        string CorrectAnswer,
        List<string> Options);

    /// <summary>
    /// Performs the lock axi plus modules operation for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Builds document dtos for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Builds verification items for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Builds skill summary for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Adds document for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Finds document url for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Retrieves plans for StudentEndpoints.
    /// </summary>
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

    /// <summary>
    /// Retrieves current plan code for StudentEndpoints.
    /// </summary>
    private static string GetCurrentPlanCode(decimal monthlyFee)
   {
        return StudentRegistrationPlan.All
            .OrderByDescending(x => x.MonthlyFee)
            .FirstOrDefault(x => monthlyFee >= x.MonthlyFee)
            ?.Code ?? "basic";
    }

    /// <summary>
    /// Retrieves current plan name for StudentEndpoints.
    /// </summary>
    private static string GetCurrentPlanName(decimal monthlyFee)
   {
        var code = GetCurrentPlanCode(monthlyFee);
        return StudentRegistrationPlan.Find(code)?.Name ?? "Basic";
    }

    /// <summary>
    /// Performs the clean operation for StudentEndpoints.
    /// </summary>
    private static string Clean(string? value, string fallback = "") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

}
