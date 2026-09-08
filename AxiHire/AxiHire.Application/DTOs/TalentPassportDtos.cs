namespace AxiHire.Application.DTOs;

public sealed class TalentPassportDto
{
    public List<TalentScoreCardDto> TechnicalCapabilities { get; set; } = new();
    public List<TalentScoreCardDto> ProblemSolving { get; set; } = new();
    public List<TalentScoreCardDto> Communication { get; set; } = new();
    public List<TalentScoreCardDto> ProfessionalIndicators { get; set; } = new();
    public List<TalentScoreCardDto> CommitmentAndConsistency { get; set; } = new();
    public List<TalentScoreCardDto> LearningAgility { get; set; } = new();
    public List<TalentScoreCardDto> WorkplaceReadiness { get; set; } = new();
    public List<TalentEvidenceDto> Projects { get; set; } = new();
    public List<TalentEvidenceDto> Internships { get; set; } = new();
    public TalentIntegritySummaryDto Integrity { get; set; } = new();
    public TalentEmployerSummaryDto EmployerSummary { get; set; } = new();
}

public sealed class TalentScoreCardDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int? Score { get; set; }
    public int ConfidencePercent { get; set; }
    public string ConfidenceLabel { get; set; } = "No evidence";
    public int ObservationCount { get; set; }
    public string Explanation { get; set; } = string.Empty;
    public List<TalentEvidenceDto> Evidence { get; set; } = new();
}

public sealed class TalentEvidenceDto
{
    public Guid Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public string CompetencyKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string EvidenceType { get; set; } = string.Empty;
    public string ConfidenceLevel { get; set; } = string.Empty;
    public string SourceProduct { get; set; } = string.Empty;
    public string Evaluator { get; set; } = string.Empty;
    public int? Score { get; set; }
    public int ObservationCount { get; set; }
    public int? DurationMinutes { get; set; }
    public int? AttemptCount { get; set; }
    public int? HintsUsed { get; set; }
    public string IntegrityStatus { get; set; } = string.Empty;
    public string ArtifactUrl { get; set; } = string.Empty;
    public DateTime ObservedAt { get; set; }
    public DateTime? ValidUntil { get; set; }
}

public sealed class TalentIntegritySummaryDto
{
    public int EvidenceCount { get; set; }
    public int VerifiedEvidenceCount { get; set; }
    public int ProctoredEvidenceCount { get; set; }
    public int SuspectedIntegrityIssueCount { get; set; }
    public int OverallConfidencePercent { get; set; }
    public string OverallConfidenceLabel { get; set; } = "No evidence";
}

public sealed class TalentEmployerSummaryDto
{
    public List<string> StrongestCapabilities { get; set; } = new();
    public List<string> TrainingAreas { get; set; } = new();
    public List<string> InterviewQuestions { get; set; } = new();
    public List<string> RisksAndUncertainties { get; set; } = new();
}

public sealed class SaveTalentEvidenceRequestDto
{
    public string Category { get; set; } = string.Empty;
    public string CompetencyKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string EvidenceType { get; set; } = string.Empty;
    public string ConfidenceLevel { get; set; } = "SelfDeclared";
    public string SourceProduct { get; set; } = string.Empty;
    public string Evaluator { get; set; } = string.Empty;
    public int? Score { get; set; }
    public int ObservationCount { get; set; } = 1;
    public int? DurationMinutes { get; set; }
    public int? AttemptCount { get; set; }
    public int? HintsUsed { get; set; }
    public string IntegrityStatus { get; set; } = "NotChecked";
    public string ArtifactUrl { get; set; } = string.Empty;
    public string MetadataJson { get; set; } = "{}";
    public bool CandidateConsent { get; set; } = true;
    public DateTime? ObservedAt { get; set; }
    public DateTime? ValidUntil { get; set; }
}

public sealed class RoleFitRequestDto
{
    public Guid CandidateId { get; set; }
    public Dictionary<string, int> Weights { get; set; } = new();
}

public sealed class CandidateComparisonRequestDto
{
    public List<Guid> CandidateIds { get; set; } = new();
    public Dictionary<string, int> Weights { get; set; } = new();
}

public sealed class RoleFitDto
{
    public Guid JobId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public Guid CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public int OverallMatchPercent { get; set; }
    public string MatchLabel { get; set; } = string.Empty;
    public List<RoleRequirementMatchDto> Requirements { get; set; } = new();
    public List<string> Strengths { get; set; } = new();
    public List<string> TrainingAreas { get; set; } = new();
    public List<string> InterviewQuestions { get; set; } = new();
    public List<string> Uncertainties { get; set; } = new();
}

public sealed class RoleRequirementMatchDto
{
    public string CompetencyKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Weight { get; set; }
    public int? CandidateScore { get; set; }
    public int ConfidencePercent { get; set; }
    public int WeightedContribution { get; set; }
}
