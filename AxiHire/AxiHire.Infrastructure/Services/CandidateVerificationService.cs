using AxiCore.Diagnostics;
using AxiForge.Infrastructure.Data;
using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Domain.Policies;
using AxiHire.Infrastructure.Data;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace AxiHire.Infrastructure.Services;

public sealed class CandidateVerificationService : ICandidateVerificationService
{
    private readonly AxiHireDbContext _context;
    private readonly AppDbContext _axiPlusContext;
    private readonly AxiForgeDbContext _axiForgeContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CandidateVerificationService> _logger;

    /// <summary>
    /// Initializes a new instance of CandidateVerificationService.
    /// </summary>
    public CandidateVerificationService(
        AxiHireDbContext context,
        AppDbContext axiPlusContext,
        AxiForgeDbContext axiForgeContext,
        IConfiguration configuration,
        ILogger<CandidateVerificationService> logger)
    {
        _context = context;
        _axiPlusContext = axiPlusContext;
        _axiForgeContext = axiForgeContext;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Gets recruiter-safe candidate passport summaries.
    /// Returns only verification-ready summary data and avoids raw LMS or practice history.
    /// </summary>
    public async Task<List<CandidateSummaryDto>> GetCandidatesAsync(
        Guid recruiterOrganizationId,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CandidateVerificationService), nameof(GetCandidatesAsync));
        try
        {
            await SyncConnectedStudentSnapshotsAsync(cancellationToken);

            var candidates = await _context.CandidatePassportSnapshots
                .AsNoTracking()
                .Where(x => x.EmployerProfileSharingConsent &&
                    (!_context.CandidateSharingGrants.Any(g => g.CandidatePassportSnapshotId == x.Id && g.RecruiterOrganizationId == recruiterOrganizationId) ||
                     _context.CandidateSharingGrants.Any(g => g.CandidatePassportSnapshotId == x.Id && g.RecruiterOrganizationId == recruiterOrganizationId && g.IsActive && (!g.ExpiresAt.HasValue || g.ExpiresAt > DateTime.UtcNow))))
                .OrderByDescending(x => x.ReadinessScore)
                .Select(x => new CandidateSummaryDto
                {
                    Id = x.Id,
                    DisplayName = x.DisplayName,
                    Headline = x.Headline,
                    PrimarySkill = x.PrimarySkill,
                    EmailAddress = x.EmailAddress,
                    PreferredLocation = string.IsNullOrWhiteSpace(x.PreferredLocation)
                        ? x.CurrentAddress
                        : x.PreferredLocation,
                    DesiredJobRole = x.DesiredJobRole,
                    PreferredTechnologyStack = x.PreferredTechnologyStack,
                    WorkPreference = x.WorkPreference,
                    ReadinessScore = x.ReadinessScore,
                    VerificationStatus = x.VerificationStatus,
                    EmploymentStatus = x.EmploymentStatus,
                    LastSyncedAt = x.LastSyncedAt
                })
                .ToListAsync(cancellationToken);

            var candidateIds = candidates.Select(x => x.Id).ToArray();
            var shortlistedIds = await _context.CandidateShortlistEntries
                .AsNoTracking()
                .Where(x => x.RecruiterOrganizationId == recruiterOrganizationId && x.IsActive && candidateIds.Contains(x.CandidatePassportSnapshotId))
                .Select(x => x.CandidatePassportSnapshotId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var inviteCounts = await _context.CandidateVerificationInvites
                .AsNoTracking()
                .Where(x => x.RecruiterOrganizationId == recruiterOrganizationId && candidateIds.Contains(x.CandidatePassportSnapshotId))
                .GroupBy(x => x.CandidatePassportSnapshotId)
                .Select(x => new { CandidateId = x.Key, Count = x.Count(), Last = x.Max(i => i.InvitedAt) })
                .ToListAsync(cancellationToken);

            var noteCounts = await _context.CandidateRecruiterNotes
                .AsNoTracking()
                .Where(x => x.RecruiterOrganizationId == recruiterOrganizationId && candidateIds.Contains(x.CandidatePassportSnapshotId))
                .GroupBy(x => x.CandidatePassportSnapshotId)
                .Select(x => new { CandidateId = x.Key, Count = x.Count(), Last = x.Max(n => n.CreatedAt) })
                .ToListAsync(cancellationToken);

            foreach (var candidate in candidates)
            {
                var inviteInfo = inviteCounts.FirstOrDefault(x => x.CandidateId == candidate.Id);
                var noteInfo = noteCounts.FirstOrDefault(x => x.CandidateId == candidate.Id);

                candidate.IsShortlisted = shortlistedIds.Contains(candidate.Id);
                candidate.InviteCount = inviteInfo?.Count ?? 0;
                candidate.NoteCount = noteInfo?.Count ?? 0;
                candidate.LastActivityAt = MaxDate(candidate.LastSyncedAt, inviteInfo?.Last, noteInfo?.Last);
            }

            return candidates;
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Gets one recruiter-safe candidate passport with verification invite history.
    /// Returns null when the candidate summary is not available to AxiHire.
    /// </summary>
    public async Task<CandidateDetailDto?> GetCandidateAsync(
        Guid candidateId,
        Guid? recruiterOrganizationId,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CandidateVerificationService), nameof(GetCandidateAsync));
        try
        {
            if (recruiterOrganizationId.HasValue && !await CanAccessAsync(candidateId, recruiterOrganizationId.Value, cancellationToken)) return null;
            var candidate = await _context.CandidatePassportSnapshots
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == candidateId, cancellationToken);

            if (candidate == null)
            {
                return null;
            }

            var invites = await _context.CandidateVerificationInvites
                .AsNoTracking()
                .Include(x => x.RecruiterOrganization)
                .Where(x => x.CandidatePassportSnapshotId == candidate.Id && (!recruiterOrganizationId.HasValue || x.RecruiterOrganizationId == recruiterOrganizationId.Value))
                .OrderByDescending(x => x.InvitedAt)
                .Select(x => new CandidateInviteDto
                {
                    Id = x.Id,
                    RecruiterOrganization = x.RecruiterOrganization.Name,
                    ContactEmail = x.RecruiterOrganization.ContactEmail,
                    Status = x.Status,
                    InvitedAt = x.InvitedAt,
                    ExpiresAt = x.ExpiresAt,
                    VerificationCode = x.VerificationCode,
                    VerificationUrl = x.VerificationUrl,
                    AccessedAt = x.AccessedAt
                })
                .ToListAsync(cancellationToken);

            var shortlist = await _context.CandidateShortlistEntries
                .AsNoTracking()
                .Where(x => x.CandidatePassportSnapshotId == candidate.Id && x.IsActive && (!recruiterOrganizationId.HasValue || x.RecruiterOrganizationId == recruiterOrganizationId.Value))
                .OrderByDescending(x => x.ShortlistedAt)
                .FirstOrDefaultAsync(cancellationToken);

            var notes = await _context.CandidateRecruiterNotes
                .AsNoTracking()
                .Where(x => x.CandidatePassportSnapshotId == candidate.Id && (!recruiterOrganizationId.HasValue || x.RecruiterOrganizationId == recruiterOrganizationId.Value))
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new CandidateNoteDto
                {
                    Id = x.Id,
                    RecruiterName = x.RecruiterName,
                    RecruiterEmail = x.RecruiterEmail,
                    OrganizationName = x.OrganizationName,
                    NoteText = x.NoteText,
                    Visibility = x.Visibility,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync(cancellationToken);

            var accessAudit = await _context.CandidateAccessAuditEntries
                .AsNoTracking()
                .Where(x => x.CandidatePassportSnapshotId == candidate.Id && (!recruiterOrganizationId.HasValue || x.RecruiterOrganizationId == recruiterOrganizationId.Value))
                .OrderByDescending(x => x.CreatedAt)
                .Take(20)
                .Select(x => new CandidateAccessAuditDto
                {
                    Id = x.Id,
                    RecruiterName = x.RecruiterName,
                    RecruiterEmail = x.RecruiterEmail,
                    OrganizationName = x.OrganizationName,
                    Action = x.Action,
                    Summary = x.Summary,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new CandidateDetailDto
            {
                Id = candidate.Id,
                DisplayName = candidate.DisplayName,
                Headline = candidate.Headline,
                PrimarySkill = candidate.PrimarySkill,
                SkillSummary = candidate.SkillSummary,
                ReadinessScore = candidate.ReadinessScore,
                VerificationStatus = candidate.VerificationStatus,
                EmploymentStatus = candidate.EmploymentStatus,
                HiredAt = candidate.HiredAt,
                LastSyncedAt = candidate.LastSyncedAt,
                IsShortlisted = shortlist != null,
                ShortlistedAt = shortlist?.ShortlistedAt,
                ShortlistedBy = shortlist?.RecruiterName ?? string.Empty,
                Invites = invites,
                Notes = notes,
                AccessAudit = accessAudit
            };
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Creates invite for CandidateVerificationService.
    /// </summary>
    public async Task<CandidateInviteDto?> CreateInviteAsync(
        Guid candidateId,
        Guid recruiterOrganizationId,
        CreateCandidateInviteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CandidateVerificationService), nameof(CreateInviteAsync));
        try
        {
            var candidate = await _context.CandidatePassportSnapshots
                .FirstOrDefaultAsync(x => x.Id == candidateId, cancellationToken);

            if (candidate == null)
            {
                return null;
            }

            if (!await CanAccessAsync(candidateId, recruiterOrganizationId, cancellationToken)) return null;
            var organization = await _context.RecruiterOrganizations.SingleOrDefaultAsync(x => x.Id == recruiterOrganizationId && x.IsVerified, cancellationToken);
            if (organization is null) return null;

            var verificationCode = $"AXH-{CreateToken(4)}".ToUpperInvariant();
            var accessToken = CreateToken(24);
            var invite = new CandidateVerificationInvite
            {
                CandidatePassportSnapshot = candidate,
                RecruiterOrganization = organization,
                Status = "Invited",
                VerificationCode = verificationCode,
                AccessToken = accessToken,
                VerificationUrl = BuildVerificationUrl(verificationCode),
                InvitedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(Math.Clamp(request.ExpiresInDays, 1, 60))
            };

            _context.CandidateVerificationInvites.Add(invite);
            AddAudit(candidate.Id, recruiterOrganizationId, "InviteCreated", organization.Name, organization.ContactEmail, organization.Name);
            await _context.SaveChangesAsync(cancellationToken);

            return new CandidateInviteDto
            {
                Id = invite.Id,
                RecruiterOrganization = organization.Name,
                ContactEmail = organization.ContactEmail,
                Status = invite.Status,
                InvitedAt = invite.InvitedAt,
                ExpiresAt = invite.ExpiresAt,
                VerificationCode = invite.VerificationCode,
                VerificationUrl = invite.VerificationUrl,
                AccessedAt = invite.AccessedAt
            };
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Adds note for CandidateVerificationService.
    /// </summary>
    public async Task<CandidateNoteDto?> AddNoteAsync(
        Guid candidateId,
        Guid recruiterOrganizationId,
        SaveCandidateNoteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CandidateVerificationService), nameof(AddNoteAsync));
        try
        {
            var exists = await _context.CandidatePassportSnapshots
                .AnyAsync(x => x.Id == candidateId, cancellationToken);

            if (!await CanAccessAsync(candidateId, recruiterOrganizationId, cancellationToken)) return null;
            var organization = await _context.RecruiterOrganizations.SingleAsync(x => x.Id == recruiterOrganizationId, cancellationToken);

            if (!exists || string.IsNullOrWhiteSpace(request.NoteText))
            {
                return null;
            }

            var note = new CandidateRecruiterNote
            {
                CandidatePassportSnapshotId = candidateId,
                RecruiterOrganizationId = recruiterOrganizationId,
                RecruiterName = Clean(request.RecruiterName, "Recruiter"),
                RecruiterEmail = organization!.ContactEmail,
                OrganizationName = organization!.Name,
                NoteText = request.NoteText.Trim(),
                Visibility = Clean(request.Visibility, "RecruiterPrivate"),
                CreatedAt = DateTime.UtcNow
            };

            _context.CandidateRecruiterNotes.Add(note);
            AddAudit(candidateId, recruiterOrganizationId, "NoteAdded", note.RecruiterName, note.RecruiterEmail, note.OrganizationName);
            await _context.SaveChangesAsync(cancellationToken);

            return new CandidateNoteDto
            {
                Id = note.Id,
                RecruiterName = note.RecruiterName,
                RecruiterEmail = note.RecruiterEmail,
                OrganizationName = note.OrganizationName,
                NoteText = note.NoteText,
                Visibility = note.Visibility,
                CreatedAt = note.CreatedAt
            };
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Sets shortlist for CandidateVerificationService.
    /// </summary>
    public async Task<bool> SetShortlistAsync(
        Guid candidateId,
        Guid recruiterOrganizationId,
        ShortlistCandidateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CandidateVerificationService), nameof(SetShortlistAsync));
        try
        {
            var exists = await _context.CandidatePassportSnapshots
                .AnyAsync(x => x.Id == candidateId, cancellationToken);

            if (!exists)
            {
                return false;
            }

            if (!await CanAccessAsync(candidateId, recruiterOrganizationId, cancellationToken)) return false;
            var organization = await _context.RecruiterOrganizations.SingleAsync(x => x.Id == recruiterOrganizationId, cancellationToken);
            var recruiterEmail = organization.ContactEmail;
            var shortlist = await _context.CandidateShortlistEntries
                .FirstOrDefaultAsync(
                    x => x.CandidatePassportSnapshotId == candidateId && x.RecruiterOrganizationId == recruiterOrganizationId,
                    cancellationToken);

            if (request.IsShortlisted)
            {
                if (shortlist == null)
                {
                    shortlist = new CandidateShortlistEntry
                    {
                        CandidatePassportSnapshotId = candidateId,
                        RecruiterOrganizationId = recruiterOrganizationId,
                        RecruiterEmail = recruiterEmail
                    };
                    _context.CandidateShortlistEntries.Add(shortlist);
                }

                shortlist.RecruiterName = Clean(request.RecruiterName, "Recruiter");
                shortlist.OrganizationName = organization!.Name;
                shortlist.IsActive = true;
                shortlist.ShortlistedAt = DateTime.UtcNow;
                shortlist.RemovedAt = null;
                AddAudit(candidateId, recruiterOrganizationId, "Shortlisted", shortlist.RecruiterName, shortlist.RecruiterEmail, shortlist.OrganizationName);
            }
            else if (shortlist != null)
            {
                shortlist.IsActive = false;
                shortlist.RemovedAt = DateTime.UtcNow;
                AddAudit(candidateId, recruiterOrganizationId, "ShortlistRemoved", shortlist.RecruiterName, shortlist.RecruiterEmail, shortlist.OrganizationName);
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Verifies candidate access for CandidateVerificationService.
    /// </summary>
    public async Task<CandidateDetailDto?> VerifyCandidateAccessAsync(
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CandidateVerificationService), nameof(VerifyCandidateAccessAsync));
        try
        {
            var normalizedCode = verificationCode.Trim().ToUpperInvariant();
            var invite = await _context.CandidateVerificationInvites
                .Include(x => x.CandidatePassportSnapshot)
                .Include(x => x.RecruiterOrganization)
                .FirstOrDefaultAsync(x => x.VerificationCode == normalizedCode, cancellationToken);

            if (invite == null)
            {
                return null;
            }

            if (invite.ExpiresAt < DateTime.UtcNow)
            {
                invite.Status = "Expired";
                await _context.SaveChangesAsync(cancellationToken);
                return null;
            }

            if (!await CanAccessAsync(invite.CandidatePassportSnapshotId, invite.RecruiterOrganizationId, cancellationToken))
            {
                invite.Status = "Revoked";
                await _context.SaveChangesAsync(cancellationToken);
                return null;
            }

            invite.Status = "Viewed";
            invite.AccessedAt = DateTime.UtcNow;
            invite.AccessedByEmail = invite.RecruiterOrganization.ContactEmail;
            AddAudit(
                invite.CandidatePassportSnapshotId,
                invite.RecruiterOrganizationId,
                "VerificationViewed",
                invite.RecruiterOrganization.Name,
                invite.RecruiterOrganization.ContactEmail,
                invite.RecruiterOrganization.Name);

            await _context.SaveChangesAsync(cancellationToken);
            return await GetCandidateAsync(invite.CandidatePassportSnapshotId, invite.RecruiterOrganizationId, cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Performs the sync connected student snapshots operation for CandidateVerificationService.
    /// </summary>
    private async Task SyncConnectedStudentSnapshotsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var students = await _axiPlusContext.Students
                .AsNoTracking()
                .Include(x => x.Track)
                .Include(x => x.Batch)
                .Include(x => x.BillingAccount)
                .OrderBy(x => x.FullName)
                .ToListAsync(cancellationToken);

            if (students.Count == 0)
            {
                return;
            }

            var studentIds = students.Select(x => x.Id).Distinct().ToArray();
            var axiCoreUserIds = students
                .Select(x => EffectiveAxiCoreUserId(x))
                .Where(x => x != Guid.Empty)
                .Distinct()
                .ToArray();

            var existingSnapshots = await _context.CandidatePassportSnapshots
                .Where(x => axiCoreUserIds.Contains(x.AxiCoreUserId))
                .ToDictionaryAsync(x => x.AxiCoreUserId, cancellationToken);

            var moduleStats = await _axiPlusContext.StudentModules
                .AsNoTracking()
                .Where(x => studentIds.Contains(x.StudentId))
                .GroupBy(x => x.StudentId)
                .Select(x => new
                {
                    StudentId = x.Key,
                    Assigned = x.Count(),
                    Completed = x.Count(m => m.IsCompleted),
                    AverageProgress = x.Average(m => (double)m.ProgressPercentage)
                })
                .ToListAsync(cancellationToken);

            var lessonStats = await _axiPlusContext.StudentLessonProgresses
                .AsNoTracking()
                .Where(x => studentIds.Contains(x.StudentId))
                .GroupBy(x => x.StudentId)
                .Select(x => new
                {
                    StudentId = x.Key,
                    Total = x.Count(),
                    Completed = x.Count(p => p.IsCompleted)
                })
                .ToListAsync(cancellationToken);

            var forgeStats = await _axiForgeContext.CodingSubmissions
                .AsNoTracking()
                .Where(x => axiCoreUserIds.Contains(x.AccountId))
                .GroupBy(x => x.AccountId)
                .Select(x => new
                {
                    AxiCoreUserId = x.Key,
                    Submissions = x.Count(),
                    Accepted = x.Count(s =>
                        s.Status == "Accepted" ||
                        (s.TotalTests > 0 && s.PassedTests >= s.TotalTests)),
                    LastSubmittedAt = x.Max(s => (DateTime?)s.SubmittedAt)
                })
                .ToListAsync(cancellationToken);

            var forgeLanguages = await _axiForgeContext.CodingSubmissions
                .AsNoTracking()
                .Where(x => axiCoreUserIds.Contains(x.AccountId))
                .GroupBy(x => new { x.AccountId, x.Language })
                .Select(x => new
                {
                    x.Key.AccountId,
                    x.Key.Language,
                    Count = x.Count()
                })
                .ToListAsync(cancellationToken);

            var assessmentStats = await _axiForgeContext.AssessmentAttempts
                .AsNoTracking()
                .Where(x => axiCoreUserIds.Contains(x.AccountId))
                .GroupBy(x => x.AccountId)
                .Select(x => new
                {
                    AxiCoreUserId = x.Key,
                    Attempts = x.Count(),
                    AverageScore = x.Average(a => (double)a.Score),
                    LastAttemptAt = x.Max(a => (DateTime?)(a.SubmittedAt ?? a.StartedAt))
                })
                .ToListAsync(cancellationToken);

            var roadmapStats = await _axiForgeContext.StudentRoadmaps
                .AsNoTracking()
                .Where(x => axiCoreUserIds.Contains(x.AccountId))
                .GroupBy(x => x.AccountId)
                .Select(x => new
                {
                    AxiCoreUserId = x.Key,
                    Roadmaps = x.Count(),
                    AverageProgress = x.Average(r => (double)r.ProgressPercentage),
                    LastEnrolledAt = x.Max(r => (DateTime?)r.EnrolledAt)
                })
                .ToListAsync(cancellationToken);

            foreach (var student in students)
            {
                var axiCoreUserId = EffectiveAxiCoreUserId(student);
                if (axiCoreUserId == Guid.Empty)
                {
                    continue;
                }

                if (!existingSnapshots.TryGetValue(axiCoreUserId, out var snapshot))
                {
                    snapshot = new CandidatePassportSnapshot
                    {
                        AxiCoreUserId = axiCoreUserId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.CandidatePassportSnapshots.Add(snapshot);
                    existingSnapshots[axiCoreUserId] = snapshot;
                }

                var module = moduleStats.FirstOrDefault(x => x.StudentId == student.Id);
                var lesson = lessonStats.FirstOrDefault(x => x.StudentId == student.Id);
                var forge = forgeStats.FirstOrDefault(x => x.AxiCoreUserId == axiCoreUserId);
                var assessment = assessmentStats.FirstOrDefault(x => x.AxiCoreUserId == axiCoreUserId);
                var roadmap = roadmapStats.FirstOrDefault(x => x.AxiCoreUserId == axiCoreUserId);
                var topLanguage = forgeLanguages
                    .Where(x => x.AccountId == axiCoreUserId)
                    .OrderByDescending(x => x.Count)
                    .Select(x => x.Language)
                    .FirstOrDefault();

                ApplyConnectedStudentSnapshot(
                    snapshot,
                    student,
                    module?.Assigned ?? 0,
                    module?.Completed ?? 0,
                    module?.AverageProgress ?? 0,
                    lesson?.Total ?? 0,
                    lesson?.Completed ?? 0,
                    forge?.Submissions ?? 0,
                    forge?.Accepted ?? 0,
                    forge?.LastSubmittedAt,
                    assessment?.Attempts ?? 0,
                    assessment?.AverageScore ?? 0,
                    assessment?.LastAttemptAt,
                    roadmap?.Roadmaps ?? 0,
                    roadmap?.AverageProgress ?? 0,
                    roadmap?.LastEnrolledAt,
                    topLanguage);
            }

            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "AxiHire could not sync all AxiPlus/AxiForge students into recruiter snapshots. Existing AxiHire snapshots will still be returned.");
        }
    }

    /// <summary>
    /// Applies connected student snapshot for CandidateVerificationService.
    /// </summary>
    private static void ApplyConnectedStudentSnapshot(
        CandidatePassportSnapshot snapshot,
        AxiPlus.Domain.Entities.Student student,
        int assignedModules,
        int completedModules,
        double averageModuleProgress,
        int lessons,
        int completedLessons,
        int codingSubmissions,
        int acceptedSubmissions,
        DateTime? lastCodingAt,
        int assessmentAttempts,
        double averageAssessmentScore,
        DateTime? lastAssessmentAt,
        int roadmaps,
        double averageRoadmapProgress,
        DateTime? lastRoadmapAt,
        string? topLanguage)
    {
        var trackName = student.Track?.Name ?? string.Empty;
        var trackLevel = student.Track?.Level ?? string.Empty;
        var batchName = student.Batch?.Name ?? string.Empty;
        var completionPercent = assignedModules == 0
            ? completedLessons > 0 && lessons > 0 ? completedLessons * 100 / lessons : 0
            : (int)Math.Round(averageModuleProgress);
        var codingPercent = codingSubmissions == 0
            ? 0
            : (int)Math.Round(acceptedSubmissions * 100m / codingSubmissions);
        var assessmentPercent = assessmentAttempts == 0
            ? 0
            : (int)Math.Round(averageAssessmentScore);

        snapshot.DisplayName = FirstNonEmpty(student.FullName, snapshot.DisplayName, NameFromEmail(student.Email), "AxiPlus Student");
        snapshot.EmailAddress = FirstNonEmpty(student.Email, snapshot.EmailAddress);
        snapshot.MobileNumber = FirstNonEmpty(student.PhoneNumber, snapshot.MobileNumber);
        snapshot.Gender = FirstNonEmpty(student.Gender, snapshot.Gender);
        snapshot.CurrentAddress = FirstNonEmpty(student.Address, snapshot.CurrentAddress);
        snapshot.CollegeOrUniversity = FirstNonEmpty(student.CollegeName, snapshot.CollegeOrUniversity);
        snapshot.CurrentQualification = FirstNonEmpty(trackName, snapshot.CurrentQualification);
        snapshot.HighestQualification = FirstNonEmpty(trackName, snapshot.HighestQualification);
        snapshot.CurrentStatus = "AxiPlus Student";
        snapshot.DesiredJobRole = FirstNonEmpty(snapshot.DesiredJobRole, InferDesiredRole(trackName, topLanguage));
        snapshot.PrimarySkill = FirstNonEmpty(
            topLanguage,
            ExtractFirstTechnology(snapshot.PreferredTechnologyStack),
            trackName,
            snapshot.PrimarySkill,
            "Learning Profile");
        snapshot.PreferredTechnologyStack = FirstNonEmpty(
            snapshot.PreferredTechnologyStack,
            BuildTechnologyStack(topLanguage, trackName));
        snapshot.PreferredLocation = FirstNonEmpty(snapshot.PreferredLocation, student.Address);
        snapshot.WorkPreference = FirstNonEmpty(snapshot.WorkPreference, "Open to Remote/Hybrid");
        snapshot.SkillSummary = BuildSkillSummary(
            trackName,
            batchName,
            assignedModules,
            completedModules,
            completionPercent,
            codingSubmissions,
            acceptedSubmissions,
            assessmentAttempts,
            roadmaps);
        snapshot.Headline = BuildHeadline(
            trackName,
            trackLevel,
            batchName,
            codingSubmissions,
            assessmentAttempts);
        snapshot.ReadinessScore = CalculateConnectedReadiness(
            completionPercent,
            codingPercent,
            assessmentPercent,
            averageRoadmapProgress,
            snapshot);
        snapshot.VerificationStatus = snapshot.VerificationStatus.Contains("Verified", StringComparison.OrdinalIgnoreCase)
            ? snapshot.VerificationStatus
            : "Platform Synced";
        snapshot.PersonalIdentityStatus = FirstNonEmpty(snapshot.PersonalIdentityStatus, "Self-Declared");
        snapshot.VerifiedIdentityStatus = snapshot.VerifiedIdentityStatus.Contains("Verified", StringComparison.OrdinalIgnoreCase)
            ? snapshot.VerifiedIdentityStatus
            : "Platform Synced";
        snapshot.DynamicProfessionalStatus = "AxiPlus/AxiForge Synced";
        snapshot.UpdatedAt = DateTime.UtcNow;
        snapshot.LastSyncedAt = LatestDate(
            DateTime.UtcNow,
            student.UpdatedAt,
            student.CreatedAt,
            lastCodingAt,
            lastAssessmentAt,
            lastRoadmapAt);
    }

    /// <summary>
    /// Performs the effective axi core user id operation for CandidateVerificationService.
    /// </summary>
    private static Guid EffectiveAxiCoreUserId(AxiPlus.Domain.Entities.Student student) =>
        student.UserId == Guid.Empty ? student.Id : student.UserId;

    /// <summary>
    /// Calculates connected readiness for CandidateVerificationService.
    /// </summary>
    private static int CalculateConnectedReadiness(
        int completionPercent,
        int codingPercent,
        int assessmentPercent,
        double averageRoadmapProgress,
        CandidatePassportSnapshot snapshot)
    {
        var score = 28;
        score += (int)Math.Round(completionPercent * 0.24);
        score += (int)Math.Round(codingPercent * 0.22);
        score += (int)Math.Round(assessmentPercent * 0.18);
        score += (int)Math.Round(averageRoadmapProgress * 0.12);
        score += string.IsNullOrWhiteSpace(snapshot.EmailAddress) ? 0 : 4;
        score += string.IsNullOrWhiteSpace(snapshot.MobileNumber) ? 0 : 3;
        score += string.IsNullOrWhiteSpace(snapshot.CollegeOrUniversity) ? 0 : 3;
        score += string.IsNullOrWhiteSpace(snapshot.PreferredTechnologyStack) ? 0 : 4;
        return Math.Clamp(score, 20, 95);
    }

    /// <summary>
    /// Builds headline for CandidateVerificationService.
    /// </summary>
    private static string BuildHeadline(
        string trackName,
        string trackLevel,
        string batchName,
        int codingSubmissions,
        int assessmentAttempts)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(trackName))
        {
            parts.Add(string.IsNullOrWhiteSpace(trackLevel) ? trackName : $"{trackName} ({trackLevel})");
        }

        if (!string.IsNullOrWhiteSpace(batchName))
        {
            parts.Add(batchName);
        }

        if (codingSubmissions > 0)
        {
            parts.Add($"{codingSubmissions} coding submissions");
        }

        if (assessmentAttempts > 0)
        {
            parts.Add($"{assessmentAttempts} assessments");
        }

        return parts.Count == 0
            ? "AxiPlus learner profile synced for recruiter review"
            : string.Join(" - ", parts);
    }

    /// <summary>
    /// Builds skill summary for CandidateVerificationService.
    /// </summary>
    private static string BuildSkillSummary(
        string trackName,
        string batchName,
        int assignedModules,
        int completedModules,
        int completionPercent,
        int codingSubmissions,
        int acceptedSubmissions,
        int assessmentAttempts,
        int roadmaps)
    {
        var source = string.IsNullOrWhiteSpace(trackName)
            ? "AxiPlus"
            : $"AxiPlus {trackName}";
        var batch = string.IsNullOrWhiteSpace(batchName) ? string.Empty : $" in {batchName}";

        return $"{source}{batch}: {completedModules}/{assignedModules} modules completed ({completionPercent}%). " +
            $"AxiForge: {acceptedSubmissions}/{codingSubmissions} accepted coding submissions, " +
            $"{assessmentAttempts} assessments, {roadmaps} roadmaps.";
    }

    /// <summary>
    /// Performs the infer desired role operation for CandidateVerificationService.
    /// </summary>
    private static string InferDesiredRole(string trackName, string? topLanguage)
    {
        if (!string.IsNullOrWhiteSpace(trackName) &&
            trackName.Contains("full", StringComparison.OrdinalIgnoreCase))
        {
            return "Full Stack Developer";
        }

        if (!string.IsNullOrWhiteSpace(topLanguage))
        {
            return $"{topLanguage} Developer";
        }

        return "Software Developer";
    }

    /// <summary>
    /// Builds technology stack for CandidateVerificationService.
    /// </summary>
    private static string BuildTechnologyStack(string? topLanguage, string trackName)
    {
        var technologies = new List<string>();
        if (!string.IsNullOrWhiteSpace(topLanguage))
        {
            technologies.Add(topLanguage);
        }

        if (!string.IsNullOrWhiteSpace(trackName))
        {
            technologies.Add(trackName);
        }

        return technologies.Count == 0
            ? string.Empty
            : string.Join(", ", technologies.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Performs the extract first technology operation for CandidateVerificationService.
    /// </summary>
    private static string ExtractFirstTechnology(string value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Split(
                    new[] { ',', ';', '/', '|', '\n', '\r' },
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault() ?? string.Empty;

    /// <summary>
    /// Performs the name from email operation for CandidateVerificationService.
    /// </summary>
    private static string NameFromEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return string.Empty;
        }

        return email.Split('@')[0]
            .Replace('.', ' ')
            .Replace('_', ' ')
            .Trim();
    }

    /// <summary>
    /// Performs the first non empty operation for CandidateVerificationService.
    /// </summary>
    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim() ?? string.Empty;

    /// <summary>
    /// Performs the latest date operation for CandidateVerificationService.
    /// </summary>
    private static DateTime LatestDate(params DateTime?[] values) =>
        values
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .DefaultIfEmpty(DateTime.UtcNow)
            .Max();

    /// <summary>
    /// Determines whether can access for CandidateVerificationService.
    /// </summary>
    private async Task<bool> CanAccessAsync(Guid candidateId, Guid organizationId, CancellationToken cancellationToken)
    {
        var organizationVerified = await _context.RecruiterOrganizations.AnyAsync(x => x.Id == organizationId && x.IsVerified, cancellationToken);
        if (!organizationVerified) return false;
        var candidate = await _context.CandidatePassportSnapshots.AsNoTracking().Where(x => x.Id == candidateId).Select(x => new { x.EmployerProfileSharingConsent }).SingleOrDefaultAsync(cancellationToken);
        if (candidate?.EmployerProfileSharingConsent != true) return false;
        var grant = await _context.CandidateSharingGrants.AsNoTracking().SingleOrDefaultAsync(x => x.CandidatePassportSnapshotId == candidateId && x.RecruiterOrganizationId == organizationId, cancellationToken);
        return CandidateSharingAccessPolicy.IsAllowed(candidate.EmployerProfileSharingConsent, grant, DateTime.UtcNow);
    }
    /// <summary>
    /// Adds audit for CandidateVerificationService.
    /// </summary>
    private void AddAudit(
        Guid candidateId,
        Guid recruiterOrganizationId,
        string action,
        string recruiterName,
        string recruiterEmail,
        string organizationName)
    {
        _context.CandidateAccessAuditEntries.Add(new CandidateAccessAuditEntry
        {
            CandidatePassportSnapshotId = candidateId,
            RecruiterOrganizationId = recruiterOrganizationId,
            RecruiterName = Clean(recruiterName, "Recruiter"),
            RecruiterEmail = CleanEmail(recruiterEmail),
            OrganizationName = Clean(organizationName, "Recruiter Organization"),
            Action = action,
            Summary = $"{action} by {Clean(recruiterName, "Recruiter")}",
            CreatedAt = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Builds verification url for CandidateVerificationService.
    /// </summary>
    private string BuildVerificationUrl(string verificationCode)
    {
        var baseUrl = _configuration["RecruiterAccess:BaseUrl"] ?? "http://localhost:5268";
        return $"{baseUrl.TrimEnd('/')}/verify/{Uri.EscapeDataString(verificationCode)}";
    }

    /// <summary>
    /// Performs the clean operation for CandidateVerificationService.
    /// </summary>
    private static string Clean(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value)
            ? fallback
            : value.Trim();
    }

    /// <summary>
    /// Performs the clean email operation for CandidateVerificationService.
    /// </summary>
    private static string CleanEmail(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "recruiter@axionora.local"
            : value.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Creates token for CandidateVerificationService.
    /// </summary>
    private static string CreateToken(int byteCount)
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(byteCount)).ToLowerInvariant();
    }

    /// <summary>
    /// Performs the max date operation for CandidateVerificationService.
    /// </summary>
    private static DateTime? MaxDate(DateTime first, DateTime? second, DateTime? third)
    {
        var max = first;
        if (second.HasValue && second.Value > max)
        {
            max = second.Value;
        }

        if (third.HasValue && third.Value > max)
        {
            max = third.Value;
        }

        return max;
    }
}
