using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Domain.Policies;
using AxiHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiHire.Infrastructure.Services;

/// <summary>
/// Coordinates job creation, application decisions, interviews, offers, hiring, and vacancy closure.
/// </summary>
public sealed class HiringWorkflowService : IHiringWorkflowService
{
    private readonly AxiHireDbContext _context;

    public HiringWorkflowService(AxiHireDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Returns every job owned by the recruiter organization, including closed posts and derived vacancy totals.
    /// </summary>
    public async Task<IReadOnlyList<JobPostingDto>> GetEmployerJobsAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var jobs = await _context.JobPostings
            .AsNoTracking()
            .Include(x => x.RecruiterOrganization)
            .Where(x => x.RecruiterOrganizationId == organizationId)
            .OrderByDescending(x => x.PostedAt)
            .ToListAsync(cancellationToken);

        var counts = await LoadJobCountsAsync(jobs.Select(x => x.Id), cancellationToken);
        return jobs.Select(job => ToJobDto(job, counts.GetValueOrDefault(job.Id))).ToList();
    }

    /// <summary>
    /// Creates an organization-owned job after validating required fields and vacancy limits.
    /// </summary>
    public async Task<HiringWorkflowResult<JobPostingDto>> CreateJobAsync(
        Guid organizationId,
        CreateJobPostingRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!await _context.RecruiterOrganizations.AnyAsync(x => x.Id == organizationId, cancellationToken))
        {
            return Failure<JobPostingDto>("NotFound", "Recruiter organization was not found.");
        }

        if (string.IsNullOrWhiteSpace(request.Title) ||
            string.IsNullOrWhiteSpace(request.RoleCategory) ||
            string.IsNullOrWhiteSpace(request.Description))
        {
            return Failure<JobPostingDto>("Validation", "Title, role category, and description are required.");
        }

        if (request.VacancyCount is < 1 or > 1000)
        {
            return Failure<JobPostingDto>("Validation", "Vacancy count must be between 1 and 1000.");
        }

        var organization = await _context.RecruiterOrganizations
            .SingleAsync(x => x.Id == organizationId, cancellationToken);
        var job = new JobPosting
        {
            RecruiterOrganizationId = organizationId,
            RecruiterOrganization = organization,
            Title = Clean(request.Title, 180),
            RoleCategory = Clean(request.RoleCategory, 120),
            Description = Clean(request.Description, 3000),
            RequiredSkills = Clean(request.RequiredSkills, 1200),
            TechnologyStack = Clean(request.TechnologyStack, 800),
            Location = Clean(request.Location, 160),
            WorkMode = Clean(request.WorkMode, 80, "On-site"),
            EmploymentType = Clean(request.EmploymentType, 80, "Full-time"),
            ExperienceLevel = Clean(request.ExperienceLevel, 120, "Open"),
            SalaryRange = Clean(request.SalaryRange, 120, "Not disclosed"),
            MinimumReadinessScore = Math.Clamp(request.MinimumReadinessScore, 0, 100),
            VacancyCount = request.VacancyCount,
            Status = HiringWorkflowPolicy.OpenJob,
            PostedAt = DateTime.UtcNow,
            ClosesAt = request.ClosesAt?.ToUniversalTime()
        };

        _context.JobPostings.Add(job);
        await _context.SaveChangesAsync(cancellationToken);
        return HiringWorkflowResult<JobPostingDto>.Success(ToJobDto(job, default), "Job posted successfully.");
    }

    /// <summary>
    /// Manually closes an organization-owned job and records a structured closure reason.
    /// </summary>
    public async Task<HiringWorkflowResult<JobPostingDto>> CloseJobAsync(
        Guid organizationId,
        Guid jobId,
        CloseJobPostingRequestDto request,
        CancellationToken cancellationToken)
    {
        var job = await _context.JobPostings
            .Include(x => x.RecruiterOrganization)
            .FirstOrDefaultAsync(x => x.Id == jobId && x.RecruiterOrganizationId == organizationId, cancellationToken);
        if (job == null)
        {
            return Failure<JobPostingDto>("NotFound", "Job post was not found.");
        }

        var reasonCode = CanonicalValue(HiringWorkflowPolicy.JobCloseReasons, request.ReasonCode);
        if (string.IsNullOrWhiteSpace(reasonCode) || reasonCode == "AllVacanciesFilled")
        {
            return Failure<JobPostingDto>("Validation", "Select a valid manual closure reason.");
        }

        if (reasonCode == "Other" && string.IsNullOrWhiteSpace(request.OtherReason))
        {
            return Failure<JobPostingDto>("Validation", "Enter the closure reason when Other is selected.");
        }

        job.Status = HiringWorkflowPolicy.ClosedJob;
        job.ClosedAt = DateTime.UtcNow;
        job.ClosesAt ??= job.ClosedAt;
        job.CloseReasonCode = reasonCode;
        job.CloseReasonText = reasonCode == "Other" ? Clean(request.OtherReason, 500) : string.Empty;
        await _context.SaveChangesAsync(cancellationToken);

        var counts = await LoadJobCountsAsync([job.Id], cancellationToken);
        return HiringWorkflowResult<JobPostingDto>.Success(ToJobDto(job, counts.GetValueOrDefault(job.Id)), "Job closed successfully.");
    }

    /// <summary>
    /// Returns the caller-scoped application pipeline with interview, offer, and history details.
    /// </summary>
    public async Task<IReadOnlyList<JobApplicationDto>> GetApplicationsAsync(
        Guid? organizationId,
        Guid? candidateId,
        Guid? jobId,
        string? status,
        CancellationToken cancellationToken)
    {
        var query = ApplicationQuery().AsNoTracking();
        if (organizationId.HasValue)
        {
            query = query.Where(x => x.JobPosting.RecruiterOrganizationId == organizationId.Value);
        }

        if (candidateId.HasValue)
        {
            query = query.Where(x => x.CandidatePassportSnapshotId == candidateId.Value);
        }

        if (jobId.HasValue)
        {
            query = query.Where(x => x.JobPostingId == jobId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var canonicalStatus = HiringWorkflowPolicy.Normalize(status);
            query = query.Where(x => x.Status == canonicalStatus);
        }

        return (await query.OrderByDescending(x => x.AppliedAt).ToListAsync(cancellationToken))
            .Select(ToApplicationDto)
            .ToList();
    }

    /// <summary>
    /// Moves an application through a valid employer-controlled lifecycle transition.
    /// </summary>
    public async Task<HiringWorkflowResult<JobApplicationDto>> UpdateApplicationStatusAsync(
        Guid organizationId,
        Guid applicationId,
        string actorName,
        UpdateApplicationStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var application = await LoadApplicationAsync(applicationId, organizationId, null, cancellationToken);
        if (application == null)
        {
            return Failure<JobApplicationDto>("NotFound", "Application was not found.");
        }

        var targetStatus = HiringWorkflowPolicy.Normalize(request.Status);
        if (!HiringWorkflowPolicy.CanTransition(application.Status, targetStatus))
        {
            return Failure<JobApplicationDto>("Conflict", $"Application cannot move from {application.Status} to {targetStatus}.");
        }

        if (targetStatus == HiringWorkflowPolicy.Rejected)
        {
            var validation = ValidateRejection(request);
            if (validation != null)
            {
                return Failure<JobApplicationDto>("Validation", validation);
            }
        }

        if (targetStatus == HiringWorkflowPolicy.InterviewScheduled && application.Interview == null)
        {
            return Failure<JobApplicationDto>("Conflict", "Schedule the interview before changing this status.");
        }

        if (targetStatus == HiringWorkflowPolicy.OfferReleased && application.OfferLetter == null)
        {
            return Failure<JobApplicationDto>("Conflict", "Release the offer letter before changing this status.");
        }

        if (targetStatus == HiringWorkflowPolicy.Hired && application.OfferLetter?.Status != "Accepted")
        {
            return Failure<JobApplicationDto>("Conflict", "The candidate must accept the released offer before being marked hired.");
        }

        SetApplicationStatus(application, targetStatus, "Employer", actorName, request.ReasonCode, request.OtherReason, request.Feedback);

        if (targetStatus == HiringWorkflowPolicy.Shortlisted)
        {
            await SynchronizeShortlistAsync(application, organizationId, actorName, cancellationToken);
        }

        if (targetStatus == HiringWorkflowPolicy.Hired)
        {
            MarkCandidateHired(application);
            await CloseJobWhenFilledAsync(application.JobPosting, application.Id, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return HiringWorkflowResult<JobApplicationDto>.Success(ToApplicationDto(application), $"Application updated to {targetStatus}.");
    }

    /// <summary>
    /// Creates or reschedules the interview for an organization-owned application.
    /// </summary>
    public async Task<HiringWorkflowResult<JobApplicationDto>> ScheduleInterviewAsync(
        Guid organizationId,
        Guid applicationId,
        string actorName,
        ScheduleInterviewRequestDto request,
        CancellationToken cancellationToken)
    {
        var application = await LoadApplicationAsync(applicationId, organizationId, null, cancellationToken);
        if (application == null)
        {
            return Failure<JobApplicationDto>("NotFound", "Application was not found.");
        }

        if (request.ScheduledAt.ToUniversalTime() < DateTime.UtcNow.AddMinutes(-5) || request.DurationMinutes is < 15 or > 480)
        {
            return Failure<JobApplicationDto>("Validation", "Choose a future interview time and a duration between 15 and 480 minutes.");
        }

        if (string.IsNullOrWhiteSpace(request.LocationOrMeetingLink))
        {
            return Failure<JobApplicationDto>("Validation", "Add an interview location or meeting link.");
        }

        if (application.Status is not (HiringWorkflowPolicy.UnderReview or HiringWorkflowPolicy.Shortlisted or HiringWorkflowPolicy.InterviewScheduled))
        {
            return Failure<JobApplicationDto>("Conflict", "Only reviewed or shortlisted applications can be scheduled for interview.");
        }

        if (application.Interview == null)
        {
            application.Interview = new JobInterview
            {
                JobApplicationId = application.Id,
                JobApplication = application
            };
            _context.JobInterviews.Add(application.Interview);
        }
        application.Interview.ScheduledAt = request.ScheduledAt.ToUniversalTime();
        application.Interview.DurationMinutes = request.DurationMinutes;
        application.Interview.Mode = Clean(request.Mode, 80, "Online");
        application.Interview.LocationOrMeetingLink = Clean(request.LocationOrMeetingLink, 1000);
        application.Interview.Status = "Scheduled";
        application.Interview.EmployerStatus = "Scheduled";
        application.Interview.CandidateStatus = "Pending";
        application.Interview.UpdatedAt = DateTime.UtcNow;

        if (application.Status != HiringWorkflowPolicy.InterviewScheduled)
        {
            SetApplicationStatus(application, HiringWorkflowPolicy.InterviewScheduled, "Employer", actorName, string.Empty, string.Empty, "Interview scheduled.");
        }

        await _context.SaveChangesAsync(cancellationToken);
        return HiringWorkflowResult<JobApplicationDto>.Success(ToApplicationDto(application), "Interview scheduled successfully.");
    }

    /// <summary>
    /// Updates the employer or candidate side of an interview and records role-specific feedback.
    /// </summary>
    public async Task<HiringWorkflowResult<JobApplicationDto>> UpdateInterviewAsync(
        Guid applicationId,
        Guid? organizationId,
        Guid? candidateId,
        string actorRole,
        string actorName,
        UpdateInterviewStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var application = await LoadApplicationAsync(applicationId, organizationId, candidateId, cancellationToken);
        if (application?.Interview == null)
        {
            return Failure<JobApplicationDto>("NotFound", "Scheduled interview was not found.");
        }

        var isEmployer = actorRole.Equals("Employer", StringComparison.OrdinalIgnoreCase);
        var allowed = isEmployer
            ? new[] { "Scheduled", "Completed", "Rescheduled", "Cancelled", "CandidateNoShow" }
            : new[] { "Accepted", "RescheduleRequested", "Attended", "Declined" };
        var status = CanonicalValue(allowed, request.Status);
        if (string.IsNullOrWhiteSpace(status))
        {
            return Failure<JobApplicationDto>("Validation", "Select a valid interview status.");
        }

        if (isEmployer)
        {
            application.Interview.EmployerStatus = status;
            application.Interview.EmployerFeedback = Clean(request.Feedback, 2000);
            application.Interview.Status = status;
            if (status == "Completed" && application.Status == HiringWorkflowPolicy.InterviewScheduled)
            {
                SetApplicationStatus(application, HiringWorkflowPolicy.InterviewCompleted, actorRole, actorName, string.Empty, string.Empty, request.Feedback);
            }
        }
        else
        {
            application.Interview.CandidateStatus = status;
            application.Interview.CandidateFeedback = Clean(request.Feedback, 2000);
        }

        application.Interview.UpdatedAt = DateTime.UtcNow;
        application.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return HiringWorkflowResult<JobApplicationDto>.Success(ToApplicationDto(application), "Interview update saved.");
    }

    /// <summary>
    /// Releases a persisted offer letter for a selected candidate and advances the application.
    /// </summary>
    public async Task<HiringWorkflowResult<JobApplicationDto>> ReleaseOfferAsync(
        Guid organizationId,
        Guid applicationId,
        string actorName,
        ReleaseOfferRequestDto request,
        CancellationToken cancellationToken)
    {
        var application = await LoadApplicationAsync(applicationId, organizationId, null, cancellationToken);
        if (application == null)
        {
            return Failure<JobApplicationDto>("NotFound", "Application was not found.");
        }

        if (application.Status != HiringWorkflowPolicy.Selected)
        {
            return Failure<JobApplicationDto>("Conflict", "Only a selected candidate can receive an offer letter.");
        }

        if (string.IsNullOrWhiteSpace(request.SalaryDetails) || request.JoiningDate.Date < DateTime.UtcNow.Date)
        {
            return Failure<JobApplicationDto>("Validation", "Salary details and a valid joining date are required.");
        }

        var offerNumber = $"AXH-{DateTime.UtcNow:yyyy}-{application.Id.ToString("N")[..8].ToUpperInvariant()}";
        var offerLetter = new OfferLetter
        {
            JobApplicationId = application.Id,
            JobApplication = application,
            OfferNumber = offerNumber,
            SalaryDetails = Clean(request.SalaryDetails, 240),
            JoiningDate = request.JoiningDate.ToUniversalTime(),
            Terms = Clean(request.Terms, 4000),
            Status = "Released",
            ReleasedAt = DateTime.UtcNow,
            LetterBody = BuildOfferLetter(application, offerNumber, request)
        };
        application.OfferLetter = offerLetter;
        _context.OfferLetters.Add(offerLetter);
        SetApplicationStatus(application, HiringWorkflowPolicy.OfferReleased, "Employer", actorName, string.Empty, string.Empty, "Offer letter released.");

        await _context.SaveChangesAsync(cancellationToken);
        return HiringWorkflowResult<JobApplicationDto>.Success(ToApplicationDto(application), "Offer letter released.");
    }

    /// <summary>
    /// Records the candidate response to a released offer without allowing cross-candidate access.
    /// </summary>
    public async Task<HiringWorkflowResult<JobApplicationDto>> RespondToOfferAsync(
        Guid candidateId,
        Guid applicationId,
        string actorName,
        UpdateOfferStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var application = await LoadApplicationAsync(applicationId, null, candidateId, cancellationToken);
        if (application?.OfferLetter == null)
        {
            return Failure<JobApplicationDto>("NotFound", "Released offer was not found.");
        }

        var status = CanonicalValue(["Accepted", "Declined"], request.Status);
        if (string.IsNullOrWhiteSpace(status))
        {
            return Failure<JobApplicationDto>("Validation", "Offer response must be Accepted or Declined.");
        }

        application.OfferLetter.Status = status;
        application.OfferLetter.CandidateRespondedAt = DateTime.UtcNow;
        application.UpdatedAt = DateTime.UtcNow;

        if (status == "Declined")
        {
            SetApplicationStatus(application, HiringWorkflowPolicy.Withdrawn, "Student", actorName, "OfferDeclined", string.Empty, "Candidate declined the offer.");
        }

        await _context.SaveChangesAsync(cancellationToken);
        return HiringWorkflowResult<JobApplicationDto>.Success(ToApplicationDto(application), $"Offer {status.ToLowerInvariant()}.");
    }

    /// <summary>
    /// Keeps the reusable organization shortlist aligned with an application shortlist decision.
    /// </summary>
    private async Task SynchronizeShortlistAsync(
        JobApplication application,
        Guid organizationId,
        string actorName,
        CancellationToken cancellationToken)
    {
        var shortlist = await _context.CandidateShortlistEntries.FirstOrDefaultAsync(
            x => x.CandidatePassportSnapshotId == application.CandidatePassportSnapshotId &&
                 x.RecruiterOrganizationId == organizationId,
            cancellationToken);
        var organization = application.JobPosting.RecruiterOrganization;
        var now = DateTime.UtcNow;

        if (shortlist == null)
        {
            shortlist = new CandidateShortlistEntry
            {
                CandidatePassportSnapshotId = application.CandidatePassportSnapshotId,
                CandidatePassportSnapshot = application.CandidatePassportSnapshot,
                RecruiterOrganizationId = organizationId,
                RecruiterOrganization = organization
            };
            _context.CandidateShortlistEntries.Add(shortlist);
        }

        shortlist.RecruiterName = Clean(actorName, 160, "Recruiter");
        shortlist.RecruiterEmail = Clean(organization.ContactEmail, 240);
        shortlist.OrganizationName = Clean(organization.Name, 180);
        shortlist.IsActive = true;
        shortlist.ShortlistedAt = now;
        shortlist.RemovedAt = null;
    }

    private IQueryable<JobApplication> ApplicationQuery() =>
        _context.JobApplications
            .Include(x => x.JobPosting)
            .ThenInclude(x => x.RecruiterOrganization)
            .Include(x => x.CandidatePassportSnapshot)
            .Include(x => x.Interview)
            .Include(x => x.OfferLetter)
            .Include(x => x.StatusHistory);

    private Task<JobApplication?> LoadApplicationAsync(
        Guid applicationId,
        Guid? organizationId,
        Guid? candidateId,
        CancellationToken cancellationToken)
    {
        var query = ApplicationQuery().Where(x => x.Id == applicationId);
        if (organizationId.HasValue)
        {
            query = query.Where(x => x.JobPosting.RecruiterOrganizationId == organizationId.Value);
        }

        if (candidateId.HasValue)
        {
            query = query.Where(x => x.CandidatePassportSnapshotId == candidateId.Value);
        }

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    private async Task CloseJobWhenFilledAsync(JobPosting job, Guid currentApplicationId, CancellationToken cancellationToken)
    {
        var otherHires = await _context.JobApplications.CountAsync(
            x => x.JobPostingId == job.Id && x.Id != currentApplicationId && x.Status == HiringWorkflowPolicy.Hired,
            cancellationToken);
        if (otherHires + 1 < job.VacancyCount)
        {
            return;
        }

        job.Status = HiringWorkflowPolicy.ClosedJob;
        job.ClosedAt = DateTime.UtcNow;
        job.ClosesAt = job.ClosedAt;
        job.CloseReasonCode = "AllVacanciesFilled";
        job.CloseReasonText = "All advertised vacancies were filled.";
    }

    private static void MarkCandidateHired(JobApplication application)
    {
        var candidate = application.CandidatePassportSnapshot;
        candidate.EmploymentStatus = HiringWorkflowPolicy.HiredCandidate;
        candidate.HiredAt = DateTime.UtcNow;
        candidate.HiredThroughJobApplicationId = application.Id;
        candidate.CurrentCompany = application.JobPosting.RecruiterOrganization.Name;
        candidate.JobTitle = application.JobPosting.Title;
        candidate.UpdatedAt = DateTime.UtcNow;
    }

    private void SetApplicationStatus(
        JobApplication application,
        string targetStatus,
        string actorRole,
        string actorName,
        string reasonCode,
        string reasonText,
        string feedback)
    {
        var fromStatus = application.Status;
        application.Status = targetStatus;
        application.UpdatedAt = DateTime.UtcNow;
        var history = NewHistory(application, fromStatus, targetStatus, actorRole, actorName, reasonCode, reasonText, feedback);
        application.StatusHistory.Add(history);
        _context.JobApplicationStatusHistory.Add(history);
    }

    private static JobApplicationStatusHistory NewHistory(
        JobApplication application,
        string fromStatus,
        string toStatus,
        string actorRole,
        string actorName,
        string reasonCode,
        string reasonText,
        string feedback) => new()
        {
            JobApplicationId = application.Id,
            JobApplication = application,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ChangedByRole = Clean(actorRole, 40),
            ChangedByName = Clean(actorName, 160, actorRole),
            ReasonCode = Clean(reasonCode, 80),
            ReasonText = Clean(reasonText, 500),
            Feedback = Clean(feedback, 2000),
            CreatedAt = DateTime.UtcNow
        };

    private static string? ValidateRejection(UpdateApplicationStatusRequestDto request)
    {
        var reason = CanonicalValue(HiringWorkflowPolicy.RejectionReasons, request.ReasonCode);
        if (string.IsNullOrWhiteSpace(reason))
        {
            return "Select a rejection reason.";
        }

        if (reason == "Other" && string.IsNullOrWhiteSpace(request.OtherReason))
        {
            return "Enter the rejection reason when Other is selected.";
        }

        return string.IsNullOrWhiteSpace(request.Feedback) ? "Add candidate-facing rejection feedback." : null;
    }

    private static string BuildOfferLetter(JobApplication application, string offerNumber, ReleaseOfferRequestDto request) =>
        $"Offer reference: {offerNumber}\n\nDear {application.CandidatePassportSnapshot.DisplayName},\n\n" +
        $"We are pleased to offer you the position of {application.JobPosting.Title} at {application.JobPosting.RecruiterOrganization.Name}.\n" +
        $"Compensation: {Clean(request.SalaryDetails, 240)}\nJoining date: {request.JoiningDate:dd MMM yyyy}\n" +
        $"Work location: {application.JobPosting.Location} ({application.JobPosting.WorkMode})\n\n" +
        $"Terms: {Clean(request.Terms, 4000, "Standard organization employment terms apply.")}\n\n" +
        "Please review and record your acceptance or rejection through AxiHire.";

    private async Task<Dictionary<Guid, JobCounts>> LoadJobCountsAsync(IEnumerable<Guid> jobIds, CancellationToken cancellationToken)
    {
        var ids = jobIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<Guid, JobCounts>();
        }

        return await _context.JobApplications
            .AsNoTracking()
            .Where(x => ids.Contains(x.JobPostingId))
            .GroupBy(x => x.JobPostingId)
            .Select(group => new JobCounts(group.Key, group.Count(), group.Count(x => x.Status == HiringWorkflowPolicy.Hired)))
            .ToDictionaryAsync(x => x.JobId, cancellationToken);
    }

    private static JobPostingDto ToJobDto(JobPosting job, JobCounts counts) => new()
    {
        Id = job.Id,
        OrganizationId = job.RecruiterOrganizationId,
        OrganizationName = job.RecruiterOrganization.Name,
        Title = job.Title,
        RoleCategory = job.RoleCategory,
        Description = job.Description,
        RequiredSkills = job.RequiredSkills,
        TechnologyStack = job.TechnologyStack,
        Location = job.Location,
        WorkMode = job.WorkMode,
        EmploymentType = job.EmploymentType,
        ExperienceLevel = job.ExperienceLevel,
        SalaryRange = job.SalaryRange,
        MinimumReadinessScore = job.MinimumReadinessScore,
        VacancyCount = job.VacancyCount,
        FilledVacancies = counts.Hired,
        Status = job.Status,
        PostedAt = job.PostedAt,
        ClosesAt = job.ClosesAt,
        ClosedAt = job.ClosedAt,
        CloseReasonCode = job.CloseReasonCode,
        CloseReasonText = job.CloseReasonText,
        ApplicationCount = counts.Applications
    };

    private static JobApplicationDto ToApplicationDto(JobApplication application) => new()
    {
        Id = application.Id,
        JobId = application.JobPostingId,
        JobTitle = application.JobPosting.Title,
        OrganizationName = application.JobPosting.RecruiterOrganization.Name,
        CandidateId = application.CandidatePassportSnapshotId,
        CandidateName = application.CandidatePassportSnapshot.DisplayName,
        CandidateEmail = application.CandidatePassportSnapshot.EmailAddress,
        CandidatePrimarySkill = application.CandidatePassportSnapshot.PrimarySkill,
        CandidateReadinessScore = application.CandidatePassportSnapshot.ReadinessScore,
        CandidateEmploymentStatus = application.CandidatePassportSnapshot.EmploymentStatus,
        Status = application.Status,
        MatchScore = application.MatchScore,
        CoverNote = application.CoverNote,
        AppliedAt = application.AppliedAt,
        UpdatedAt = application.UpdatedAt,
        Interview = application.Interview == null ? null : new JobInterviewDto
        {
            Id = application.Interview.Id,
            ScheduledAt = application.Interview.ScheduledAt,
            DurationMinutes = application.Interview.DurationMinutes,
            Mode = application.Interview.Mode,
            LocationOrMeetingLink = application.Interview.LocationOrMeetingLink,
            Status = application.Interview.Status,
            EmployerStatus = application.Interview.EmployerStatus,
            CandidateStatus = application.Interview.CandidateStatus,
            EmployerFeedback = application.Interview.EmployerFeedback,
            CandidateFeedback = application.Interview.CandidateFeedback
        },
        OfferLetter = application.OfferLetter == null ? null : new OfferLetterDto
        {
            Id = application.OfferLetter.Id,
            OfferNumber = application.OfferLetter.OfferNumber,
            SalaryDetails = application.OfferLetter.SalaryDetails,
            JoiningDate = application.OfferLetter.JoiningDate,
            Terms = application.OfferLetter.Terms,
            LetterBody = application.OfferLetter.LetterBody,
            Status = application.OfferLetter.Status,
            ReleasedAt = application.OfferLetter.ReleasedAt,
            CandidateRespondedAt = application.OfferLetter.CandidateRespondedAt
        },
        StatusHistory = application.StatusHistory
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ApplicationStatusHistoryDto
            {
                FromStatus = x.FromStatus,
                ToStatus = x.ToStatus,
                ChangedByRole = x.ChangedByRole,
                ChangedByName = x.ChangedByName,
                ReasonCode = x.ReasonCode,
                ReasonText = x.ReasonText,
                Feedback = x.Feedback,
                CreatedAt = x.CreatedAt
            })
            .ToList()
    };

    private static HiringWorkflowResult<T> Failure<T>(string code, string message) =>
        HiringWorkflowResult<T>.Failure(code, message);

    private static string CanonicalValue(IEnumerable<string> options, string value) =>
        options.FirstOrDefault(x => x.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

    private static string Clean(string value, int maxLength, string fallback = "")
    {
        var cleaned = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength];
    }

    private readonly record struct JobCounts(Guid JobId, int Applications, int Hired);
}
