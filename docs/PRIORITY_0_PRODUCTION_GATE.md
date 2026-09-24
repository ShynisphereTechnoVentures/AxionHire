# Priority 0 production gate

Production approval is pending. The controls below are requirements, not a claim that all release blockers have been resolved. See [SECURITY_REMEDIATION_STATUS.md](SECURITY_REMEDIATION_STATUS.md) for verified changes and outstanding work.

## Release controls

1. AxiForge and AxiHire use versioned EF Core migrations. Legacy databases are adopted safely and receive idempotent compatibility upgrades.
2. Every recruiter-owned candidate note, shortlist, audit, invite, application query, role-fit request and comparison is derived from the authenticated `organization_id`; request-supplied organization identity is not trusted.
3. Candidate global consent and per-organization sharing grants are enforced on list, detail, invite, note, shortlist and verification-link access. Revocation takes effect immediately and revokes outstanding invitations.
4. Production starts only when secret-store/environment values are supplied. Unsafe defaults, blank secrets, localhost databases and known development passwords fail startup.
5. Sensitive passport, analytics, synchronization, recommendation, evidence and internal-event routes require authorization. Demo login data is development-only. Internal event ingestion fails closed when its signing key is absent.
6. `AxiCore.Priority0.Tests` exercises every non-public API endpoint anonymously, checks an explicit public-route allowlist, tests wrong-role denial, comparison ownership/consent, and student entitlement/mentor assignment alongside the existing domain tests. `.github/workflows/security-gate.yml` builds and tests the solution; the workflow must pass on the remote before release.
7. PostgreSQL custom-format dump/restore is validated with `scripts/Test-PostgresBackupRestore.ps1`; restore targets must use the protected `axicore_restore_` prefix.
8. The three-product E2E gate covers AxiPlus role logins/student workflows, signed AxiPlus-to-AxiForge launch and Forge dashboard/catalog, plus AxiHire recruiter/student login, anonymous denial and reversible global/per-organization consent revocation.

## Production secret names

Supply these through the deployment secret store using .NET environment naming (`__`):

- All APIs: `Jwt__Key` and required `ConnectionStrings__...` values.
- AxiPlus/AxiForge: `SignedTokens__SigningKey`.
- AxiHire: `IntegrationEvents__ApiKey`; when AI is enabled, `AI__ApiKey`.
- AxiForge: when Judge0 is enabled, `Judge0__ApiKey`.

Do not place production values in any `appsettings*.json` file.

## Required commands

```powershell
dotnet restore AxiCore.sln
dotnet build AxiCore.sln --no-restore
dotnet test tests/AxiCore.Priority0.Tests/AxiCore.Priority0.Tests.csproj --no-restore
dotnet ef database update --project AxiForge/AxiForge.Infrastructure/AxiForge.Infrastructure.csproj --startup-project AxiForge/AxiForge.API/AxiForge.API.csproj --context AxiForgeDbContext
dotnet ef database update --project AxiHire/AxiHire.Infrastructure/AxiHire.Infrastructure.csproj --startup-project AxiHire/AxiHire.API/AxiHire.API.csproj --context AxiHireDbContext
```

Release is blocked by any non-zero command, unsafe Production startup, failed restore comparison, unauthorized-route success, or consent-revocation visibility.
