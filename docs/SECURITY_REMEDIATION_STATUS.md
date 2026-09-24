# Security remediation status

## Implemented in this change

- All three APIs default to authenticated access. Public exceptions are individually declared and covered by an allowlist test: login/reset/registration, health, certificate and invitation verification, signed launch validation, public job listings, and API-key-protected event ingestion. Development-only documentation and demo logins are absent in the test environment.
- AxiPlus user listing and creation require SuperAdmin. Module/lesson writes and track creation require Admin or SuperAdmin. Raw full lesson reads require content staff roles.
- Student lesson reads, progress writes, live-class links, and module detail access require the student's own identity, active AxiPlus product access, an unlocked assigned module, and billing grace that has not expired. Named-student lesson/module operations restrict mentors to their assigned batches.
- AxiHire raw passport reads/writes and user-ID analytics require Admin. Recruiters/students continue through the consent-checked candidate routes. Comparison verifies job ownership and every requested candidate before scoring.
- Swagger is development-only. Protected Forge catalog requests and Plus lesson/module/live-class clients attach the existing bearer token.
- WebApplicationFactory HTTP regression tests use isolated in-memory databases. Database:InitializeOnStartup defaults to true; tests set it false to avoid migrations and seeding. This setting does not disable authorization.
- CI builds/tests the solution and rejects tracked Data Protection XML key rings.
- Five exposed Data Protection XML files are removed from the Git index, and DataProtectionKeys directories are ignored. Local runtime copies are preserved.

## Additional fixes

- Payments remain disabled at the user's request. Self-service plan changes return 409 and cannot grant access or change billing deadlines.
- Disabled/unconfigured Judge0 and the legacy local grader return Judge Unavailable, never Accepted. Successful sample-only runs persist Sample Passed and cannot count as accepted solutions or roadmap progress.
- New AxiHire passwords use salted PBKDF2-SHA256 (600,000 iterations). Existing salted SHA-256 credentials are verified once and upgraded on successful login.
- Authentication and registration requests are limited to 20 per client IP per five minutes per process. Forwarded headers retain loopback defaults; additional proxy addresses must be listed under ReverseProxy:KnownProxies. This is not distributed throttling or an account lockout system.
- Practice launch tokens carry the shared AxiCore user ID. Forge requires an existing active user and a current Forge entitlement and never creates shadow accounts or grants entitlements from a launch token. Pre-change launches should be regenerated.
- Reset completion validates token signature, purpose, expiry and a password-hash stamp. Changing the password invalidates old reset links; optimistic concurrency prevents simultaneous reuse. Reset/confirmation JWTs cannot serve as API bearer credentials.
- A reset-completion page is available at Forge /reset-password. The Plus recovery page links there when Integrations:AxiForge:BaseUrl is configured. SMTP options are bound from configuration, links are configurable, and disabled delivery returns 503 without printing reset links to logs.
- AxiPlus startup no longer creates/alters Forge or Hire schemas; initialize those databases through their owning APIs or deployment migrations before starting dependent features.
- The curriculum test's old foundation-track name was aligned with the pre-existing Foundation Track rename; existing curriculum and dashboard edits were preserved.

## Production review follow-up: API exception handling

- All three APIs now register shared exception handling and ProblemDetails before their request middleware. Unexpected failures return a generic 500 application/problem+json response with a traceId; exception messages, stack traces and query-string tokens are excluded.
- EF optimistic-concurrency exceptions map to 409 with a reload-and-retry message. This defines the HTTP contract; it does not add concurrency tokens to billing, attendance or approval entities.
- Empty error responses such as 401, 403, 404 and 429 receive ProblemDetails. Existing non-empty business-validation responses retain their contracts. Startup failures and responses already started cannot be rewritten by request exception handling.
- The practice-launch action no longer returns raw exception messages. Original failures remain in server logs, with an additional trace-ID correlation entry.
- Twenty-two HTTP regression cases exercise injected failures in all three APIs, including MVC and minimal handlers, malformed JSON, HTML Accept headers, unchanged success responses and preserved payment-disabled responses.

## Deployment configuration

- Set EmailDelivery__Mode=Smtp, EmailDelivery__FromEmail, EmailDelivery__AppBaseUrl, EmailDelivery__Smtp__Host, EmailDelivery__Smtp__Port, EmailDelivery__Smtp__Username, EmailDelivery__Smtp__Password, and EmailDelivery__Smtp__EnableSsl through the environment/secret store. The app URL must use HTTPS except for loopback development. SMTP delivery has not been tested against a live provider.
- Set Integrations__AxiForge__BaseUrl on the Plus web host for shared-account password recovery.
- Set ReverseProxy__KnownProxies__0, ReverseProxy__KnownProxies__1, etc. to the actual additional proxy IP addresses. Do not trust arbitrary forwarded headers.
- Configure a real Judge0 execution service before enabling grading. Existing accepted submissions and evidence produced by the old placeholder must be audited separately.

## Release blockers and follow-up work

1. **Exposed keys:** removal from the current tree does not remove history or revoke deployed copies. Treat all five keys as compromised. Inventory deployed key stores; stop or drain affected apps; revoke old keys and provision fresh protected key rings outside the checkout; restart and verify old sessions/tokens fail. Coordinate Git history rewriting and force-pushing with repository owners, then require clean clones. No remote history or deployed key store was changed here.
2. **Account audit:** inspect deployed shared identity role assignments for unknown Admin/SuperAdmin users and revoke unauthorized access. No production database audit was performed.
3. **Billing/payments:** payment processing intentionally remains disabled. A verified settlement/webhook implementation is required before enabling plan purchases. Audit existing entitlements and deadlines; this change does not backfill deployed billing records.
4. **Grading:** audit and invalidate any historical inflated evidence/roadmap credit from the old local or sample-only grader. Configure and validate Judge0 before offering verified scoring.
5. **Authentication hardening:** configure and verify SMTP and trusted proxies in deployment; add shared/distributed abuse protection and account lockout where required. JWTs remain in browser storage, and existing login JWTs remain valid until expiry after a password reset. A server-side session/revocation design is still needed.
6. **Identity/schema boundaries:** audit and reconcile pre-existing shadow accounts without discarding their progress. Plus still references Forge/Hire infrastructure for existing features; full API-based product separation and eliminating remaining shared/Plus ad-hoc schema guards are follow-up architecture work.
7. **Broader review:** the original UI, migrations, large-service, performance, and logging concerns have not received a complete audit.

## Validation scope

The HTTP suite tests middleware denial on every registered non-public route, an exact public allowlist, authenticated role boundaries, comparison authorization, and relevant student resource guards. In-memory tests do not establish PostgreSQL migration correctness, deployed proxy behavior, payment correctness, email delivery, or full browser workflow compatibility. A Release build and the complete local test suite must pass; CI itself has not run remotely. Do not infer production readiness from these tests alone.
