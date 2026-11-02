# AxiForge durable submission pipeline

## Implemented

`POST /api/coding/submissions` returns HTTP 202 and a submission ID. The record contains an immutable snapshot and SHA-256 hash of the selected tests plus server-owned execution limits. `RequestId` is an optional per-student idempotency key; reusing it with different code returns 409. Each student can have at most five pending jobs. Unpublished problems, empty suites and full submissions without hidden tests are rejected.

The API-hosted `SubmissionWorker` claims persisted jobs with an atomic database update, executes them through Judge0, and stores the verdict independently of the browser request. Worker leases fence stale completions. Interrupted jobs are reclaimed after lease expiry; transient failures retry at most three attempts. A full Accepted verdict requires every snapshotted test to pass. Sample runs produce `Sample Passed` and do not award progress.

The verdict, unique roadmap-step completion and updated roadmap percentage commit in one transaction. PostgreSQL transaction-scoped advisory locks serialize progress updates per student. AxiPassport reads completed full-run verdicts and excludes samples, pending work and infrastructure failures from coding evidence. It refreshes through the existing passport analytics flow; this change does not introduce a push event or new cross-database write.

Students poll `GET /api/coding/submissions/{id}` using their own credentials. Other students receive 404. Judge tokens, raw provider responses, test snapshots and hidden runtime error output are not exposed through this DTO. The editor polls queued/running submissions and stops polling on navigation; jobs continue in the database.

## Local configuration

Apply the `DurableSubmissionQueue` migration to AxiForgeDb before starting the updated API. Keep other products on the same updated model version.

The worker defaults to enabled. Optional settings:

```json
"SubmissionQueue": {
  "Enabled": true,
  "PollMilliseconds": 1000,
  "JobTimeoutSeconds": 180,
  "LeaseSeconds": 240,
  "MaxAttempts": 3
}
```

Configure `Judge0:Enabled`, `Judge0:BaseUrl`, `Judge0:ApiKey` and `Judge0:ApiKeyHeaderName` for the chosen execution service. Keep credentials in local secrets or deployment secrets. A disabled judge returns `Judge Unavailable`; no fallback pretends to execute code. Language IDs must match the configured service.

Judge requests use server-owned CPU and memory limits, bounded wall time, a 64 KB file limit, 64 processes/threads maximum and `enable_network=false`. At most four cases execute concurrently per worker. HTTP requests have a 20-second timeout. These are requested constraints: the actual judge deployment must enforce isolation and must run separately from application/database hosts. No local code execution or privileged judge container is installed by this change.

Provider protocol: https://ce.judge0.com/ (submission configuration fields).

## Verification and next milestone

Focused tests cover durable snapshots, idempotency, owner-only polling, hidden-output privacy, retries, stale leases, rollback of partial credit and no credit for incomplete/sample runs. A real configured Judge0 deployment still needs an end-to-end run to validate language runtimes and sandbox limits.

Next: Monaco editor, draft recovery, editable sample inputs, richer feedback, and the reviewed original problem library. Contests and external-platform account linking remain subsequent milestones.
