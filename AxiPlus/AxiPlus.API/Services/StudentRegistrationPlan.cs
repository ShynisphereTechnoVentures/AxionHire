using AxiCore.Identity;

namespace AxiPlus.API.Services;

public sealed record StudentRegistrationPlan(
    string Code,
    string Name,
    string Description,
    decimal MonthlyFee,
    bool IncludesAxiPlus,
    bool IncludesAxiForge,
    IReadOnlyList<string> Features)
{
    public static IReadOnlyList<StudentRegistrationPlan> All { get; } =
    [
        new(
            "basic",
            "Basic",
            "Coding practice only. AxiForge is active and AxiPlus training stays inactive until upgrade.",
            999,
            false,
            true,
            [
                "AxiForge coding practice",
                "Coding dashboard access",
                "AxiPassport profile created",
                "AxiPlus upgrade available"
            ]),
        new(
            "training",
            "Training",
            "AxiPlus training access with track, batch, modules, lessons, support, and notifications.",
            2999,
            true,
            false,
            [
                "AxiPlus LMS access",
                "Track and batch allocation",
                "Lessons and module progress",
                "Support and notifications"
            ]),
        new(
            "premium",
            "Premium",
            "Full access to AxiPlus training and AxiForge coding practice.",
            4999,
            true,
            true,
            [
                "Everything in Training",
                "AxiForge coding practice",
                "Placement readiness profile",
                "Priority learning support"
            ])
    ];

    /// <summary>
    /// Retrieves product statuses for StudentRegistrationPlan.
    /// </summary>
    public IReadOnlyDictionary<string, string> GetProductStatuses()
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [AxiCoreProductCodes.AxiPlus] = IncludesAxiPlus
                ? AxiCoreProductAccessStatuses.Active
                : AxiCoreProductAccessStatuses.Inactive,
            [AxiCoreProductCodes.AxiForge] = IncludesAxiForge
                ? AxiCoreProductAccessStatuses.Active
                : AxiCoreProductAccessStatuses.Inactive
        };
    }

    /// <summary>
    /// Finds data for StudentRegistrationPlan.
    /// </summary>
    public static StudentRegistrationPlan? Find(string? code)
    {
        return All.FirstOrDefault(x =>
            x.Code.Equals(
                string.IsNullOrWhiteSpace(code) ? "basic" : code.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }
}
