using System.Security.Claims;
using AxiHire.Application.Interfaces;
using AxiHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiHire.API.Services;

public static class CalendarEndpoints
{
    public static void MapInterviewCalendar(this WebApplication app)
    {
        app.MapPost("/api/applications/{applicationId:guid}/interview/google-calendar", async (
            Guid applicationId, ClaimsPrincipal user, AxiHireDbContext db,
            ICandidateVerificationService candidates, GoogleInterviewCalendar calendar, CancellationToken ct) =>
        {
            if (!Guid.TryParse(user.FindFirstValue("organization_id"), out var organizationId)) return Results.Forbid();
            var interview = await db.JobInterviews.Include(x => x.JobApplication).ThenInclude(x => x.JobPosting)
                .SingleOrDefaultAsync(x => x.JobApplicationId == applicationId &&
                    x.JobApplication.JobPosting.RecruiterOrganizationId == organizationId, ct);
            if (interview is null) return Results.NotFound();
            if (!interview.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) &&
                await candidates.GetCandidateAsync(interview.JobApplication.CandidatePassportSnapshotId, organizationId, ct) is null)
                return Results.NotFound();
            if (!calendar.IsConfigured(organizationId))
                return Results.Json(new { message = "Ask an administrator to configure your organization's Google interview calendar." }, statusCode: 503);
            try { await calendar.SyncAsync(organizationId, interview, ct); }
            catch (HttpRequestException) { return Results.Json(new { message = "The interview is saved, but Google sync failed. Retry sync." }, statusCode: 502); }
            return Results.Ok(new { message = "Google Calendar updated. AxiHire remains the source of the interview schedule." });
        }).RequireAuthorization(policy => policy.RequireRole("Employer"));
    }
}
