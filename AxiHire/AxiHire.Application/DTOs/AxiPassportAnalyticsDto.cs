namespace AxiHire.Application.DTOs;

public sealed class AxiPassportAnalyticsDto
{
    public Guid CandidateId { get; set; }

    public Guid AxiCoreUserId { get; set; }

    public DateTime CalculatedAt { get; set; }

    public string CalculationVersion { get; set; } = "2026.08.19.1";

    public TalentPassportDto TalentPassport { get; set; } = new();

    public AxiPassportProfileDto Profile { get; set; } = new();

    public AxiPassportExecutiveMetricsDto Executive { get; set; } = new();

    public AxiPassportAcademicAnalyticsDto Academic { get; set; } = new();

    public AxiPassportCodingAnalyticsDto Coding { get; set; } = new();

    public AxiPassportBehaviourAnalyticsDto Behaviour { get; set; } = new();

    public AxiPassportCareerAnalyticsDto Career { get; set; } = new();

    public AxiPassportTrustAnalyticsDto Trust { get; set; } = new();

    public AxiPassportRecruiterAnalyticsDto Recruiter { get; set; } = new();

    public List<AxiPassportSkillSignalDto> Skills { get; set; } = new();

    public List<AxiPassportSourceSignalDto> SourceCoverage { get; set; } = new();

    public List<AxiPassportScoreContributionDto> ScoreBreakdown { get; set; } = new();

    public List<AxiPassportChartSeriesDto> Charts { get; set; } = new();

    public List<AxiPassportTimelineItemDto> Timeline { get; set; } = new();
}

public sealed class AxiPassportExecutiveMetricsDto
{
    public int EmployabilityScore { get; set; }

    public int PlacementReadinessPercent { get; set; }

    public int SkillConfidenceIndex { get; set; }

    public int IndustryReadiness { get; set; }

    public int LearningMaturity { get; set; }

    public int ProfessionalMaturity { get; set; }

    public int LeadershipScore { get; set; }

    public int CommitmentIndex { get; set; }

    public int TrustScore { get; set; }

    public int ProfileCompletionPercent { get; set; }
}

public sealed class AxiPassportAcademicAnalyticsDto
{
    public int CoursesEnrolled { get; set; }

    public int CoursesCompleted { get; set; }

    public int CompletionRatePercent { get; set; }

    public int AttendancePercent { get; set; }

    public decimal TotalLearningHours { get; set; }

    public int AverageAssessmentScore { get; set; }

    public string GpaOrPercentage { get; set; } = string.Empty;

    public List<AxiPassportTableRowDto> ModulePerformance { get; set; } = new();
}

public sealed class AxiPassportCodingAnalyticsDto
{
    public int ProblemsSolved { get; set; }

    public int TotalSubmissions { get; set; }

    public int AccuracyPercent { get; set; }

    public int TestCasePassRatePercent { get; set; }

    public int RuntimeEfficiencyPercent { get; set; }

    public int CodeQualityScore { get; set; }

    public int RefactoringScore { get; set; }

    public int ArchitectureScore { get; set; }

    public int DocumentationScore { get; set; }

    public List<AxiPassportTableRowDto> DifficultyDistribution { get; set; } = new();

    public List<AxiPassportTableRowDto> LanguageDistribution { get; set; } = new();
}

public sealed class AxiPassportBehaviourAnalyticsDto
{
    public int CommitmentScore { get; set; }

    public int DisciplineScore { get; set; }

    public int LearningConsistency { get; set; }

    public int ProfessionalBehaviour { get; set; }

    public int EngagementMomentum { get; set; }

    public int TimelinessScore { get; set; }

    public int EffortScore { get; set; }

    public int RiskScore { get; set; }

    public int EvidenceCount { get; set; }

    public string CommitmentLevel { get; set; } = "No Evidence";

    public string RiskLevel { get; set; } = "No Evidence";

    public string BehaviourSummary { get; set; } = string.Empty;

    public string NextBestAction { get; set; } = string.Empty;

    public int Collaboration { get; set; }

    public int Adaptability { get; set; }

    public int ProblemSolving { get; set; }

    public int EmotionalIntelligence { get; set; }

    public List<AxiPassportTableRowDto> CommitmentSignals { get; set; } = new();

    public List<AxiPassportTableRowDto> BehaviourSignals { get; set; } = new();
}

public sealed class AxiPassportCareerAnalyticsDto
{
    public int ResumeScore { get; set; }

    public int PortfolioScore { get; set; }

    public int LinkedInScore { get; set; }

    public int GitHubScore { get; set; }

    public int InterviewScore { get; set; }

    public int TechnicalScore { get; set; }

    public int SoftSkillScore { get; set; }

    public int PlacementProbability { get; set; }

    public List<string> SuitableRoles { get; set; } = new();

    public List<string> SkillGaps { get; set; } = new();
}

public sealed class AxiPassportTrustAnalyticsDto
{
    public int TotalVerifications { get; set; }

    public int VerifiedItems { get; set; }

    public int RequestedVerifications { get; set; }

    public int DocumentCount { get; set; }

    public int IdentityTrustScore { get; set; }

    public int EvidenceStrengthScore { get; set; }

    public List<AxiPassportTableRowDto> VerificationTable { get; set; } = new();
}

public sealed class AxiPassportRecruiterAnalyticsDto
{
    public string HiringRecommendation { get; set; } = "Needs Review";

    public int PredictedJobFit { get; set; }

    public int PredictedLearningAbility { get; set; }

    public string BehaviourProfile { get; set; } = string.Empty;

    public string LeadershipProfile { get; set; } = string.Empty;

    public string ReliabilityProfile { get; set; } = string.Empty;
}

public sealed class AxiPassportSkillSignalDto
{
    public string SkillName { get; set; } = string.Empty;

    public int SkillLevel { get; set; }

    public int ConfidencePercent { get; set; }

    public string VerificationSource { get; set; } = string.Empty;

    public string LastVerified { get; set; } = string.Empty;

    public int ProjectsUsingSkill { get; set; }

    public int MentorRating { get; set; }

    public int AiRating { get; set; }
}

public sealed class AxiPassportSourceSignalDto
{
    public string Source { get; set; } = string.Empty;

    public string Detail { get; set; } = string.Empty;

    public bool Available { get; set; }

    public string StoredIn { get; set; } = string.Empty;
}

public sealed class AxiPassportScoreContributionDto
{
    public string Area { get; set; } = string.Empty;

    public int Weight { get; set; }

    public int Score { get; set; }

    public int WeightedPoints { get; set; }

    public string Source { get; set; } = string.Empty;
}

public sealed class AxiPassportChartSeriesDto
{
    public string Name { get; set; } = string.Empty;

    public string ChartType { get; set; } = "Bar";

    public List<AxiPassportChartPointDto> Points { get; set; } = new();
}

public sealed class AxiPassportChartPointDto
{
    public string Label { get; set; } = string.Empty;

    public decimal Value { get; set; }
}

public sealed class AxiPassportTimelineItemDto
{
    public DateTime At { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Detail { get; set; } = string.Empty;

    public string Source { get; set; } = string.Empty;
}

public sealed class AxiPassportTableRowDto
{
    public string Label { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public int Score { get; set; }
}
