using System.Text.Json;
using AxiCore.Diagnostics;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiForge.Infrastructure.Data;
using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AxiHire.Infrastructure.Services;

public sealed class AxiPassportAnalyticsService : IAxiPassportAnalyticsService
{
    private const string CalculationVersion = "2026.08.19.1";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly AxiHireDbContext _hireContext;
    private readonly AxiCoreDbContext _coreContext;
    private readonly AppDbContext _axiPlusContext;
    private readonly AxiForgeDbContext _axiForgeContext;
    private readonly ILogger<AxiPassportAnalyticsService> _logger;

    /// <summary>
    /// Initializes a new instance of AxiPassportAnalyticsService.
    /// </summary>
    public AxiPassportAnalyticsService(
        AxiHireDbContext hireContext,
        AxiCoreDbContext coreContext,
        AppDbContext axiPlusContext,
        AxiForgeDbContext axiForgeContext,
        ILogger<AxiPassportAnalyticsService> logger)
    {
        _hireContext = hireContext;
        _coreContext = coreContext;
        _axiPlusContext = axiPlusContext;
        _axiForgeContext = axiForgeContext;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves by candidate id for AxiPassportAnalyticsService.
    /// </summary>
    public async Task<AxiPassportAnalyticsDto?> GetByCandidateIdAsync(
        Guid candidateId,
        bool refresh,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(
            _logger,
            nameof(AxiPassportAnalyticsService),
            nameof(GetByCandidateIdAsync));

        try
        {
            var passport = await _hireContext.CandidatePassportSnapshots
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == candidateId, cancellationToken);

            return passport == null
                ? null
                : await GetOrCalculateAsync(passport, refresh, cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Retrieves by axi core user id for AxiPassportAnalyticsService.
    /// </summary>
    public async Task<AxiPassportAnalyticsDto?> GetByAxiCoreUserIdAsync(
        Guid axiCoreUserId,
        bool refresh,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(
            _logger,
            nameof(AxiPassportAnalyticsService),
            nameof(GetByAxiCoreUserIdAsync));

        try
        {
            var passport = await _hireContext.CandidatePassportSnapshots
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.AxiCoreUserId == axiCoreUserId, cancellationToken);

            return passport == null
                ? null
                : await GetOrCalculateAsync(passport, refresh, cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Retrieves or calculate for AxiPassportAnalyticsService.
    /// </summary>
    private async Task<AxiPassportAnalyticsDto> GetOrCalculateAsync(
        CandidatePassportSnapshot passport,
        bool refresh,
        CancellationToken cancellationToken)
    {
        if (!refresh)
        {
            var cached = await _hireContext.AxiPassportAnalyticsSnapshots
                .AsNoTracking()
                .Where(x => x.CandidatePassportSnapshotId == passport.Id)
                .OrderByDescending(x => x.CalculatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (cached != null &&
                cached.CalculationVersion == CalculationVersion &&
                cached.CalculatedAt >= DateTime.UtcNow.AddHours(-6))
            {
                var cachedDto = JsonSerializer.Deserialize<AxiPassportAnalyticsDto>(
                    cached.SnapshotJson,
                    JsonOptions);

                if (cachedDto != null)
                {
                    return cachedDto;
                }
            }
        }

        var analytics = await CalculateAsync(passport, cancellationToken);
        try
        {
            await SaveSnapshotAsync(analytics, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "AxiPassport analytics snapshot could not be cached for candidate {CandidateId}.",
                passport.Id);
        }

        return analytics;
    }

    /// <summary>
    /// Calculates data for AxiPassportAnalyticsService.
    /// </summary>
    private async Task<AxiPassportAnalyticsDto> CalculateAsync(
        CandidatePassportSnapshot passport,
        CancellationToken cancellationToken)
    {
        var profile = await MapProfileAsync(passport, cancellationToken);
        var sourceWarnings = new List<string>();

        AxiCoreUser? coreUser = null;
        var productAccess = new List<AxiCoreProductAccess>();

        try
        {
            coreUser = await _coreContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == passport.AxiCoreUserId, cancellationToken);

            productAccess = await _coreContext.UserProductAccess
                .AsNoTracking()
                .Where(x => x.UserId == passport.AxiCoreUserId)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AxiPassport analytics could not read AxiCore signals for {AxiCoreUserId}.", passport.AxiCoreUserId);
            sourceWarnings.Add("AxiCore identity signals could not be read during this calculation.");
        }

        var email = Clean(profile.EmailAddress, coreUser?.Email ?? string.Empty).ToLowerInvariant();
        AxiPlus.Domain.Entities.Student? student = null;
        var modules = new List<AxiPlus.Domain.Entities.StudentModule>();
        var lessonProgresses = new List<AxiPlus.Domain.Entities.StudentLessonProgress>();
        var attendanceRows = new List<AxiPlus.Domain.Entities.Attendance>();
        var assignedAssignments = new List<AxiPlus.Domain.Entities.Assignment>();
        var assignmentSubmissions = new List<AxiPlus.Domain.Entities.AssignmentSubmission>();
        var attendedSessions = new List<AxiPlus.Domain.Entities.Session>();

        try
        {
            student = string.IsNullOrWhiteSpace(email)
                ? null
                : await _axiPlusContext.Students
                    .AsNoTracking()
                    .Include(x => x.Track)
                    .Include(x => x.Batch)
                    .FirstOrDefaultAsync(x => x.Email.ToLower() == email, cancellationToken);

            if (student != null)
            {
                modules = await _axiPlusContext.StudentModules
                    .AsNoTracking()
                    .Include(x => x.Module)
                    .Where(x => x.StudentId == student.Id)
                    .OrderBy(x => x.Module.Order)
                    .ToListAsync(cancellationToken);

                lessonProgresses = await _axiPlusContext.StudentLessonProgresses
                    .AsNoTracking()
                    .Where(x => x.StudentId == student.Id)
                    .ToListAsync(cancellationToken);

                attendanceRows = await _axiPlusContext.Attendances
                    .AsNoTracking()
                    .Where(x => x.StudentId == student.Id)
                    .ToListAsync(cancellationToken);

                assignedAssignments = student.BatchId.HasValue
                    ? await _axiPlusContext.Assignments
                        .AsNoTracking()
                        .Where(x => x.BatchId == student.BatchId.Value && x.IsPublished)
                        .OrderBy(x => x.DueAt)
                        .ToListAsync(cancellationToken)
                    : new List<AxiPlus.Domain.Entities.Assignment>();

                assignmentSubmissions = await _axiPlusContext.AssignmentSubmissions
                    .AsNoTracking()
                    .Include(x => x.Assignment)
                    .Where(x => x.StudentId == student.Id)
                    .ToListAsync(cancellationToken);

                var attendedSessionIds = attendanceRows
                    .Where(x => x.Status is AttendanceStatus.Present or AttendanceStatus.Late)
                    .Select(x => x.SessionId)
                    .Distinct()
                    .ToArray();

                attendedSessions = attendedSessionIds.Length == 0
                    ? new List<AxiPlus.Domain.Entities.Session>()
                    : await _axiPlusContext.Sessions
                        .AsNoTracking()
                        .Where(x => attendedSessionIds.Contains(x.Id))
                        .ToListAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AxiPassport analytics could not read AxiPlus signals for {Email}.", email);
            sourceWarnings.Add("AxiPlus learning signals could not be read during this calculation.");
        }

        var codingSubmissions = new List<AxiForge.Domain.Entities.CodingSubmission>();
        var assessmentAttempts = new List<AxiForge.Domain.Entities.AssessmentAttempt>();
        var roadmaps = new List<AxiForge.Domain.Entities.StudentRoadmap>();

        try
        {
            codingSubmissions = await _axiForgeContext.CodingSubmissions
                .AsNoTracking()
                .Include(x => x.Problem)
                .Where(x => x.AccountId == passport.AxiCoreUserId && !x.UseSampleOnly &&
                    (x.Status == "Accepted" || x.Status == "Wrong Answer" || x.Status == "Time Limit Exceeded" ||
                     x.Status == "Compilation Error" || x.Status == "Runtime Error" || x.Status == "Execution Format Error"))
                .OrderByDescending(x => x.SubmittedAt)
                .ToListAsync(cancellationToken);

            assessmentAttempts = await _axiForgeContext.AssessmentAttempts
                .AsNoTracking()
                .Include(x => x.AssessmentTemplate)
                .Where(x => x.AccountId == passport.AxiCoreUserId)
                .OrderByDescending(x => x.SubmittedAt ?? x.StartedAt)
                .ToListAsync(cancellationToken);

            roadmaps = await _axiForgeContext.StudentRoadmaps
                .AsNoTracking()
                .Include(x => x.RoadmapTemplate)
                .Where(x => x.AccountId == passport.AxiCoreUserId)
                .OrderByDescending(x => x.EnrolledAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AxiPassport analytics could not read AxiForge signals for {AxiCoreUserId}.", passport.AxiCoreUserId);
            sourceWarnings.Add("AxiForge coding and assessment signals could not be read during this calculation.");
        }

        var academic = BuildAcademicAnalytics(
            profile,
            modules,
            lessonProgresses,
            attendanceRows,
            attendedSessions,
            assignmentSubmissions,
            assessmentAttempts);

        var coding = BuildCodingAnalytics(codingSubmissions);
        var trust = BuildTrustAnalytics(profile);
        var career = BuildCareerAnalytics(profile, coding, academic, assessmentAttempts);
        var behaviour = BuildBehaviourAnalytics(
            academic,
            coding,
            attendanceRows,
            assignedAssignments,
            assignmentSubmissions,
            lessonProgresses,
            codingSubmissions,
            assessmentAttempts,
            roadmaps);
        var skills = BuildSkillSignals(profile, codingSubmissions, assessmentAttempts);
        var talentEvidence = await _hireContext.TalentEvidenceRecords
            .AsNoTracking()
            .Where(x => x.CandidatePassportSnapshotId == passport.Id && x.CandidateConsent)
            .OrderByDescending(x => x.ObservedAt)
            .ToListAsync(cancellationToken);
        var talentPassport = TalentPassportBuilder.Build(
            profile, academic, coding, behaviour, career, trust, talentEvidence);

        var executive = BuildExecutiveMetrics(
            profile,
            academic,
            coding,
            behaviour,
            career,
            trust,
            skills);

        var recruiter = BuildRecruiterAnalytics(executive, behaviour, career);
        var scoreBreakdown = BuildScoreBreakdown(
            executive,
            academic,
            coding,
            behaviour,
            career,
            trust);

        var sourceCoverage = BuildSourceCoverage(
            coreUser,
            productAccess,
            student,
            modules.Count,
            codingSubmissions.Count,
            assessmentAttempts.Count,
            roadmaps.Count,
            profile);

        sourceCoverage.AddRange(sourceWarnings.Select(x => new AxiPassportSourceSignalDto
        {
            Source = "Calculation Warning",
            Detail = x,
            Available = false,
            StoredIn = "AxiHireDb calculated snapshot"
        }));

        return new AxiPassportAnalyticsDto
        {
            CandidateId = passport.Id,
            AxiCoreUserId = passport.AxiCoreUserId,
            CalculatedAt = DateTime.UtcNow,
            CalculationVersion = CalculationVersion,
            TalentPassport = talentPassport,
            Profile = profile,
            Executive = executive,
            Academic = academic,
            Coding = coding,
            Behaviour = behaviour,
            Career = career,
            Trust = trust,
            Recruiter = recruiter,
            Skills = skills,
            SourceCoverage = sourceCoverage,
            ScoreBreakdown = scoreBreakdown,
            Charts = BuildCharts(executive, academic, coding, behaviour, career, trust, codingSubmissions),
            Timeline = BuildTimeline(profile, modules, codingSubmissions, assessmentAttempts, roadmaps)
        };
    }

    /// <summary>
    /// Saves snapshot for AxiPassportAnalyticsService.
    /// </summary>
    private async Task SaveSnapshotAsync(
        AxiPassportAnalyticsDto analytics,
        CancellationToken cancellationToken)
    {
        var snapshot = new AxiPassportAnalyticsSnapshot
        {
            CandidatePassportSnapshotId = analytics.CandidateId,
            AxiCoreUserId = analytics.AxiCoreUserId,
            CalculationVersion = analytics.CalculationVersion,
            EmployabilityScore = analytics.Executive.EmployabilityScore,
            PlacementReadinessPercent = analytics.Executive.PlacementReadinessPercent,
            ProfileCompletionPercent = analytics.Executive.ProfileCompletionPercent,
            TrustScore = analytics.Executive.TrustScore,
            SnapshotJson = JsonSerializer.Serialize(analytics, JsonOptions),
            CalculatedAt = analytics.CalculatedAt
        };

        _hireContext.AxiPassportAnalyticsSnapshots.Add(snapshot);
        await _hireContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Maps profile for AxiPassportAnalyticsService.
    /// </summary>
    private async Task<AxiPassportProfileDto> MapProfileAsync(
        CandidatePassportSnapshot passport,
        CancellationToken cancellationToken)
    {
        var dto = new AxiPassportProfileDto();
        AxiPassportService.Copy(passport, dto);

        dto.Documents = await _hireContext.AxiPassportDocuments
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

        dto.VerificationItems = await _hireContext.AxiPassportVerificationItems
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

        return dto;
    }

    /// <summary>
    /// Builds academic analytics for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportAcademicAnalyticsDto BuildAcademicAnalytics(
        AxiPassportProfileDto profile,
        IReadOnlyList<AxiPlus.Domain.Entities.StudentModule> modules,
        IReadOnlyList<AxiPlus.Domain.Entities.StudentLessonProgress> lessonProgresses,
        IReadOnlyList<AxiPlus.Domain.Entities.Attendance> attendanceRows,
        IReadOnlyList<AxiPlus.Domain.Entities.Session> attendedSessions,
        IReadOnlyList<AxiPlus.Domain.Entities.AssignmentSubmission> assignmentSubmissions,
        IReadOnlyList<AxiForge.Domain.Entities.AssessmentAttempt> assessmentAttempts)
    {
        var completedModules = modules.Count(x => x.IsCompleted || x.Status == ModuleStatus.Completed);
        var presentUnits = attendanceRows.Sum(x => x.Status switch
        {
            AttendanceStatus.Present => 1m,
            AttendanceStatus.Late => 0.5m,
            _ => 0m
        });

        var sessionHours = attendedSessions.Sum(x =>
        {
            var minutes = Math.Max(0, (x.EndTime - x.StartTime).TotalMinutes);
            return (decimal)minutes / 60m;
        });

        var completedLessons = lessonProgresses.Count(x =>
            x.IsCompleted || x.Status == LessonStatus.Completed);

        var averageAssessment = assessmentAttempts.Count == 0
            ? 0
            : ClampPercent((int)Math.Round(assessmentAttempts.Average(x => x.Score)));

        return new AxiPassportAcademicAnalyticsDto
        {
            CoursesEnrolled = modules.Count,
            CoursesCompleted = completedModules,
            CompletionRatePercent = RatioPercent(completedModules, modules.Count),
            AttendancePercent = attendanceRows.Count == 0
                ? 0
                : ClampPercent((int)Math.Round((presentUnits / attendanceRows.Count) * 100m)),
            TotalLearningHours = Math.Round(sessionHours + completedLessons, 1),
            AverageAssessmentScore = averageAssessment,
            GpaOrPercentage = Clean(profile.CgpaOrPercentage),
            ModulePerformance = modules.Select(x => new AxiPassportTableRowDto
            {
                Label = x.Module.Title,
                Value = $"{ClampPercent((int)Math.Round(x.ProgressPercentage))}%",
                Status = x.Status.ToString(),
                Score = ClampPercent((int)Math.Round(x.ProgressPercentage))
            }).ToList()
        };
    }

    /// <summary>
    /// Builds coding analytics for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportCodingAnalyticsDto BuildCodingAnalytics(
        IReadOnlyList<AxiForge.Domain.Entities.CodingSubmission> submissions)
    {
        var accepted = submissions
            .Where(x => IsAccepted(x.Status))
            .ToList();

        var solvedProblemIds = accepted
            .Select(x => x.ProblemId)
            .Distinct()
            .ToList();

        var passedTests = submissions.Sum(x => x.PassedTests);
        var totalTests = submissions.Sum(x => x.TotalTests);
        var acceptedWithRuntime = accepted
            .Where(x => x.RuntimeMilliseconds > 0 && x.Problem.TimeLimitMilliseconds > 0)
            .ToList();

        var runtimeEfficiency = acceptedWithRuntime.Count == 0
            ? 0
            : ClampPercent((int)Math.Round(acceptedWithRuntime.Average(x =>
                Math.Min(100d, (x.Problem.TimeLimitMilliseconds / x.RuntimeMilliseconds) * 100d))));

        var accuracy = RatioPercent(accepted.Count, submissions.Count);
        var testPassRate = RatioPercent(passedTests, totalTests);
        var quality = ClampPercent((accuracy * 35 + testPassRate * 45 + runtimeEfficiency * 20) / 100);
        var problemVariety = submissions
            .Select(x => x.Problem.Topic)
            .Where(Has)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        return new AxiPassportCodingAnalyticsDto
        {
            ProblemsSolved = solvedProblemIds.Count,
            TotalSubmissions = submissions.Count,
            AccuracyPercent = accuracy,
            TestCasePassRatePercent = testPassRate,
            RuntimeEfficiencyPercent = runtimeEfficiency,
            CodeQualityScore = quality,
            RefactoringScore = ClampPercent((accuracy + Math.Min(100, submissions.Count * 4)) / 2),
            ArchitectureScore = ClampPercent((quality + Math.Min(100, problemVariety * 15)) / 2),
            DocumentationScore = ClampPercent(HasAnySourceCodeComment(submissions) ? quality : quality / 2),
            DifficultyDistribution = solvedProblemIds.Count == 0
                ? new List<AxiPassportTableRowDto>()
                : accepted
                    .GroupBy(x => Clean(x.Problem.Difficulty, "Unknown"))
                    .Select(x => new AxiPassportTableRowDto
                    {
                        Label = x.Key,
                        Value = x.Select(s => s.ProblemId).Distinct().Count().ToString(),
                        Status = "Solved",
                        Score = x.Select(s => s.ProblemId).Distinct().Count()
                    })
                    .OrderByDescending(x => x.Score)
                    .ToList(),
            LanguageDistribution = submissions.Count == 0
                ? new List<AxiPassportTableRowDto>()
                : submissions
                    .GroupBy(x => Clean(x.Language, "Unknown"))
                    .Select(x => new AxiPassportTableRowDto
                    {
                        Label = x.Key,
                        Value = x.Count().ToString(),
                        Status = "Submissions",
                        Score = x.Count()
                    })
                    .OrderByDescending(x => x.Score)
                    .ToList()
        };
    }

    /// <summary>
    /// Builds behaviour analytics for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportBehaviourAnalyticsDto BuildBehaviourAnalytics(
        AxiPassportAcademicAnalyticsDto academic,
        AxiPassportCodingAnalyticsDto coding,
        IReadOnlyList<AxiPlus.Domain.Entities.Attendance> attendanceRows,
        IReadOnlyList<AxiPlus.Domain.Entities.Assignment> assignedAssignments,
        IReadOnlyList<AxiPlus.Domain.Entities.AssignmentSubmission> assignmentSubmissions,
        IReadOnlyList<AxiPlus.Domain.Entities.StudentLessonProgress> lessonProgresses,
        IReadOnlyList<AxiForge.Domain.Entities.CodingSubmission> codingSubmissions,
        IReadOnlyList<AxiForge.Domain.Entities.AssessmentAttempt> assessmentAttempts,
        IReadOnlyList<AxiForge.Domain.Entities.StudentRoadmap> roadmaps)
    {
        var now = DateTime.UtcNow;
        var hasBehaviourEvidence =
            attendanceRows.Count > 0 ||
            assignedAssignments.Count > 0 ||
            assignmentSubmissions.Count > 0 ||
            lessonProgresses.Count > 0 ||
            codingSubmissions.Count > 0 ||
            assessmentAttempts.Count > 0 ||
            roadmaps.Count > 0 ||
            coding.TotalSubmissions > 0;

        if (!hasBehaviourEvidence)
        {
            return new AxiPassportBehaviourAnalyticsDto
            {
                BehaviourSummary = "No behavioral evidence is available yet.",
                NextBestAction = "Start capturing attendance, assignments, coding practice, assessments, or roadmap activity.",
                CommitmentSignals = new List<AxiPassportTableRowDto>
                {
                    Signal("Evidence", "No connected activity", "Missing source", 0)
                },
                BehaviourSignals = new List<AxiPassportTableRowDto>
                {
                    Signal("Behaviour analysis", "Waiting for AxiPlus or AxiForge signals", "No evidence", 0)
                }
            };
        }

        var latestSubmissions = assignmentSubmissions
            .GroupBy(x => x.AssignmentId)
            .ToDictionary(
                x => x.Key,
                x => x.OrderByDescending(s => s.SubmittedAt).First());

        var submittedAssignmentCount = assignedAssignments.Count == 0
            ? assignmentSubmissions.Count(x => IsSubmittedAssignmentStatus(x.Status))
            : assignedAssignments.Count(x =>
                latestSubmissions.TryGetValue(x.Id, out var submission) &&
                IsSubmittedAssignmentStatus(submission.Status));
        var reviewedAssignments = latestSubmissions.Values.Count(x =>
            x.Status == AssignmentSubmissionStatus.Reviewed);
        var onTimeAssignments = assignedAssignments.Count == 0
            ? assignmentSubmissions.Count(x =>
                x.Assignment != null &&
                x.SubmittedAt <= x.Assignment.DueAt)
            : assignedAssignments.Count(x =>
                latestSubmissions.TryGetValue(x.Id, out var submission) &&
                submission.SubmittedAt <= x.DueAt);
        var overdueAssignments = assignedAssignments.Count(x => x.DueAt <= now);
        var missedAssignments = assignedAssignments.Count(x =>
            x.DueAt <= now &&
            !latestSubmissions.ContainsKey(x.Id));

        var assignmentAvailable = assignedAssignments.Count > 0 || assignmentSubmissions.Count > 0;
        var assignmentCompletionScore = assignedAssignments.Count == 0
            ? (assignmentSubmissions.Count == 0 ? 0 : 100)
            : RatioPercent(submittedAssignmentCount, assignedAssignments.Count);
        var reviewScore = submittedAssignmentCount == 0
            ? 0
            : RatioPercent(reviewedAssignments, submittedAssignmentCount);
        var timelinessScore = submittedAssignmentCount == 0
            ? 0
            : RatioPercent(onTimeAssignments, submittedAssignmentCount);
        var missedAssignmentAvoidance = overdueAssignments == 0
            ? (assignedAssignments.Count == 0 ? 0 : 100)
            : ClampPercent(100 - RatioPercent(missedAssignments, overdueAssignments));

        var absentCount = attendanceRows.Count(x => x.Status == AttendanceStatus.Absent);
        var lateCount = attendanceRows.Count(x => x.Status == AttendanceStatus.Late);
        var absenceRate = RatioPercent(absentCount, attendanceRows.Count);
        var punctualityScore = attendanceRows.Count == 0
            ? 0
            : ClampPercent(100 - RatioPercent(lateCount, attendanceRows.Count));
        var roadmapScore = roadmaps.Count == 0
            ? 0
            : ClampPercent((int)Math.Round(roadmaps.Average(x => x.ProgressPercentage)));
        var completedLessons = lessonProgresses.Count(x =>
            x.IsCompleted || x.Status == LessonStatus.Completed);
        var lessonCompletionScore = RatioPercent(completedLessons, lessonProgresses.Count);
        var assessmentScore = assessmentAttempts.Count == 0
            ? 0
            : ClampPercent((int)Math.Round(assessmentAttempts.Average(x => x.Score)));
        var languageVarietyScore = ClampPercent(coding.LanguageDistribution.Count * 25);
        var codingActiveDays = codingSubmissions
            .Where(x => x.SubmittedAt >= now.AddDays(-30))
            .Select(x => x.SubmittedAt.Date)
            .Distinct()
            .Count();
        var codingEffortScore = codingSubmissions.Count == 0
            ? 0
            : WeightedAverage(
                (Math.Min(100, coding.TotalSubmissions * 6), 30, true),
                (Math.Min(100, coding.ProblemsSolved * 12), 30, true),
                (coding.TestCasePassRatePercent, 20, coding.TotalSubmissions > 0),
                (RatioPercent(codingActiveDays, 10), 20, true));

        var activeDates = new List<DateTime>();
        activeDates.AddRange(attendanceRows.Select(x => x.CreatedAt));
        activeDates.AddRange(assignmentSubmissions.Select(x => x.SubmittedAt));
        activeDates.AddRange(lessonProgresses.Select(x => x.CreatedAt));
        activeDates.AddRange(lessonProgresses.Where(x => x.ReviewedAt.HasValue).Select(x => x.ReviewedAt!.Value));
        activeDates.AddRange(codingSubmissions.Select(x => x.SubmittedAt));
        activeDates.AddRange(assessmentAttempts.Select(x => x.StartedAt));
        activeDates.AddRange(assessmentAttempts.Where(x => x.SubmittedAt.HasValue).Select(x => x.SubmittedAt!.Value));
        activeDates.AddRange(roadmaps.Select(x => x.EnrolledAt));

        var recentActivityScore = CalculateRecentActivityScore(activeDates, now);
        var activeDaysLast30 = activeDates
            .Where(x => x >= now.AddDays(-30))
            .Select(x => x.Date)
            .Distinct()
            .Count();
        var streakDays = CalculateRecentStreakDays(activeDates, now);
        var streakScore = ClampPercent(streakDays * 18);

        var disciplineScore = WeightedAverage(
            (academic.AttendancePercent, 45, attendanceRows.Count > 0),
            (punctualityScore, 20, attendanceRows.Count > 0),
            (timelinessScore, 25, submittedAssignmentCount > 0),
            (missedAssignmentAvoidance, 10, assignedAssignments.Count > 0));
        var consistencyScore = WeightedAverage(
            (academic.CompletionRatePercent, 25, academic.CoursesEnrolled > 0),
            (lessonCompletionScore, 20, lessonProgresses.Count > 0),
            (roadmapScore, 20, roadmaps.Count > 0),
            (recentActivityScore, 25, activeDates.Count > 0),
            (streakScore, 10, activeDates.Count > 0));
        var professionalBehaviourScore = WeightedAverage(
            (disciplineScore, 35, disciplineScore > 0),
            (assignmentCompletionScore, 25, assignmentAvailable),
            (reviewScore, 15, submittedAssignmentCount > 0),
            (assessmentScore, 15, assessmentAttempts.Count > 0),
            (recentActivityScore, 10, activeDates.Count > 0));
        var commitmentScore = WeightedAverage(
            (academic.AttendancePercent, 20, attendanceRows.Count > 0),
            (assignmentCompletionScore, 25, assignmentAvailable),
            (codingEffortScore, 20, codingSubmissions.Count > 0),
            (roadmapScore, 15, roadmaps.Count > 0),
            (recentActivityScore, 20, activeDates.Count > 0));
        var adaptabilityScore = WeightedAverage(
            (roadmapScore, 35, roadmaps.Count > 0),
            (languageVarietyScore, 25, codingSubmissions.Count > 0),
            (assessmentScore, 20, assessmentAttempts.Count > 0),
            (recentActivityScore, 20, activeDates.Count > 0));
        var problemSolvingScore = WeightedAverage(
            (coding.CodeQualityScore, 35, codingSubmissions.Count > 0),
            (coding.TestCasePassRatePercent, 35, codingSubmissions.Count > 0),
            (Math.Min(100, coding.ProblemsSolved * 6), 20, codingSubmissions.Count > 0),
            (assessmentScore, 10, assessmentAttempts.Count > 0));
        var collaborationScore = reviewedAssignments == 0
            ? 0
            : ClampPercent(
                45 +
                Math.Min(45, reviewedAssignments * 10) +
                (latestSubmissions.Values.Any(x => Has(x.Feedback)) ? 10 : 0));
        var emotionalIntelligenceScore = reviewedAssignments == 0
            ? 0
            : WeightedAverage(
                (professionalBehaviourScore, 50, true),
                (disciplineScore, 30, disciplineScore > 0),
                (collaborationScore, 20, collaborationScore > 0));

        var missedAssignmentRate = RatioPercent(missedAssignments, overdueAssignments);
        var inactivityRisk = CalculateInactivityRisk(activeDates, now);
        var riskScore = ClampPercent(
            ((100 - commitmentScore) * 35 +
             absenceRate * 25 +
             missedAssignmentRate * 25 +
             inactivityRisk * 15) / 100);

        return new AxiPassportBehaviourAnalyticsDto
        {
            CommitmentScore = commitmentScore,
            DisciplineScore = disciplineScore,
            LearningConsistency = consistencyScore,
            ProfessionalBehaviour = professionalBehaviourScore,
            EngagementMomentum = recentActivityScore,
            TimelinessScore = timelinessScore,
            EffortScore = codingEffortScore,
            RiskScore = riskScore,
            EvidenceCount = attendanceRows.Count +
                assignedAssignments.Count +
                assignmentSubmissions.Count +
                lessonProgresses.Count +
                codingSubmissions.Count +
                assessmentAttempts.Count +
                roadmaps.Count,
            CommitmentLevel = DescribeCommitmentLevel(commitmentScore, hasBehaviourEvidence),
            RiskLevel = DescribeRiskLevel(riskScore),
            BehaviourSummary = BuildBehaviourSummary(commitmentScore, disciplineScore, consistencyScore, riskScore),
            NextBestAction = BuildNextBehaviourAction(
                academic.AttendancePercent,
                assignmentCompletionScore,
                missedAssignments,
                recentActivityScore,
                codingEffortScore,
                roadmapScore,
                roadmaps.Count),
            Collaboration = collaborationScore,
            Adaptability = adaptabilityScore,
            ProblemSolving = problemSolvingScore,
            EmotionalIntelligence = emotionalIntelligenceScore,
            CommitmentSignals = new List<AxiPassportTableRowDto>
            {
                Signal("Attendance commitment", $"{attendanceRows.Count} attendance records", attendanceRows.Count > 0 ? "20% weight" : "Missing source", academic.AttendancePercent),
                Signal("Assignment follow-through", assignedAssignments.Count == 0 ? $"{assignmentSubmissions.Count} submissions" : $"{submittedAssignmentCount}/{assignedAssignments.Count} submitted", assignmentAvailable ? "25% weight" : "Missing source", assignmentCompletionScore),
                Signal("Coding effort", $"{coding.TotalSubmissions} submissions, {coding.ProblemsSolved} solved", codingSubmissions.Count > 0 ? "20% weight" : "Missing source", codingEffortScore),
                Signal("Roadmap ownership", roadmaps.Count == 0 ? "No roadmap activity" : $"{roadmaps.Count} roadmap(s), {roadmapScore}% avg progress", roadmaps.Count > 0 ? "15% weight" : "Missing source", roadmapScore),
                Signal("Recent learning activity", $"{activeDaysLast30} active day(s) in 30 days, {streakDays} day streak", activeDates.Count > 0 ? "20% weight" : "Missing source", recentActivityScore)
            },
            BehaviourSignals = new List<AxiPassportTableRowDto>
            {
                Signal("Discipline", $"{absentCount} absent, {lateCount} late", attendanceRows.Count > 0 || assignedAssignments.Count > 0 ? DescribeScore(disciplineScore) : "Missing source", disciplineScore),
                Signal("Deadline discipline", submittedAssignmentCount == 0 ? "No submitted assignment deadlines" : $"{onTimeAssignments}/{submittedAssignmentCount} on time", submittedAssignmentCount > 0 ? DescribeScore(timelinessScore) : "Missing source", timelinessScore),
                Signal("Learning consistency", $"{completedLessons}/{lessonProgresses.Count} lessons, {activeDaysLast30} active days", activeDates.Count > 0 ? DescribeScore(consistencyScore) : "Missing source", consistencyScore),
                Signal("Professional follow-through", $"{reviewedAssignments} reviewed submission(s)", professionalBehaviourScore > 0 ? DescribeScore(professionalBehaviourScore) : "Missing source", professionalBehaviourScore),
                Signal("Adaptability", $"{coding.LanguageDistribution.Count} language(s), {roadmaps.Count} roadmap(s)", adaptabilityScore > 0 ? DescribeScore(adaptabilityScore) : "Missing source", adaptabilityScore),
                Signal("Risk", $"{missedAssignments} missed overdue assignment(s)", DescribeRiskLevel(riskScore), riskScore)
            }
        };
    }

    /// <summary>
    /// Determines whether is submitted assignment status for AxiPassportAnalyticsService.
    /// </summary>
    private static bool IsSubmittedAssignmentStatus(AssignmentSubmissionStatus status) =>
        status is AssignmentSubmissionStatus.Submitted or
            AssignmentSubmissionStatus.Reviewed or
            AssignmentSubmissionStatus.RevisionRequested;

    /// <summary>
    /// Performs the weighted average operation for AxiPassportAnalyticsService.
    /// </summary>
    private static int WeightedAverage(params (int Score, int Weight, bool Available)[] factors)
    {
        var available = factors
            .Where(x => x.Available && x.Weight > 0)
            .ToList();

        if (available.Count == 0)
        {
            return 0;
        }

        var weightedTotal = available.Sum(x => x.Score * x.Weight);
        var weightTotal = available.Sum(x => x.Weight);

        return ClampPercent((int)Math.Round((decimal)weightedTotal / weightTotal));
    }

    /// <summary>
    /// Calculates recent activity score for AxiPassportAnalyticsService.
    /// </summary>
    private static int CalculateRecentActivityScore(
        IReadOnlyList<DateTime> activityDates,
        DateTime now)
    {
        if (activityDates.Count == 0)
        {
            return 0;
        }

        var activeDaysLast30 = activityDates
            .Where(x => x >= now.AddDays(-30))
            .Select(x => x.Date)
            .Distinct()
            .Count();
        var frequencyScore = RatioPercent(activeDaysLast30, 12);
        var latestActivity = activityDates.Max();
        var daysSinceLatest = Math.Max(0, (now - latestActivity).TotalDays);
        var recencyScore = daysSinceLatest switch
        {
            <= 2 => 100,
            <= 7 => 80,
            <= 14 => 55,
            <= 30 => 30,
            _ => 0
        };

        return WeightedAverage(
            (frequencyScore, 65, true),
            (recencyScore, 35, true));
    }

    /// <summary>
    /// Calculates recent streak days for AxiPassportAnalyticsService.
    /// </summary>
    private static int CalculateRecentStreakDays(
        IReadOnlyList<DateTime> activityDates,
        DateTime now)
    {
        var activeDays = activityDates
            .Select(x => x.Date)
            .Distinct()
            .ToHashSet();

        if (activeDays.Count == 0)
        {
            return 0;
        }

        var cursor = activeDays.Contains(now.Date)
            ? now.Date
            : activeDays.Max();
        var streak = 0;

        while (activeDays.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return streak;
    }

    /// <summary>
    /// Calculates inactivity risk for AxiPassportAnalyticsService.
    /// </summary>
    private static int CalculateInactivityRisk(
        IReadOnlyList<DateTime> activityDates,
        DateTime now)
    {
        if (activityDates.Count == 0)
        {
            return 100;
        }

        var daysSinceLatest = Math.Max(0, (now - activityDates.Max()).TotalDays);
        return daysSinceLatest switch
        {
            <= 3 => 0,
            <= 7 => 15,
            <= 14 => 35,
            <= 30 => 60,
            _ => 100
        };
    }

    /// <summary>
    /// Performs the describe commitment level operation for AxiPassportAnalyticsService.
    /// </summary>
    private static string DescribeCommitmentLevel(int score, bool hasEvidence)
    {
        if (!hasEvidence)
        {
            return "No Evidence";
        }

        return score switch
        {
            >= 85 => "Exceptional Commitment",
            >= 70 => "Strong Commitment",
            >= 50 => "Developing Commitment",
            >= 25 => "At Risk Commitment",
            _ => "Insufficient Commitment Evidence"
        };
    }

    /// <summary>
    /// Performs the describe risk level operation for AxiPassportAnalyticsService.
    /// </summary>
    private static string DescribeRiskLevel(int riskScore) => riskScore switch
    {
        <= 25 => "Low Risk",
        <= 50 => "Moderate Risk",
        <= 75 => "High Risk",
        _ => "Critical Risk"
    };

    /// <summary>
    /// Builds behaviour summary for AxiPassportAnalyticsService.
    /// </summary>
    private static string BuildBehaviourSummary(
        int commitmentScore,
        int disciplineScore,
        int consistencyScore,
        int riskScore)
    {
        return $"{DescribeCommitmentLevel(commitmentScore, true)} with {DescribeScore(disciplineScore).ToLowerInvariant()} discipline, {DescribeScore(consistencyScore).ToLowerInvariant()} consistency, and {DescribeRiskLevel(riskScore).ToLowerInvariant()}.";
    }

    /// <summary>
    /// Builds next behaviour action for AxiPassportAnalyticsService.
    /// </summary>
    private static string BuildNextBehaviourAction(
        int attendanceScore,
        int assignmentCompletionScore,
        int missedAssignments,
        int recentActivityScore,
        int codingEffortScore,
        int roadmapScore,
        int roadmapCount)
    {
        if (missedAssignments > 0)
        {
            return "Clear overdue assignments first, then maintain on-time submissions for the next two weeks.";
        }

        if (attendanceScore > 0 && attendanceScore < 75)
        {
            return "Improve class attendance and avoid late marks for the next scheduled sessions.";
        }

        if (assignmentCompletionScore > 0 && assignmentCompletionScore < 75)
        {
            return "Submit all currently assigned work and request mentor review for pending assignments.";
        }

        if (recentActivityScore < 50)
        {
            return "Create a visible weekly activity rhythm through lessons, practice, or assessments.";
        }

        if (codingEffortScore > 0 && codingEffortScore < 60)
        {
            return "Increase coding practice consistency and solve more accepted problems.";
        }

        if (roadmapCount > 0 && roadmapScore < 60)
        {
            return "Continue roadmap progress until the active roadmap crosses 60%.";
        }

        return "Maintain the current rhythm and add mentor-reviewed evidence to strengthen the profile.";
    }

    /// <summary>
    /// Performs the signal operation for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportTableRowDto Signal(
        string label,
        string value,
        string status,
        int score) => new()
        {
            Label = label,
            Value = value,
            Status = status,
            Score = ClampPercent(score)
        };

    /// <summary>
    /// Builds career analytics for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportCareerAnalyticsDto BuildCareerAnalytics(
        AxiPassportProfileDto profile,
        AxiPassportCodingAnalyticsDto coding,
        AxiPassportAcademicAnalyticsDto academic,
        IReadOnlyList<AxiForge.Domain.Entities.AssessmentAttempt> assessmentAttempts)
    {
        var interviewScore = profile.MockInterviewCompleted
            ? Math.Max(60, assessmentAttempts.Count == 0
                ? 60
                : ClampPercent((int)Math.Round(assessmentAttempts.Average(x => x.Score))))
            : 0;

        var technicalScore = ClampPercent(
            (coding.CodeQualityScore + coding.TestCasePassRatePercent + academic.AverageAssessmentScore) / 3);
        var softSkillScore = ClampPercent(interviewScore == 0
            ? 0
            : (interviewScore + (Has(profile.LinkedInProfile) ? 70 : 0)) / 2);

        var skillGaps = new List<string>();
        if (!profile.ResumeUploaded)
        {
            skillGaps.Add("Resume evidence");
        }

        if (!Has(profile.LinkedInProfile))
        {
            skillGaps.Add("LinkedIn profile");
        }

        if (coding.ProblemsSolved < 25)
        {
            skillGaps.Add("More accepted coding problems");
        }

        if (academic.AttendancePercent < 75 && academic.AttendancePercent > 0)
        {
            skillGaps.Add("Attendance consistency");
        }

        if (!profile.EducationVerificationConsent)
        {
            skillGaps.Add("Education verification consent");
        }

        return new AxiPassportCareerAnalyticsDto
        {
            ResumeScore = profile.ResumeUploaded ? 100 : 0,
            PortfolioScore = profile.PortfolioAvailable || Has(profile.PortfolioWebsite) ? 100 : 0,
            LinkedInScore = Has(profile.LinkedInProfile) ? 100 : 0,
            GitHubScore = Has(profile.GitHubProfile) ? Math.Max(70, coding.ProblemsSolved * 2) : 0,
            InterviewScore = interviewScore,
            TechnicalScore = technicalScore,
            SoftSkillScore = softSkillScore,
            PlacementProbability = ClampPercent((technicalScore * 45 + softSkillScore * 20 + academic.CompletionRatePercent * 20 + coding.AccuracyPercent * 15) / 100),
            SuitableRoles = BuildSuitableRoles(profile, coding),
            SkillGaps = skillGaps
        };
    }

    /// <summary>
    /// Builds trust analytics for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportTrustAnalyticsDto BuildTrustAnalytics(AxiPassportProfileDto profile)
    {
        var verifiedItems = profile.VerificationItems.Count(x =>
            x.VerificationStatus.Contains("Verified", StringComparison.OrdinalIgnoreCase));
        var requestedItems = profile.VerificationItems.Count(x =>
            x.VerificationStatus.Contains("Requested", StringComparison.OrdinalIgnoreCase));
        var evidenceScore = ClampPercent(
            verifiedItems * 18 +
            requestedItems * 8 +
            profile.Documents.Count * 6 +
            (profile.TermsAccepted ? 5 : 0) +
            (profile.PrivacyConsent ? 5 : 0) +
            (profile.DataProcessingConsent ? 5 : 0));

        var identityTrust = ClampPercent(
            (Has(profile.EmailAddress) ? 20 : 0) +
            (Has(profile.MobileNumber) ? 20 : 0) +
            (Has(profile.GovernmentIdReference) ? 15 : 0) +
            (Has(profile.StudentIdNumber) ? 15 : 0) +
            (profile.EducationVerificationConsent ? 15 : 0) +
            (profile.EmployerProfileSharingConsent ? 15 : 0));

        return new AxiPassportTrustAnalyticsDto
        {
            TotalVerifications = profile.VerificationItems.Count,
            VerifiedItems = verifiedItems,
            RequestedVerifications = requestedItems,
            DocumentCount = profile.Documents.Count,
            IdentityTrustScore = identityTrust,
            EvidenceStrengthScore = evidenceScore,
            VerificationTable = profile.VerificationItems.Select(x => new AxiPassportTableRowDto
            {
                Label = x.InformationName,
                Value = x.VerificationSource,
                Status = x.VerificationStatus,
                Score = x.VerificationStatus.Contains("Verified", StringComparison.OrdinalIgnoreCase) ? 100 :
                    x.VerificationStatus.Contains("Requested", StringComparison.OrdinalIgnoreCase) ? 60 : 35
            }).ToList()
        };
    }

    /// <summary>
    /// Builds executive metrics for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportExecutiveMetricsDto BuildExecutiveMetrics(
        AxiPassportProfileDto profile,
        AxiPassportAcademicAnalyticsDto academic,
        AxiPassportCodingAnalyticsDto coding,
        AxiPassportBehaviourAnalyticsDto behaviour,
        AxiPassportCareerAnalyticsDto career,
        AxiPassportTrustAnalyticsDto trust,
        IReadOnlyList<AxiPassportSkillSignalDto> skills)
    {
        var profileCompletion = CalculateProfileCompletion(profile);
        var skillConfidence = skills.Count == 0
            ? 0
            : ClampPercent((int)Math.Round(skills.Average(x => x.ConfidencePercent)));
        var industryReadiness = ClampPercent(
            (career.TechnicalScore * 35 +
             career.PortfolioScore * 15 +
             career.GitHubScore * 15 +
             trust.EvidenceStrengthScore * 20 +
             career.InterviewScore * 15) / 100);
        var learningMaturity = ClampPercent(
            (academic.CompletionRatePercent * 35 +
             academic.AttendancePercent * 25 +
             academic.AverageAssessmentScore * 20 +
             coding.TestCasePassRatePercent * 20) / 100);
        var professionalMaturity = ClampPercent(
            (behaviour.ProfessionalBehaviour * 35 +
             behaviour.DisciplineScore * 25 +
             career.ResumeScore * 15 +
             career.LinkedInScore * 10 +
             trust.IdentityTrustScore * 15) / 100);
        var leadership = ClampPercent(
            Has(profile.PreviousProjects) || Has(profile.CurrentCompany)
                ? 45 + Math.Min(55, profile.VerificationItems.Count * 6 + coding.ProblemsSolved)
                : 0);
        var commitment = behaviour.CommitmentScore;
        var trustScore = ClampPercent((trust.IdentityTrustScore + trust.EvidenceStrengthScore) / 2);
        var readiness = ClampPercent(
            (career.TechnicalScore * 35 +
             professionalMaturity * 20 +
             commitment * 15 +
             trustScore * 15 +
             profileCompletion * 15) / 100);
        var employability = ClampScore1000(
            readiness * 3 +
            skillConfidence * 2 +
            industryReadiness * 2 +
            learningMaturity +
            professionalMaturity +
            trustScore);

        return new AxiPassportExecutiveMetricsDto
        {
            EmployabilityScore = employability,
            PlacementReadinessPercent = readiness,
            SkillConfidenceIndex = skillConfidence,
            IndustryReadiness = industryReadiness,
            LearningMaturity = learningMaturity,
            ProfessionalMaturity = professionalMaturity,
            LeadershipScore = leadership,
            CommitmentIndex = commitment,
            TrustScore = trustScore,
            ProfileCompletionPercent = profileCompletion
        };
    }

    /// <summary>
    /// Builds recruiter analytics for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportRecruiterAnalyticsDto BuildRecruiterAnalytics(
        AxiPassportExecutiveMetricsDto executive,
        AxiPassportBehaviourAnalyticsDto behaviour,
        AxiPassportCareerAnalyticsDto career)
    {
        var recommendation = executive.EmployabilityScore switch
        {
            >= 800 => "Strong Hire",
            >= 650 => "Interview Recommended",
            >= 500 => "Training Pipeline",
            _ => "Needs More Evidence"
        };

        return new AxiPassportRecruiterAnalyticsDto
        {
            HiringRecommendation = recommendation,
            PredictedJobFit = career.PlacementProbability,
            PredictedLearningAbility = executive.LearningMaturity,
            BehaviourProfile = DescribeScore(behaviour.ProfessionalBehaviour),
            LeadershipProfile = DescribeScore(executive.LeadershipScore),
            ReliabilityProfile = DescribeScore(behaviour.DisciplineScore)
        };
    }

    /// <summary>
    /// Builds skill signals for AxiPassportAnalyticsService.
    /// </summary>
    private static List<AxiPassportSkillSignalDto> BuildSkillSignals(
        AxiPassportProfileDto profile,
        IReadOnlyList<AxiForge.Domain.Entities.CodingSubmission> submissions,
        IReadOnlyList<AxiForge.Domain.Entities.AssessmentAttempt> assessmentAttempts)
    {
        var skillNames = Split(profile.ProgrammingLanguages)
            .Concat(Split(profile.Frameworks))
            .Concat(Split(profile.Databases))
            .Concat(Split(profile.CloudPlatforms))
            .Concat(Split(profile.Tools))
            .Concat(submissions.Select(x => x.Language))
            .Concat(submissions.Select(x => x.Problem.Topic))
            .Where(Has)
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(16)
            .ToList();

        var averageAssessment = assessmentAttempts.Count == 0
            ? 0
            : ClampPercent((int)Math.Round(assessmentAttempts.Average(x => x.Score)));

        return skillNames.Select(skill =>
        {
            var relatedSubmissions = submissions
                .Where(x =>
                    ContainsIgnoreCase(x.Language, skill) ||
                    ContainsIgnoreCase(x.Problem.Topic, skill) ||
                    ContainsIgnoreCase(x.Problem.Tags, skill))
                .ToList();

            var accepted = relatedSubmissions.Count(x => IsAccepted(x.Status));
            var confidence = ClampPercent(
                35 +
                accepted * 8 +
                RatioPercent(relatedSubmissions.Sum(x => x.PassedTests), relatedSubmissions.Sum(x => x.TotalTests)) / 3 +
                averageAssessment / 4);

            return new AxiPassportSkillSignalDto
            {
                SkillName = skill,
                SkillLevel = ClampPercent(confidence),
                ConfidencePercent = confidence,
                LastVerified = relatedSubmissions.Count == 0
                    ? "Self-declared"
                    : relatedSubmissions.Max(x => x.SubmittedAt).ToLocalTime().ToString("dd MMM yyyy"),
                VerificationSource = relatedSubmissions.Count == 0
                    ? "AxiPassport profile"
                    : "AxiForge coding practice",
                ProjectsUsingSkill = CountSkillMentions(profile.PreviousProjects, skill),
                MentorRating = 0,
                AiRating = averageAssessment
            };
        }).ToList();
    }

    /// <summary>
    /// Builds source coverage for AxiPassportAnalyticsService.
    /// </summary>
    private static List<AxiPassportSourceSignalDto> BuildSourceCoverage(
        AxiCoreUser? coreUser,
        IReadOnlyList<AxiCoreProductAccess> productAccess,
        AxiPlus.Domain.Entities.Student? student,
        int moduleCount,
        int submissionCount,
        int assessmentCount,
        int roadmapCount,
        AxiPassportProfileDto profile)
    {
        return new List<AxiPassportSourceSignalDto>
        {
            Source("AxiCore identity", coreUser == null ? "Account not found" : $"{coreUser.Email} with {productAccess.Count} product entitlements", coreUser != null, "AxiCoreDb"),
            Source("AxiPlus profile", student == null ? "Student record not found by email" : $"{student.FullName}, {student.Track.Name}", student != null, "AxiPlusDb"),
            Source("AxiPlus modules", moduleCount == 0 ? "No module assignments yet" : $"{moduleCount} module assignments", moduleCount > 0, "AxiPlusDb"),
            Source("AxiForge coding", submissionCount == 0 ? "No coding submissions yet" : $"{submissionCount} coding submissions", submissionCount > 0, "AxiForgeDb"),
            Source("AxiForge assessments", assessmentCount == 0 ? "No assessment attempts yet" : $"{assessmentCount} assessment attempts", assessmentCount > 0, "AxiForgeDb"),
            Source("AxiForge roadmaps", roadmapCount == 0 ? "No roadmap activity yet" : $"{roadmapCount} enrolled roadmaps", roadmapCount > 0, "AxiForgeDb"),
            Source("AxiHire verification", profile.VerificationItems.Count == 0 ? "No verification items yet" : $"{profile.VerificationItems.Count} verification items", profile.VerificationItems.Count > 0, "AxiHireDb"),
            Source("AxiHire documents", profile.Documents.Count == 0 ? "No uploaded document URLs yet" : $"{profile.Documents.Count} document references", profile.Documents.Count > 0, "AxiHireDb"),
            Source("AI interview analytics", profile.MockInterviewCompleted ? "Mock interview completion captured" : "Interview scoring source not connected yet", profile.MockInterviewCompleted, "AxiHireDb calculated snapshot"),
            Source("Internship and employer feedback", profile.InternshipCompleted || profile.VerificationItems.Any(x => x.InformationName.Contains("Employment", StringComparison.OrdinalIgnoreCase)) ? "Evidence available through profile or verification records" : "No internship/employer evidence yet", profile.InternshipCompleted, "AxiHireDb")
        };

        /// <summary>
        /// Performs the source operation for the current component.
        /// </summary>
        static AxiPassportSourceSignalDto Source(
            string source,
            string detail,
            bool available,
            string storedIn) => new()
            {
                Source = source,
                Detail = detail,
                Available = available,
                StoredIn = storedIn
            };
    }

    /// <summary>
    /// Builds score breakdown for AxiPassportAnalyticsService.
    /// </summary>
    private static List<AxiPassportScoreContributionDto> BuildScoreBreakdown(
        AxiPassportExecutiveMetricsDto executive,
        AxiPassportAcademicAnalyticsDto academic,
        AxiPassportCodingAnalyticsDto coding,
        AxiPassportBehaviourAnalyticsDto behaviour,
        AxiPassportCareerAnalyticsDto career,
        AxiPassportTrustAnalyticsDto trust)
    {
        return new List<AxiPassportScoreContributionDto>
        {
            Contribution("Technical strength", 30, career.TechnicalScore, "AxiForge submissions and assessments"),
            Contribution("Learning maturity", 15, executive.LearningMaturity, "AxiPlus modules, attendance, assignments"),
            Contribution("Career readiness", 15, career.PlacementProbability, "AxiPassport profile and evidence"),
            Contribution("Behaviour and commitment", 15, behaviour.CommitmentScore, "Attendance, assignments, coding effort, roadmap activity, recent learning momentum"),
            Contribution("Trust and verification", 15, executive.TrustScore, "AxiHire verification and documents"),
            Contribution("Profile completeness", 10, executive.ProfileCompletionPercent, "AxiPassport profile")
        };

        /// <summary>
        /// Performs the contribution operation for the current component.
        /// </summary>
        static AxiPassportScoreContributionDto Contribution(
            string area,
            int weight,
            int score,
            string source) => new()
            {
                Area = area,
                Weight = weight,
                Score = score,
                WeightedPoints = (int)Math.Round(weight * (score / 100m)),
                Source = source
            };
    }

    /// <summary>
    /// Builds charts for AxiPassportAnalyticsService.
    /// </summary>
    private static List<AxiPassportChartSeriesDto> BuildCharts(
        AxiPassportExecutiveMetricsDto executive,
        AxiPassportAcademicAnalyticsDto academic,
        AxiPassportCodingAnalyticsDto coding,
        AxiPassportBehaviourAnalyticsDto behaviour,
        AxiPassportCareerAnalyticsDto career,
        AxiPassportTrustAnalyticsDto trust,
        IReadOnlyList<AxiForge.Domain.Entities.CodingSubmission> submissions)
    {
        return new List<AxiPassportChartSeriesDto>
        {
            new()
            {
                Name = "Executive Score Radar",
                ChartType = "Radar",
                Points =
                {
                    Point("Skills", executive.SkillConfidenceIndex),
                    Point("Industry", executive.IndustryReadiness),
                    Point("Learning", executive.LearningMaturity),
                    Point("Professional", executive.ProfessionalMaturity),
                    Point("Commitment", executive.CommitmentIndex),
                    Point("Trust", executive.TrustScore)
                }
            },
            new()
            {
                Name = "Academic Trends",
                ChartType = "Bar",
                Points =
                {
                    Point("Completion", academic.CompletionRatePercent),
                    Point("Attendance", academic.AttendancePercent),
                    Point("Assessment", academic.AverageAssessmentScore)
                }
            },
            new()
            {
                Name = "Coding Analytics",
                ChartType = "Bar",
                Points =
                {
                    Point("Accuracy", coding.AccuracyPercent),
                    Point("Test Pass", coding.TestCasePassRatePercent),
                    Point("Runtime", coding.RuntimeEfficiencyPercent),
                    Point("Quality", coding.CodeQualityScore)
                }
            },
            new()
            {
                Name = "Behaviour Analytics",
                ChartType = "Bar",
                Points =
                {
                    Point("Commitment", behaviour.CommitmentScore),
                    Point("Discipline", behaviour.DisciplineScore),
                    Point("Consistency", behaviour.LearningConsistency),
                    Point("Momentum", behaviour.EngagementMomentum),
                    Point("Timeliness", behaviour.TimelinessScore),
                    Point("Effort", behaviour.EffortScore),
                    Point("Professional", behaviour.ProfessionalBehaviour),
                    Point("Adaptability", behaviour.Adaptability),
                    Point("Problem Solving", behaviour.ProblemSolving),
                    Point("Risk Control", 100 - behaviour.RiskScore)
                }
            },
            new()
            {
                Name = "Career Readiness",
                ChartType = "Bar",
                Points =
                {
                    Point("Resume", career.ResumeScore),
                    Point("Portfolio", career.PortfolioScore),
                    Point("LinkedIn", career.LinkedInScore),
                    Point("GitHub", career.GitHubScore),
                    Point("Interview", career.InterviewScore),
                    Point("Technical", career.TechnicalScore)
                }
            },
            new()
            {
                Name = "Trust Verification",
                ChartType = "Bar",
                Points =
                {
                    Point("Identity", trust.IdentityTrustScore),
                    Point("Evidence", trust.EvidenceStrengthScore),
                    Point("Verified", trust.VerifiedItems),
                    Point("Requested", trust.RequestedVerifications)
                }
            },
            BuildCodingProgressChart(submissions)
        };

        /// <summary>
        /// Performs the point operation for the current component.
        /// </summary>
        static AxiPassportChartPointDto Point(string label, decimal value) => new()
        {
            Label = label,
            Value = Math.Round(value, 1)
        };
    }

    /// <summary>
    /// Builds coding progress chart for AxiPassportAnalyticsService.
    /// </summary>
    private static AxiPassportChartSeriesDto BuildCodingProgressChart(
        IReadOnlyList<AxiForge.Domain.Entities.CodingSubmission> submissions)
    {
        var grouped = submissions
            .GroupBy(x => x.SubmittedAt.Date)
            .OrderBy(x => x.Key)
            .TakeLast(12)
            .Select(x => new AxiPassportChartPointDto
            {
                Label = x.Key.ToString("dd MMM"),
                Value = x.Count(s => IsAccepted(s.Status))
            })
            .ToList();

        return new AxiPassportChartSeriesDto
        {
            Name = "Coding Progress Trend",
            ChartType = "Line",
            Points = grouped
        };
    }

    /// <summary>
    /// Builds timeline for AxiPassportAnalyticsService.
    /// </summary>
    private static List<AxiPassportTimelineItemDto> BuildTimeline(
        AxiPassportProfileDto profile,
        IReadOnlyList<AxiPlus.Domain.Entities.StudentModule> modules,
        IReadOnlyList<AxiForge.Domain.Entities.CodingSubmission> submissions,
        IReadOnlyList<AxiForge.Domain.Entities.AssessmentAttempt> assessmentAttempts,
        IReadOnlyList<AxiForge.Domain.Entities.StudentRoadmap> roadmaps)
    {
        var timeline = new List<AxiPassportTimelineItemDto>();

        timeline.AddRange(modules
            .Where(x => x.CompletedAt.HasValue)
            .Select(x => new AxiPassportTimelineItemDto
            {
                At = x.CompletedAt!.Value,
                Title = $"Completed {x.Module.Title}",
                Detail = $"{x.ProgressPercentage:0}% module progress",
                Source = "AxiPlus"
            }));

        timeline.AddRange(submissions
            .Where(x => IsAccepted(x.Status))
            .Take(12)
            .Select(x => new AxiPassportTimelineItemDto
            {
                At = x.SubmittedAt,
                Title = $"Solved {x.Problem.Title}",
                Detail = $"{x.Language}, {x.PassedTests}/{x.TotalTests} tests",
                Source = "AxiForge"
            }));

        timeline.AddRange(assessmentAttempts
            .Where(x => x.SubmittedAt.HasValue)
            .Take(8)
            .Select(x => new AxiPassportTimelineItemDto
            {
                At = x.SubmittedAt!.Value,
                Title = x.AssessmentTemplate.Title,
                Detail = $"{x.Score}% - {x.Status}",
                Source = "AxiForge"
            }));

        timeline.AddRange(roadmaps
            .Take(8)
            .Select(x => new AxiPassportTimelineItemDto
            {
                At = x.EnrolledAt,
                Title = $"Roadmap: {x.RoadmapTemplate.Title}",
                Detail = $"{x.ProgressPercentage}% progress",
                Source = "AxiForge"
            }));

        timeline.AddRange(profile.VerificationItems
            .Where(x => x.VerifiedAt.HasValue)
            .Select(x => new AxiPassportTimelineItemDto
            {
                At = x.VerifiedAt!.Value,
                Title = x.InformationName,
                Detail = x.VerificationStatus,
                Source = "AxiHire"
            }));

        return timeline
            .OrderByDescending(x => x.At)
            .Take(20)
            .ToList();
    }

    /// <summary>
    /// Calculates profile completion for AxiPassportAnalyticsService.
    /// </summary>
    private static int CalculateProfileCompletion(AxiPassportProfileDto profile)
    {
        var checks = new[]
        {
            Has(profile.DisplayName),
            Has(profile.EmailAddress),
            Has(profile.MobileNumber),
            Has(profile.ProfilePhotoUrl),
            Has(profile.CurrentAddress),
            Has(profile.CollegeOrUniversity) || Has(profile.SchoolName),
            Has(profile.Degree) || Has(profile.CurrentQualification),
            Has(profile.DesiredJobRole),
            Has(profile.ProgrammingLanguages),
            Has(profile.LinkedInProfile),
            Has(profile.GitHubProfile),
            profile.ResumeUploaded,
            profile.PortfolioAvailable || Has(profile.PortfolioWebsite),
            profile.TermsAccepted,
            profile.PrivacyConsent,
            profile.DataProcessingConsent,
            Has(profile.EmergencyContactName),
            profile.Documents.Count > 0
        };

        return RatioPercent(checks.Count(x => x), checks.Length);
    }

    /// <summary>
    /// Builds suitable roles for AxiPassportAnalyticsService.
    /// </summary>
    private static List<string> BuildSuitableRoles(
        AxiPassportProfileDto profile,
        AxiPassportCodingAnalyticsDto coding)
    {
        var roles = new List<string>();

        if (Has(profile.DesiredJobRole))
        {
            roles.Add(profile.DesiredJobRole);
        }

        var stack = $"{profile.ProgrammingLanguages} {profile.Frameworks} {profile.Databases} {profile.CloudPlatforms}";
        if (ContainsIgnoreCase(stack, "react") || ContainsIgnoreCase(stack, "javascript"))
        {
            roles.Add("Frontend Developer");
        }

        if (ContainsIgnoreCase(stack, "c#") || ContainsIgnoreCase(stack, ".net") || ContainsIgnoreCase(stack, "java"))
        {
            roles.Add("Backend Developer");
        }

        if (ContainsIgnoreCase(stack, "sql") || ContainsIgnoreCase(stack, "python") || ContainsIgnoreCase(stack, "analytics"))
        {
            roles.Add("Data Analyst");
        }

        if (ContainsIgnoreCase(stack, "azure") || ContainsIgnoreCase(stack, "aws") || ContainsIgnoreCase(stack, "docker"))
        {
            roles.Add("Cloud Engineer");
        }

        if (coding.ProblemsSolved >= 25)
        {
            roles.Add("Software Engineer");
        }

        if (roles.Count == 0)
        {
            roles.Add("Trainee Software Developer");
        }

        return roles
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(6)
            .ToList();
    }

    /// <summary>
    /// Determines whether has any source code comment for AxiPassportAnalyticsService.
    /// </summary>
    private static bool HasAnySourceCodeComment(
        IReadOnlyList<AxiForge.Domain.Entities.CodingSubmission> submissions)
    {
        return submissions.Any(x =>
            x.SourceCode.Contains("//", StringComparison.Ordinal) ||
            x.SourceCode.Contains("/*", StringComparison.Ordinal) ||
            x.SourceCode.Contains("#", StringComparison.Ordinal));
    }

    /// <summary>
    /// Performs the count skill mentions operation for AxiPassportAnalyticsService.
    /// </summary>
    private static int CountSkillMentions(string text, string skill)
    {
        if (!Has(text) || !Has(skill))
        {
            return 0;
        }

        return text.Split(
                new[] { ',', ';', '\n', '\r', '|', '/' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Count(x => ContainsIgnoreCase(x, skill));
    }

    /// <summary>
    /// Performs the split operation for AxiPassportAnalyticsService.
    /// </summary>
    private static IEnumerable<string> Split(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? Enumerable.Empty<string>()
            : value.Split(
                new[] { ',', ';', '\n', '\r', '|', '/' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Determines whether is accepted for AxiPassportAnalyticsService.
    /// </summary>
    private static bool IsAccepted(string status) =>
        status.Contains("Accepted", StringComparison.OrdinalIgnoreCase) ||
        status.Contains("Passed", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Performs the contains ignore case operation for AxiPassportAnalyticsService.
    /// </summary>
    private static bool ContainsIgnoreCase(string value, string search) =>
        !string.IsNullOrWhiteSpace(value) &&
        !string.IsNullOrWhiteSpace(search) &&
        value.Contains(search, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Performs the describe score operation for AxiPassportAnalyticsService.
    /// </summary>
    private static string DescribeScore(int score) => score switch
    {
        >= 85 => "Excellent",
        >= 70 => "Strong",
        >= 50 => "Developing",
        > 0 => "Needs Evidence",
        _ => "Not Measured"
    };

    /// <summary>
    /// Determines whether has for AxiPassportAnalyticsService.
    /// </summary>
    private static bool Has(string value) => !string.IsNullOrWhiteSpace(value);

    /// <summary>
    /// Performs the clean operation for AxiPassportAnalyticsService.
    /// </summary>
    private static string Clean(string value, string fallback = "") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    /// <summary>
    /// Performs the ratio percent operation for AxiPassportAnalyticsService.
    /// </summary>
    private static int RatioPercent(int numerator, int denominator)
    {
        if (denominator <= 0)
        {
            return 0;
        }

        return ClampPercent((int)Math.Round((decimal)numerator / denominator * 100m));
    }

    /// <summary>
    /// Performs the clamp percent operation for AxiPassportAnalyticsService.
    /// </summary>
    private static int ClampPercent(int value) => Math.Clamp(value, 0, 100);

    /// <summary>
    /// Performs the clamp score1000 operation for AxiPassportAnalyticsService.
    /// </summary>
    private static int ClampScore1000(int value) => Math.Clamp(value, 0, 1000);
}
