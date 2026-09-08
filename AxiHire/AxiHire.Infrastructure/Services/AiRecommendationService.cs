using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using AxiHire.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AxiHire.Infrastructure.Services;

public sealed class AiRecommendationService : IAiRecommendationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly AxiHireDbContext _context;
    private readonly IAxiPassportAnalyticsService _analytics;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AiPlatformOptions _options;
    private readonly ILogger<AiRecommendationService> _logger;

    /// <summary>
    /// Initializes a new instance of AiRecommendationService.
    /// </summary>
    public AiRecommendationService(
        AxiHireDbContext context,
        IAxiPassportAnalyticsService analytics,
        IHttpClientFactory httpClientFactory,
        IOptions<AiPlatformOptions> options,
        ILogger<AiRecommendationService> logger)
    {
        _context = context;
        _analytics = analytics;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves data for AiRecommendationService.
    /// </summary>
    public async Task<AiRecommendationDto?> GetAsync(
        Guid axiCoreUserId,
        bool refresh,
        CancellationToken cancellationToken = default)
    {
        var passport = await _context.CandidatePassportSnapshots
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AxiCoreUserId == axiCoreUserId, cancellationToken);
        if (passport == null)
        {
            return null;
        }

        var analytics = await _analytics.GetByAxiCoreUserIdAsync(
            axiCoreUserId,
            refresh,
            cancellationToken);
        if (analytics == null)
        {
            return null;
        }

        var inputJson = JsonSerializer.Serialize(new
        {
            passport.AxiCoreUserId,
            passport.DesiredJobRole,
            passport.PrimarySkill,
            passport.ProgrammingLanguages,
            passport.Frameworks,
            analytics.Executive,
            analytics.Academic,
            analytics.Coding,
            analytics.Career.SkillGaps,
            analytics.Career.SuitableRoles,
            analytics.Behaviour.NextBestAction
        }, JsonOptions);
        var inputHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inputJson)));

        if (!refresh)
        {
            var cutoff = DateTime.UtcNow.AddMinutes(-Math.Max(1, _options.SnapshotTtlMinutes));
            var cached = await _context.AiRecommendationSnapshots
                .AsNoTracking()
                .Where(x => x.CandidatePassportSnapshotId == passport.Id &&
                    x.InputHash == inputHash && x.GeneratedAt >= cutoff)
                .OrderByDescending(x => x.GeneratedAt)
                .FirstOrDefaultAsync(cancellationToken);
            if (cached != null)
            {
                return JsonSerializer.Deserialize<AiRecommendationDto>(cached.RecommendationJson, JsonOptions);
            }
        }

        var result = _options.Enabled
            ? await TryGenerateWithProviderAsync(passport, analytics, inputJson, cancellationToken)
            : null;
        result ??= BuildGroundedFallback(passport, analytics);
        result.CandidateId = passport.Id;
        result.AxiCoreUserId = axiCoreUserId;
        result.GeneratedAt = DateTime.UtcNow;

        _context.AiRecommendationSnapshots.Add(new AiRecommendationSnapshot
        {
            CandidatePassportSnapshotId = passport.Id,
            AxiCoreUserId = axiCoreUserId,
            Provider = result.Provider,
            Model = result.Model,
            InputHash = inputHash,
            RecommendationJson = JsonSerializer.Serialize(result, JsonOptions),
            GeneratedAt = result.GeneratedAt
        });
        await _context.SaveChangesAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Performs the try generate with provider operation for AiRecommendationService.
    /// </summary>
    private async Task<AiRecommendationDto?> TryGenerateWithProviderAsync(
        CandidatePassportSnapshot passport,
        AxiPassportAnalyticsDto analytics,
        string inputJson,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Endpoint) || string.IsNullOrWhiteSpace(_options.Model))
        {
            return null;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("AxiCoreAI");
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"{_options.Endpoint.TrimEnd('/')}/chat/completions");
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            }
            request.Content = JsonContent.Create(new
            {
                model = _options.Model,
                temperature = 0.2,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = "You are the AxiCore recommendation engine. Return JSON with summary, nextBestActions, skillGaps, suitableRoles, and riskFlags. Use only supplied evidence; never invent achievements." },
                    new { role = "user", content = inputJson }
                }
            });
            using var response = await client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var content = document.RootElement.GetProperty("choices")[0]
                .GetProperty("message").GetProperty("content").GetString();
            if (string.IsNullOrWhiteSpace(content)) return null;
            var generated = JsonSerializer.Deserialize<AiRecommendationDto>(content, JsonOptions);
            if (generated == null) return null;
            generated.Provider = "OpenAICompatible";
            generated.Model = _options.Model;
            generated.IsGrounded = true;
            return generated;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI recommendation provider failed for {AxiCoreUserId}; grounded fallback will be used.", passport.AxiCoreUserId);
            return null;
        }
    }

    /// <summary>
    /// Builds grounded fallback for AiRecommendationService.
    /// </summary>
    private static AiRecommendationDto BuildGroundedFallback(
        CandidatePassportSnapshot passport,
        AxiPassportAnalyticsDto analytics)
    {
        var actions = new List<string>();
        if (analytics.Academic.AttendancePercent < 75) actions.Add("Raise learning attendance above 75% through a weekly study schedule.");
        if (analytics.Coding.AccuracyPercent < 70) actions.Add("Complete focused coding practice on weak topics until accuracy reaches 70%.");
        if (analytics.Executive.ProfileCompletionPercent < 85) actions.Add("Complete the missing AxiPassport profile and verification evidence.");
        if (!passport.ResumeUploaded) actions.Add("Upload and verify a role-focused resume.");
        if (actions.Count == 0) actions.Add(string.IsNullOrWhiteSpace(analytics.Behaviour.NextBestAction) ? "Continue the current roadmap and maintain evidence quality." : analytics.Behaviour.NextBestAction);

        return new AiRecommendationDto
        {
            Provider = "RulesFallback",
            Model = "AxiCoreGroundedRules-v1",
            IsGrounded = true,
            Summary = $"Current employability is {analytics.Executive.EmployabilityScore}/100 with placement readiness of {analytics.Executive.PlacementReadinessPercent}%.",
            NextBestActions = actions.Take(5).ToList(),
            SkillGaps = analytics.Career.SkillGaps.Take(8).ToList(),
            SuitableRoles = analytics.Career.SuitableRoles.Take(8).ToList(),
            RiskFlags = new[]
            {
                analytics.Behaviour.RiskScore >= 60 ? "High engagement or consistency risk" : string.Empty,
                analytics.Executive.TrustScore < 50 ? "Insufficient verified evidence" : string.Empty
            }.Where(x => x.Length > 0).ToList()
        };
    }
}

