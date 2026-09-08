using AxiHire.Domain.Entities;

namespace AxiHire.Domain.Policies;

public static class CandidateSharingAccessPolicy
{
    /// <summary>
    /// Determines whether is allowed for CandidateSharingAccessPolicy.
    /// </summary>
    public static bool IsAllowed(bool employerSharingConsent, CandidateSharingGrant? grant, DateTime utcNow) =>
        employerSharingConsent &&
        (grant is null || (grant.IsActive && (!grant.ExpiresAt.HasValue || grant.ExpiresAt > utcNow)));
}
