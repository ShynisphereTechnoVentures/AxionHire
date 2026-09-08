using AxiHire.Application.DTOs;
using AxiHire.Domain.Entities;
using AxiHire.Domain.Policies;
using AxiHire.Infrastructure.Data;
using AxiHire.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AxiCore.Priority0.Tests;

public sealed class AxiHireHiringWorkflowTests
{
    [Fact]
    public void Policy_blocks_skipping_required_hiring_stages()
    {
        Assert.True(HiringWorkflowPolicy.CanTransition("Applied", "Shortlisted"));
        Assert.True(HiringWorkflowPolicy.CanTransition("InterviewCompleted", "Selected"));
        Assert.False(HiringWorkflowPolicy.CanTransition("Applied", "Hired"));
        Assert.False(HiringWorkflowPolicy.CanTransition("Selected", "Hired"));
    }

    [Fact]
    public async Task Accepted_offer_marks_candidate_hired_and_closes_filled_job()
    {
        await using var context = CreateContext();
        var seeded = await SeedApplicationAsync(context, vacancyCount: 1);
        var service = new HiringWorkflowService(context);

        Assert.True((await service.UpdateApplicationStatusAsync(
            seeded.Organization.Id,
            seeded.Application.Id,
            "Recruiter",
            new UpdateApplicationStatusRequestDto { Status = HiringWorkflowPolicy.Shortlisted },
            default)).Succeeded);

        var shortlist = await context.CandidateShortlistEntries.SingleAsync();
        Assert.True(shortlist.IsActive);
        Assert.Equal(seeded.Candidate.Id, shortlist.CandidatePassportSnapshotId);
        Assert.Equal(seeded.Organization.Id, shortlist.RecruiterOrganizationId);

        Assert.True((await service.ScheduleInterviewAsync(
            seeded.Organization.Id,
            seeded.Application.Id,
            "Recruiter",
            new ScheduleInterviewRequestDto
            {
                ScheduledAt = DateTime.UtcNow.AddDays(1),
                DurationMinutes = 60,
                Mode = "Online",
                LocationOrMeetingLink = "https://meeting.example/interview"
            },
            default)).Succeeded);

        Assert.True((await service.UpdateInterviewAsync(
            seeded.Application.Id,
            seeded.Organization.Id,
            null,
            "Employer",
            "Recruiter",
            new UpdateInterviewStatusRequestDto { Status = "Completed", Feedback = "Strong technical discussion." },
            default)).Succeeded);

        Assert.True((await service.UpdateApplicationStatusAsync(
            seeded.Organization.Id,
            seeded.Application.Id,
            "Recruiter",
            new UpdateApplicationStatusRequestDto { Status = HiringWorkflowPolicy.Selected },
            default)).Succeeded);

        Assert.True((await service.ReleaseOfferAsync(
            seeded.Organization.Id,
            seeded.Application.Id,
            "Recruiter",
            new ReleaseOfferRequestDto
            {
                SalaryDetails = "INR 6 LPA",
                JoiningDate = DateTime.UtcNow.AddDays(14),
                Terms = "Standard terms"
            },
            default)).Succeeded);

        Assert.True((await service.RespondToOfferAsync(
            seeded.Candidate.Id,
            seeded.Application.Id,
            "Candidate",
            new UpdateOfferStatusRequestDto { Status = "Accepted" },
            default)).Succeeded);

        var hired = await service.UpdateApplicationStatusAsync(
            seeded.Organization.Id,
            seeded.Application.Id,
            "Recruiter",
            new UpdateApplicationStatusRequestDto { Status = HiringWorkflowPolicy.Hired },
            default);

        Assert.True(hired.Succeeded);
        Assert.Equal(HiringWorkflowPolicy.HiredCandidate, seeded.Candidate.EmploymentStatus);
        Assert.Equal(HiringWorkflowPolicy.ClosedJob, seeded.Job.Status);
        Assert.Equal("AllVacanciesFilled", seeded.Job.CloseReasonCode);
        Assert.NotNull(seeded.Candidate.HiredAt);
    }

    [Fact]
    public async Task Rejection_requires_a_reason_and_candidate_feedback()
    {
        await using var context = CreateContext();
        var seeded = await SeedApplicationAsync(context, vacancyCount: 2);
        var service = new HiringWorkflowService(context);

        var invalid = await service.UpdateApplicationStatusAsync(
            seeded.Organization.Id,
            seeded.Application.Id,
            "Recruiter",
            new UpdateApplicationStatusRequestDto { Status = HiringWorkflowPolicy.Rejected },
            default);

        Assert.False(invalid.Succeeded);
        Assert.Equal("Validation", invalid.ErrorCode);

        var valid = await service.UpdateApplicationStatusAsync(
            seeded.Organization.Id,
            seeded.Application.Id,
            "Recruiter",
            new UpdateApplicationStatusRequestDto
            {
                Status = HiringWorkflowPolicy.Rejected,
                ReasonCode = "SkillsMismatch",
                Feedback = "Build one more production API project and reapply."
            },
            default);

        Assert.True(valid.Succeeded);
        Assert.Equal(HiringWorkflowPolicy.Rejected, valid.Value!.Status);
        Assert.Equal("SkillsMismatch", valid.Value.StatusHistory.Single().ReasonCode);
    }

    [Fact]
    public async Task Manual_close_with_other_requires_explanation()
    {
        await using var context = CreateContext();
        var seeded = await SeedApplicationAsync(context, vacancyCount: 2);
        var service = new HiringWorkflowService(context);

        var invalid = await service.CloseJobAsync(
            seeded.Organization.Id,
            seeded.Job.Id,
            new CloseJobPostingRequestDto { ReasonCode = "Other" },
            default);
        Assert.False(invalid.Succeeded);

        var valid = await service.CloseJobAsync(
            seeded.Organization.Id,
            seeded.Job.Id,
            new CloseJobPostingRequestDto { ReasonCode = "Other", OtherReason = "Client cancelled the project." },
            default);

        Assert.True(valid.Succeeded);
        Assert.Equal("Client cancelled the project.", valid.Value!.CloseReasonText);
    }

    private static AxiHireDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AxiHireDbContext>()
            .UseInMemoryDatabase($"AxiHireHiringWorkflow-{Guid.NewGuid():N}")
            .Options;
        return new AxiHireDbContext(options);
    }

    private static async Task<SeededWorkflow> SeedApplicationAsync(AxiHireDbContext context, int vacancyCount)
    {
        var organization = new RecruiterOrganization
        {
            Name = "Axionora Test Labs",
            ContactEmail = "recruiter@example.test",
            IsVerified = true
        };
        var candidate = new CandidatePassportSnapshot
        {
            AxiCoreUserId = Guid.NewGuid(),
            DisplayName = "Test Candidate",
            Headline = "Junior Developer",
            PrimarySkill = "C#",
            SkillSummary = "API development",
            EmailAddress = "candidate@example.test",
            EmploymentStatus = HiringWorkflowPolicy.OpenToWork,
            EmployerProfileSharingConsent = true
        };
        var job = new JobPosting
        {
            RecruiterOrganization = organization,
            RecruiterOrganizationId = organization.Id,
            Title = "Junior .NET Developer",
            RoleCategory = "Software Development",
            Description = "Build and test APIs.",
            VacancyCount = vacancyCount,
            Status = HiringWorkflowPolicy.OpenJob
        };
        var application = new JobApplication
        {
            JobPosting = job,
            JobPostingId = job.Id,
            CandidatePassportSnapshot = candidate,
            CandidatePassportSnapshotId = candidate.Id,
            Status = HiringWorkflowPolicy.Applied,
            MatchScore = 82,
            CoverNote = "Interested in the role."
        };

        context.AddRange(organization, candidate, job, application);
        await context.SaveChangesAsync();
        return new SeededWorkflow(organization, candidate, job, application);
    }

    private sealed record SeededWorkflow(
        RecruiterOrganization Organization,
        CandidatePassportSnapshot Candidate,
        JobPosting Job,
        JobApplication Application);
}
