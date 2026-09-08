using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiHire.Infrastructure.Services;

public sealed class TalentPassportService(
    AxiHireDbContext context,
    IAxiPassportAnalyticsService analyticsService,
    IIntegrationEventService eventService) : ITalentPassportService
{
    private static readonly Dictionary<string, int> DefaultWeights = new(StringComparer.OrdinalIgnoreCase)
    {
        ["programming_fundamentals"] = 12,
        ["language_proficiency"] = 12,
        ["framework_knowledge"] = 12,
        ["database_skills"] = 10,
        ["api_development"] = 10,
        ["debugging"] = 10,
        ["technical_explanation"] = 8,
        ["reliability"] = 8,
        ["learning_speed"] = 10,
        ["documentation"] = 8
    };

    /// <summary>
    /// Adds evidence for TalentPassportService.
    /// </summary>
    public async Task<TalentEvidenceDto?> AddEvidenceAsync(Guid candidateId, SaveTalentEvidenceRequestDto request, CancellationToken cancellationToken = default)
    {
        var candidate = await context.CandidatePassportSnapshots.FirstOrDefaultAsync(x => x.Id == candidateId, cancellationToken);
        if (candidate is null) return null;
        if (string.IsNullOrWhiteSpace(request.Category) || string.IsNullOrWhiteSpace(request.CompetencyKey) || string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("Category, competency key, and title are required.");

        var record = new TalentEvidenceRecord
        {
            CandidatePassportSnapshotId = candidateId,
            Category = Clean(request.Category, 80),
            CompetencyKey = Clean(request.CompetencyKey, 120),
            Title = Clean(request.Title, 240),
            Detail = request.Detail.Trim(),
            EvidenceType = Clean(request.EvidenceType, 80),
            ConfidenceLevel = NormalizeConfidence(request.ConfidenceLevel),
            SourceProduct = Clean(request.SourceProduct, 80),
            Evaluator = Clean(request.Evaluator, 160),
            Score = request.Score.HasValue ? Math.Clamp(request.Score.Value, 0, 100) : null,
            ObservationCount = Math.Max(1, request.ObservationCount),
            DurationMinutes = Positive(request.DurationMinutes),
            AttemptCount = Positive(request.AttemptCount),
            HintsUsed = NonNegative(request.HintsUsed),
            IntegrityStatus = Clean(request.IntegrityStatus, 80),
            ArtifactUrl = Clean(request.ArtifactUrl, 1000),
            MetadataJson = string.IsNullOrWhiteSpace(request.MetadataJson) ? "{}" : request.MetadataJson,
            CandidateConsent = request.CandidateConsent,
            ObservedAt = request.ObservedAt ?? DateTime.UtcNow,
            ValidUntil = request.ValidUntil
        };
        context.TalentEvidenceRecords.Add(record);
        await context.SaveChangesAsync(cancellationToken);
        await eventService.EnqueuePassportRefreshAsync(candidate.AxiCoreUserId, "Talent evidence added", cancellationToken);
        return TalentPassportBuilder.ToDto(record);
    }

    /// <summary>
    /// Deletes evidence for TalentPassportService.
    /// </summary>
    public async Task<bool> DeleteEvidenceAsync(Guid candidateId, Guid evidenceId, CancellationToken cancellationToken = default)
    {
        var record = await context.TalentEvidenceRecords.FirstOrDefaultAsync(x => x.Id == evidenceId && x.CandidatePassportSnapshotId == candidateId, cancellationToken);
        if (record is null) return false;
        var userId = await context.CandidatePassportSnapshots.Where(x => x.Id == candidateId).Select(x => x.AxiCoreUserId).SingleAsync(cancellationToken);
        context.TalentEvidenceRecords.Remove(record);
        await context.SaveChangesAsync(cancellationToken);
        await eventService.EnqueuePassportRefreshAsync(userId, "Talent evidence removed", cancellationToken);
        return true;
    }

    /// <summary>
    /// Calculates role fit for TalentPassportService.
    /// </summary>
    public async Task<RoleFitDto?> CalculateRoleFitAsync(Guid jobId, RoleFitRequestDto request, CancellationToken cancellationToken = default)
    {
        var job = await context.JobPostings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == jobId, cancellationToken);
        var analytics = await analyticsService.GetByCandidateIdAsync(request.CandidateId, false, cancellationToken);
        if (job is null || analytics is null) return null;

        var cards = AllCards(analytics.TalentPassport).ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);
        var weights = request.Weights.Count == 0 ? DefaultWeights : request.Weights
            .Where(x => x.Value > 0).ToDictionary(x => x.Key, x => Math.Clamp(x.Value, 1, 100), StringComparer.OrdinalIgnoreCase);
        if (weights.Count == 0) weights = DefaultWeights;
        var totalWeight = weights.Values.Sum();
        var requirements = weights.Select(pair =>
        {
            cards.TryGetValue(pair.Key, out var card);
            return new RoleRequirementMatchDto
            {
                CompetencyKey = pair.Key,
                Label = card?.Label ?? Humanize(pair.Key),
                Weight = pair.Value,
                CandidateScore = card?.Score,
                ConfidencePercent = card?.ConfidencePercent ?? 0,
                WeightedContribution = card?.Score is int score ? (int)Math.Round(score * pair.Value / (double)totalWeight) : 0
            };
        }).ToList();
        var overall = requirements.Sum(x => x.WeightedContribution);
        return new RoleFitDto
        {
            JobId = job.Id,
            JobTitle = job.Title,
            CandidateId = analytics.CandidateId,
            CandidateName = analytics.Profile.DisplayName,
            OverallMatchPercent = overall,
            MatchLabel = overall >= 85 ? "Excellent Match" : overall >= 75 ? "Strong Match" : overall >= 60 ? "Moderate Match" : "Limited Evidence/Match",
            Requirements = requirements,
            Strengths = requirements.Where(x => x.CandidateScore >= 75).OrderByDescending(x => x.CandidateScore).Select(x => $"{x.Label}: {x.CandidateScore}/100").ToList(),
            TrainingAreas = requirements.Where(x => x.CandidateScore.HasValue && x.CandidateScore < 60).OrderBy(x => x.CandidateScore).Select(x => $"{x.Label}: {x.CandidateScore}/100").ToList(),
            Uncertainties = requirements.Where(x => !x.CandidateScore.HasValue || x.ConfidencePercent < 50).Select(x => $"{x.Label}: insufficient or low-confidence evidence").ToList(),
            InterviewQuestions = requirements.Where(x => !x.CandidateScore.HasValue || x.CandidateScore < 70).Take(5).Select(x => $"Ask for a practical {x.Label.ToLowerInvariant()} example relevant to {job.Title}.").ToList()
        };
    }

    /// <summary>
    /// Compares candidates for TalentPassportService.
    /// </summary>
    public async Task<List<RoleFitDto>> CompareCandidatesAsync(Guid jobId, CandidateComparisonRequestDto request, CancellationToken cancellationToken = default)
    {
        var result = new List<RoleFitDto>();
        foreach (var candidateId in request.CandidateIds.Distinct().Take(20))
        {
            var fit = await CalculateRoleFitAsync(jobId, new RoleFitRequestDto { CandidateId = candidateId, Weights = request.Weights }, cancellationToken);
            if (fit is not null) result.Add(fit);
        }
        return result.OrderByDescending(x => x.OverallMatchPercent).ToList();
    }

    /// <summary>
    /// Performs the all cards operation for TalentPassportService.
    /// </summary>
    private static IEnumerable<TalentScoreCardDto> AllCards(TalentPassportDto x) => x.TechnicalCapabilities.Concat(x.ProblemSolving)
        .Concat(x.Communication).Concat(x.ProfessionalIndicators).Concat(x.CommitmentAndConsistency).Concat(x.LearningAgility).Concat(x.WorkplaceReadiness);
    /// <summary>
    /// Performs the clean operation for TalentPassportService.
    /// </summary>
    private static string Clean(string? value, int length) => (value ?? string.Empty).Trim()[..Math.Min((value ?? string.Empty).Trim().Length, length)];
    /// <summary>
    /// Performs the positive operation for TalentPassportService.
    /// </summary>
    private static int? Positive(int? value) => value > 0 ? value : null;
    /// <summary>
    /// Performs the non negative operation for TalentPassportService.
    /// </summary>
    private static int? NonNegative(int? value) => value >= 0 ? value : null;
    /// <summary>
    /// Performs the humanize operation for TalentPassportService.
    /// </summary>
    private static string Humanize(string value) => string.Join(' ', value.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(x => char.ToUpperInvariant(x[0]) + x[1..]));
    /// <summary>
    /// Normalizes confidence for TalentPassportService.
    /// </summary>
    private static string NormalizeConfidence(string value) => value.Trim().ToLowerInvariant() switch
    {
        "platformobserved" => "PlatformObserved",
        "mentorverified" => "MentorVerified",
        "employerverified" => "EmployerVerified",
        "proctored" => "Proctored",
        "externallycertified" => "ExternallyCertified",
        _ => "SelfDeclared"
    };
}
