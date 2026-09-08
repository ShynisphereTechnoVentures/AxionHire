namespace AxiHire.Domain.Policies;

/// <summary>
/// Defines the supported AxiHire application lifecycle and validates employer-driven transitions.
/// </summary>
public static class HiringWorkflowPolicy
{
    public const string Applied = "Applied";
    public const string UnderReview = "UnderReview";
    public const string Shortlisted = "Shortlisted";
    public const string InterviewScheduled = "InterviewScheduled";
    public const string InterviewCompleted = "InterviewCompleted";
    public const string Selected = "Selected";
    public const string OfferReleased = "OfferReleased";
    public const string Hired = "Hired";
    public const string Rejected = "Rejected";
    public const string Withdrawn = "Withdrawn";

    public const string OpenJob = "Open";
    public const string ClosedJob = "Closed";
    public const string OpenToWork = "OpenToWork";
    public const string HiredCandidate = "Hired";

    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [Applied] = Set(UnderReview, Shortlisted, Rejected),
            [UnderReview] = Set(Shortlisted, InterviewScheduled, Rejected),
            [Shortlisted] = Set(InterviewScheduled, Rejected),
            [InterviewScheduled] = Set(InterviewCompleted, Rejected),
            [InterviewCompleted] = Set(Selected, Rejected),
            [Selected] = Set(OfferReleased, Rejected),
            [OfferReleased] = Set(Hired, Rejected)
        };

    /// <summary>
    /// Returns whether the requested application status change is allowed by the hiring lifecycle.
    /// </summary>
    public static bool CanTransition(string currentStatus, string requestedStatus)
    {
        var current = Normalize(currentStatus);
        var requested = Normalize(requestedStatus);
        return AllowedTransitions.TryGetValue(current, out var allowed) && allowed.Contains(requested);
    }

    /// <summary>
    /// Converts a user supplied status to the canonical lifecycle spelling.
    /// </summary>
    public static string Normalize(string status)
    {
        var match = AllStatuses.FirstOrDefault(x => x.Equals(status?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? status?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Returns whether the status ends the active application lifecycle.
    /// </summary>
    public static bool IsTerminal(string status) =>
        Normalize(status) is Hired or Rejected or Withdrawn;

    public static IReadOnlyList<string> AllStatuses { get; } =
        [Applied, UnderReview, Shortlisted, InterviewScheduled, InterviewCompleted, Selected, OfferReleased, Hired, Rejected, Withdrawn];

    public static IReadOnlyList<string> RejectionReasons { get; } =
        ["SkillsMismatch", "ExperienceMismatch", "LocationMismatch", "CompensationMismatch", "InterviewPerformance", "PositionFilled", "CandidateUnavailable", "Other"];

    public static IReadOnlyList<string> JobCloseReasons { get; } =
        ["AllVacanciesFilled", "HiringPlanChanged", "BudgetUnavailable", "PositionOnHold", "DuplicatePosting", "Expired", "Other"];

    private static IReadOnlySet<string> Set(params string[] values) =>
        new HashSet<string>(values, StringComparer.OrdinalIgnoreCase);
}
