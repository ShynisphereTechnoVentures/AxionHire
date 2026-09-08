using AxiHire.Application.DTOs;
using AxiHire.Domain.Entities;

namespace AxiHire.Infrastructure.Services;

public static class TalentPassportBuilder
{
    /// <summary>
    /// Builds data for TalentPassportBuilder.
    /// </summary>
    public static TalentPassportDto Build(
        AxiPassportProfileDto profile,
        AxiPassportAcademicAnalyticsDto academic,
        AxiPassportCodingAnalyticsDto coding,
        AxiPassportBehaviourAnalyticsDto behaviour,
        AxiPassportCareerAnalyticsDto career,
        AxiPassportTrustAnalyticsDto trust,
        IReadOnlyList<TalentEvidenceRecord> records)
    {
        var visible = records.Where(x => x.CandidateConsent).ToList();
        var result = new TalentPassportDto
        {
            TechnicalCapabilities = new()
            {
                Card("programming_fundamentals", "Programming fundamentals", Average(coding.AccuracyPercent, academic.AverageAssessmentScore), 65, Math.Max(1, coding.TotalSubmissions), "Coding accuracy and assessment performance.", "AxiForge", visible),
                Card("language_proficiency", "Language proficiency", coding.AccuracyPercent, 60, coding.TotalSubmissions, "Accepted submissions and language practice.", "AxiForge", visible),
                Card("framework_knowledge", "Framework knowledge", null, 0, 0, "Requires project, assessment, or reviewer evidence.", "AxiPassport", visible),
                Card("database_skills", "Database skills", null, 0, 0, "Requires SQL or database assessment evidence.", "AxiPassport", visible),
                Card("api_development", "API development", null, 0, 0, "Requires project or API assessment evidence.", "AxiPassport", visible),
                Card("debugging", "Debugging", Average(coding.AccuracyPercent, coding.TestCasePassRatePercent), 60, coding.TotalSubmissions, "Accuracy and test-case recovery provide bounded debugging evidence.", "AxiForge", visible),
                Card("testing", "Testing", coding.TestCasePassRatePercent, 60, coding.TotalSubmissions, "Test cases passed across stored submissions.", "AxiForge", visible),
                Card("git_skills", "Git collaboration", null, 0, 0, "Requires repository activity or reviewer evidence.", "AxiPassport", visible),
                Card("security_awareness", "Security awareness", null, 0, 0, "Requires secure-coding assessment or project review.", "AxiPassport", visible),
                Card("code_quality", "Code quality", coding.CodeQualityScore, 55, coding.TotalSubmissions, "Stored code-quality analysis; confidence grows with observations.", "AxiForge", visible)
            },
            ProblemSolving = new()
            {
                Card("problem_understanding", "Problem understanding", academic.AverageAssessmentScore, 55, coding.TotalSubmissions, "Assessment and solution evidence.", "AxiForge", visible),
                Card("logical_reasoning", "Logical reasoning", Average(coding.AccuracyPercent, academic.AverageAssessmentScore), 60, coding.TotalSubmissions, "Accuracy across coding and assessments.", "AxiForge", visible),
                Card("algorithm_selection", "Algorithm selection", coding.RuntimeEfficiencyPercent, 50, coding.TotalSubmissions, "Runtime efficiency is supporting—not conclusive—evidence.", "AxiForge", visible),
                Card("solution_accuracy", "Solution accuracy", coding.AccuracyPercent, 70, coding.TotalSubmissions, "Accepted solutions divided by submissions.", "AxiForge", visible),
                Card("decomposition", "Problem decomposition", null, 0, 0, "Requires reviewer or project evidence.", "AxiPassport", visible),
                Card("debugging_approach", "Debugging approach", coding.TestCasePassRatePercent, 55, coding.TotalSubmissions, "Test-case outcomes and repeat attempts.", "AxiForge", visible),
                Card("performance_optimization", "Performance optimization", coding.RuntimeEfficiencyPercent, 55, coding.TotalSubmissions, "Runtime relative to configured limits.", "AxiForge", visible),
                Card("solution_explanation", "Solution explanation", null, 0, 0, "Requires presentation, interview, or reviewer evidence.", "AxiPassport", visible),
                Card("timed_performance", "Performance under time limits", null, 0, 0, "Requires timed or proctored evidence.", "AxiPassport", visible),
                Card("unfamiliar_problems", "Response to unfamiliar problems", null, 0, 0, "Requires tagged unfamiliar-task evidence.", "AxiPassport", visible)
            },
            Communication = Cards(visible, "Communication", new[]
            {
                ("spoken_communication", "Spoken communication"), ("written_communication", "Written communication"),
                ("listening", "Listening and comprehension"), ("technical_explanation", "Technical explanation"),
                ("presentation", "Presentation ability"), ("professional_writing", "Professional writing")
            }),
            ProfessionalIndicators = new()
            {
                Card("reliability", "Reliability", behaviour.CommitmentScore, 60, behaviour.EvidenceCount, "Completion and participation evidence.", "AxiPlus + AxiForge", visible),
                Card("punctuality", "Punctuality", behaviour.TimelinessScore, 65, behaviour.EvidenceCount, "Attendance and on-time submissions.", "AxiPlus", visible),
                Card("responsibility", "Responsibility", behaviour.ProfessionalBehaviour, 55, behaviour.EvidenceCount, "Follow-through on reviewed work.", "AxiPlus", visible),
                Card("teamwork", "Teamwork", behaviour.Collaboration, 45, behaviour.EvidenceCount, "Only structured collaboration evidence is used.", "AxiPlus", visible),
                Card("receptiveness", "Receptiveness to feedback", null, 0, 0, "Requires feedback-and-rework evidence.", "AxiPassport", visible),
                Card("adaptability", "Adaptability", behaviour.Adaptability, 45, behaviour.EvidenceCount, "Observed learning and change evidence.", "AxiPlus + AxiForge", visible),
                Card("initiative", "Initiative", null, 0, 0, "Requires optional improvement or proposal evidence.", "AxiPassport", visible),
                Card("integrity", "Integrity", trust.IdentityTrustScore, 60, trust.TotalVerifications, "Authorship, verification, and assessment integrity only.", "AxiPassport", visible)
            },
            CommitmentAndConsistency = new()
            {
                Card("attendance_rate", "Attendance rate", academic.AttendancePercent, 80, academic.CoursesEnrolled, "Recorded attendance; login duration is not used.", "AxiPlus", visible),
                Card("assignment_completion", "Assignment completion", academic.CompletionRatePercent, 70, academic.CoursesEnrolled, "Completed learning commitments.", "AxiPlus", visible),
                Card("on_time_submission", "On-time submission", behaviour.TimelinessScore, 65, behaviour.EvidenceCount, "On-time assignments and activities.", "AxiPlus", visible),
                Card("weekly_consistency", "Weekly consistency", behaviour.LearningConsistency, 65, behaviour.EvidenceCount, "Consistency across active weeks.", "AxiPlus + AxiForge", visible),
                Card("project_completion", "Project completion", null, 0, 0, "Requires project delivery records.", "AxiPassport", visible),
                Card("improvement_after_failure", "Improvement after failure", null, 0, 0, "Requires attempt history or rework evidence.", "AxiPassport", visible)
            },
            LearningAgility = new()
            {
                Card("learning_speed", "Learning speed", behaviour.EngagementMomentum, 50, behaviour.EvidenceCount, "Recent evidence velocity, not time logged in.", "AxiPlus + AxiForge", visible),
                Card("assessment_improvement", "Assessment improvement", null, 0, 0, "Requires comparable pre/post assessments.", "AxiForge", visible),
                Card("feedback_application", "Application of feedback", null, 0, 0, "Requires feedback followed by rework.", "AxiPassport", visible),
                Card("knowledge_transfer", "Knowledge transfer", behaviour.ProblemSolving, 45, behaviour.EvidenceCount, "Cross-activity problem-solving evidence.", "AxiForge", visible),
                Card("independence_growth", "Independence over time", null, 0, 0, "Requires hints or mentor-support history.", "AxiPassport", visible)
            },
            WorkplaceReadiness = Cards(visible, "Workplace", new[]
            {
                ("requirement_understanding", "Requirement understanding"), ("task_estimation", "Task estimation"),
                ("time_management", "Time management"), ("documentation", "Documentation"),
                ("agile_awareness", "Agile or Scrum awareness"), ("remote_readiness", "Remote-work readiness"),
                ("data_security", "Data-security awareness"), ("blocker_escalation", "Blocker escalation")
            }),
            Projects = visible.Where(x => Same(x.Category, "Project")).Select(ToDto).OrderByDescending(x => x.ObservedAt).ToList(),
            Internships = visible.Where(x => Same(x.Category, "Internship")).Select(ToDto).OrderByDescending(x => x.ObservedAt).ToList()
        };

        var allCards = AllCards(result).ToList();
        var evidence = allCards.SelectMany(x => x.Evidence).GroupBy(x => x.Id).Select(x => x.First()).ToList();
        result.Integrity = new TalentIntegritySummaryDto
        {
            EvidenceCount = evidence.Count,
            VerifiedEvidenceCount = evidence.Count(x => ConfidenceBase(x.ConfidenceLevel) >= 70),
            ProctoredEvidenceCount = evidence.Count(x => Same(x.ConfidenceLevel, "Proctored")),
            SuspectedIntegrityIssueCount = evidence.Count(x => x.IntegrityStatus.Contains("Suspected", StringComparison.OrdinalIgnoreCase)),
            OverallConfidencePercent = allCards.Where(x => x.Score.HasValue).Select(x => x.ConfidencePercent).DefaultIfEmpty(0).Average() is var avg ? (int)Math.Round(avg) : 0
        };
        result.Integrity.OverallConfidenceLabel = ConfidenceLabel(result.Integrity.OverallConfidencePercent);
        result.EmployerSummary = BuildEmployerSummary(allCards);
        return result;
    }

    /// <summary>
    /// Performs the to dto operation for TalentPassportBuilder.
    /// </summary>
    public static TalentEvidenceDto ToDto(TalentEvidenceRecord x) => new()
    {
        Id = x.Id,
        Category = x.Category,
        CompetencyKey = x.CompetencyKey,
        Title = x.Title,
        Detail = x.Detail,
        EvidenceType = x.EvidenceType,
        ConfidenceLevel = x.ConfidenceLevel,
        SourceProduct = x.SourceProduct,
        Evaluator = x.Evaluator,
        Score = x.Score,
        ObservationCount = x.ObservationCount,
        DurationMinutes = x.DurationMinutes,
        AttemptCount = x.AttemptCount,
        HintsUsed = x.HintsUsed,
        IntegrityStatus = x.IntegrityStatus,
        ArtifactUrl = x.ArtifactUrl,
        ObservedAt = x.ObservedAt,
        ValidUntil = x.ValidUntil
    };

    /// <summary>
    /// Performs the cards operation for TalentPassportBuilder.
    /// </summary>
    private static List<TalentScoreCardDto> Cards(IReadOnlyList<TalentEvidenceRecord> records, string category, IEnumerable<(string Key, string Label)> definitions) =>
        definitions.Select(x => Card(x.Key, x.Label, null, 0, 0, "Requires structured observed evidence.", "AxiPassport", records)).ToList();

    /// <summary>
    /// Performs the card operation for TalentPassportBuilder.
    /// </summary>
    private static TalentScoreCardDto Card(string key, string label, int? derivedScore, int baseConfidence, int observations, string explanation, string source, IReadOnlyList<TalentEvidenceRecord> records)
    {
        var explicitEvidence = records.Where(x => Same(x.CompetencyKey, key)).ToList();
        var scored = explicitEvidence.Where(x => x.Score.HasValue).ToList();
        var score = scored.Count > 0
            ? (int)Math.Round(scored.Average(x => Math.Clamp(x.Score!.Value, 0, 100)))
            : derivedScore;
        var totalObservations = Math.Max(observations, explicitEvidence.Sum(x => Math.Max(1, x.ObservationCount)));
        var confidence = scored.Count > 0
            ? (int)Math.Round(scored.Average(x => CalculateConfidence(x.ConfidenceLevel, x.ObservationCount, x.ObservedAt, x.ValidUntil)))
            : score.HasValue ? ScaleConfidence(baseConfidence, totalObservations) : 0;
        var evidence = explicitEvidence.Select(ToDto).ToList();
        if (derivedScore.HasValue)
        {
            evidence.Insert(0, new TalentEvidenceDto
            {
                Category = "PlatformMetric",
                CompetencyKey = key,
                Title = label,
                Detail = explanation,
                EvidenceType = "Calculated",
                ConfidenceLevel = "PlatformObserved",
                SourceProduct = source,
                Score = derivedScore,
                ObservationCount = Math.Max(1, observations),
                IntegrityStatus = "PlatformRecorded",
                ObservedAt = DateTime.UtcNow
            });
        }
        return new TalentScoreCardDto
        {
            Key = key,
            Label = label,
            Score = score,
            ConfidencePercent = confidence,
            ConfidenceLabel = ConfidenceLabel(confidence),
            ObservationCount = totalObservations,
            Explanation = explanation,
            Evidence = evidence
        };
    }

    /// <summary>
    /// Calculates confidence for TalentPassportBuilder.
    /// </summary>
    private static int CalculateConfidence(string level, int observations, DateTime observedAt, DateTime? validUntil)
    {
        var baseValue = ConfidenceBase(level);
        var sampleFactor = Math.Min(1d, 0.45d + Math.Log10(Math.Max(1, observations) + 1) / 2d);
        var current = !validUntil.HasValue || validUntil >= DateTime.UtcNow;
        var recency = current ? (observedAt >= DateTime.UtcNow.AddYears(-1) ? 1d : 0.85d) : 0.6d;
        return Math.Clamp((int)Math.Round(baseValue * sampleFactor * recency), 0, 100);
    }

    /// <summary>
    /// Performs the confidence base operation for TalentPassportBuilder.
    /// </summary>
    private static int ConfidenceBase(string level) => level.Trim().ToLowerInvariant() switch
    {
        "platformobserved" => 60,
        "mentorverified" => 75,
        "employerverified" => 85,
        "proctored" => 92,
        "externallycertified" => 96,
        _ => 30
    };
    /// <summary>
    /// Performs the scale confidence operation for TalentPassportBuilder.
    /// </summary>
    private static int ScaleConfidence(int value, int observations) => Math.Clamp((int)Math.Round(value * Math.Min(1d, 0.5d + Math.Log10(Math.Max(1, observations) + 1) / 2d)), 0, 100);
    /// <summary>
    /// Performs the confidence label operation for TalentPassportBuilder.
    /// </summary>
    private static string ConfidenceLabel(int value) => value switch { >= 85 => "Very high", >= 70 => "High", >= 50 => "Moderate", >= 30 => "Limited", _ => "No evidence" };
    /// <summary>
    /// Performs the average operation for TalentPassportBuilder.
    /// </summary>
    private static int Average(params int[] values) => values.Length == 0 ? 0 : (int)Math.Round(values.Average());
    /// <summary>
    /// Performs the same operation for TalentPassportBuilder.
    /// </summary>
    private static bool Same(string left, string right) => string.Equals(left?.Trim(), right, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Performs the all cards operation for TalentPassportBuilder.
    /// </summary>
    private static IEnumerable<TalentScoreCardDto> AllCards(TalentPassportDto x) =>
        x.TechnicalCapabilities.Concat(x.ProblemSolving).Concat(x.Communication)
            .Concat(x.ProfessionalIndicators).Concat(x.CommitmentAndConsistency)
            .Concat(x.LearningAgility).Concat(x.WorkplaceReadiness);

    /// <summary>
    /// Builds employer summary for TalentPassportBuilder.
    /// </summary>
    private static TalentEmployerSummaryDto BuildEmployerSummary(List<TalentScoreCardDto> cards)
    {
        var measured = cards.Where(x => x.Score.HasValue).ToList();
        var strong = measured.Where(x => x.Score >= 75).OrderByDescending(x => x.Score).Take(5).Select(x => $"{x.Label}: {x.Score}/100").ToList();
        var gaps = measured.Where(x => x.Score < 60).OrderBy(x => x.Score).Take(5).Select(x => $"{x.Label}: {x.Score}/100").ToList();
        var uncertain = cards.Where(x => !x.Score.HasValue || x.ConfidencePercent < 50).Take(6).Select(x => $"{x.Label}: {x.ConfidenceLabel.ToLowerInvariant()} confidence").ToList();
        return new TalentEmployerSummaryDto
        {
            StrongestCapabilities = strong,
            TrainingAreas = gaps,
            InterviewQuestions = gaps.Concat(uncertain).Take(5).Select(x => $"Ask for a practical example that demonstrates {x.Split(':')[0].ToLowerInvariant()}.").ToList(),
            RisksAndUncertainties = uncertain
        };
    }
}
