# AxiPassport Synchronization and AI Recommendations

## Implemented flow

1. A passport create or update writes the profile and enqueues a durable
   `PassportSignalsChanged` record in `AxiHireDb.IntegrationEvents`.
2. `PassportSynchronizationWorker` claims pending records in batches.
3. The worker refreshes the existing AxiPassport analytics snapshot.
4. The centralized recommendation service hashes the grounded analytics input,
   generates a recommendation, and stores it in `AiRecommendationSnapshots`.
5. Successful records become `Completed`. Failures retry with exponential
   backoff and become `Failed` after five attempts.

External AxiPlus or AxiForge deployments can publish product-change events to:

```http
POST /api/internal/integration-events
X-AxiCore-Event-Key: <IntegrationEvents:ApiKey>
Content-Type: application/json

{
  "eventType": "PracticeSignalsChanged",
  "axiCoreUserId": "00000000-0000-0000-0000-000000000000",
  "sourceProduct": "AxiForge",
  "deduplicationKey": "submission:<submission-id>",
  "data": { "reason": "CodingSubmissionCompleted" }
}
```

Use a stable deduplication key for at-least-once delivery. Duplicate keys return
the existing event ID instead of scheduling duplicate work.

## Operational endpoints

- `POST /api/passport/users/{axiCoreUserId}/synchronize`
- `GET /api/passport/users/{axiCoreUserId}/recommendations?refresh=false`
- `POST /api/internal/integration-events`
- `GET /api/internal/integration-events?take=25`

## AI configuration

The provider is disabled by default. In that state, the platform returns a
deterministic evidence-grounded recommendation and still stores a snapshot.

```json
{
  "AI": {
    "Enabled": true,
    "Endpoint": "https://provider.example/v1",
    "ApiKey": "set-through-a-secret-store",
    "Model": "provider-model-name",
    "TimeoutSeconds": 30,
    "SnapshotTtlMinutes": 360
  },
  "IntegrationEvents": {
    "ApiKey": "set-through-a-secret-store"
  }
}
```

The remote provider must expose an OpenAI-compatible
`POST /chat/completions` endpoint with JSON-object response formatting. Provider
failures degrade to the grounded rules engine and do not block synchronization.

## Production requirements

- Put `AI:ApiKey` and `IntegrationEvents:ApiKey` in the deployment secret store.
- Require a non-empty integration-event key outside local development.
- Monitor `IntegrationEvents` records in `Retry` or `Failed` state.
- Keep product publishers idempotent and use stable event deduplication keys.
