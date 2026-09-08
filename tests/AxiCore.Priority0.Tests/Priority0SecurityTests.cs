using AxiCore.Security;
using AxiHire.Domain.Entities;
using AxiHire.Domain.Policies;
using AxiHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiCore.Priority0.Tests;

public sealed class Priority0SecurityTests
{
    [Fact]
    public void Production_rejects_missing_or_known_default_secrets()
    {
        Assert.Throws<InvalidOperationException>(() => ProductionSecretGuard.Validate(true,
            ("Jwt:Key", "", 48),
            ("Database", "Host=localhost;Password=postgres", 20)));
    }

    [Fact]
    public void Non_production_allows_local_development_values() =>
        ProductionSecretGuard.Validate(false, ("Jwt:Key", "local", 48));

    [Fact]
    public void Revoked_or_expired_sharing_is_denied_immediately()
    {
        var now = DateTime.UtcNow;
        Assert.False(CandidateSharingAccessPolicy.IsAllowed(false, null, now));
        Assert.False(CandidateSharingAccessPolicy.IsAllowed(true, new CandidateSharingGrant { IsActive = false }, now));
        Assert.False(CandidateSharingAccessPolicy.IsAllowed(true, new CandidateSharingGrant { IsActive = true, ExpiresAt = now.AddSeconds(-1) }, now));
        Assert.True(CandidateSharingAccessPolicy.IsAllowed(true, new CandidateSharingGrant { IsActive = true, ExpiresAt = now.AddMinutes(1) }, now));
    }

    [Fact]
    public void Recruiter_owned_records_are_scoped_and_shortlist_is_unique_per_organization()
    {
        var options = new DbContextOptionsBuilder<AxiHireDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new AxiHireDbContext(options);
        var model = context.Model;

        AssertOrganizationForeignKey<CandidateRecruiterNote>(model);
        AssertOrganizationForeignKey<CandidateShortlistEntry>(model);
        AssertOrganizationForeignKey<CandidateAccessAuditEntry>(model);

        var shortlist = model.FindEntityType(typeof(CandidateShortlistEntry))!;
        Assert.Contains(shortlist.GetIndexes(), index => index.IsUnique && index.Properties.Select(x => x.Name).SequenceEqual(
            new[] { nameof(CandidateShortlistEntry.CandidatePassportSnapshotId), nameof(CandidateShortlistEntry.RecruiterOrganizationId) }));
    }

    private static void AssertOrganizationForeignKey<TEntity>(Microsoft.EntityFrameworkCore.Metadata.IModel model)
    {
        var entity = model.FindEntityType(typeof(TEntity))!;
        Assert.Contains(entity.GetForeignKeys(), foreignKey => foreignKey.Properties.Any(x => x.Name == "RecruiterOrganizationId") &&
            foreignKey.PrincipalEntityType.ClrType == typeof(RecruiterOrganization));
    }
}
