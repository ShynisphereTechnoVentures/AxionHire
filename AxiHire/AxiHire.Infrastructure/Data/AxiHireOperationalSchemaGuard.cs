using Microsoft.EntityFrameworkCore;

namespace AxiHire.Infrastructure.Data;

public static class AxiHireOperationalSchemaGuard
{
    /// <summary>
    /// Ensures data for AxiHireOperationalSchemaGuard.
    /// </summary>
    public static async Task EnsureAsync(
        AxiHireDbContext context,
        CancellationToken cancellationToken = default)
    {
        if (!context.Database.IsNpgsql()) return;

        await context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "IntegrationEvents" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "EventType" character varying(120) NOT NULL,
                "SubjectId" uuid NOT NULL,
                "PayloadJson" text NOT NULL,
                "DeduplicationKey" character varying(240) NOT NULL,
                "Status" character varying(40) NOT NULL,
                "Attempts" integer NOT NULL,
                "OccurredAt" timestamp with time zone NOT NULL,
                "NextAttemptAt" timestamp with time zone NOT NULL,
                "ProcessedAt" timestamp with time zone NULL,
                "LastError" character varying(2000) NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_IntegrationEvents_DeduplicationKey"
                ON "IntegrationEvents" ("DeduplicationKey");
            CREATE INDEX IF NOT EXISTS "IX_IntegrationEvents_Status_NextAttemptAt"
                ON "IntegrationEvents" ("Status", "NextAttemptAt");

            CREATE TABLE IF NOT EXISTS "AiRecommendationSnapshots" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "CandidatePassportSnapshotId" uuid NOT NULL
                    REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE,
                "AxiCoreUserId" uuid NOT NULL,
                "Provider" character varying(80) NOT NULL,
                "Model" character varying(160) NOT NULL,
                "InputHash" character varying(64) NOT NULL,
                "RecommendationJson" text NOT NULL,
                "GeneratedAt" timestamp with time zone NOT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_AiRecommendationSnapshots_Candidate_GeneratedAt"
                ON "AiRecommendationSnapshots" ("CandidatePassportSnapshotId", "GeneratedAt");
            CREATE INDEX IF NOT EXISTS "IX_AiRecommendationSnapshots_User_InputHash"
                ON "AiRecommendationSnapshots" ("AxiCoreUserId", "InputHash");

            CREATE TABLE IF NOT EXISTS "TalentEvidenceRecords" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "CandidatePassportSnapshotId" uuid NOT NULL REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE,
                "Category" character varying(80) NOT NULL, "CompetencyKey" character varying(120) NOT NULL,
                "Title" character varying(240) NOT NULL, "Detail" text NOT NULL, "EvidenceType" character varying(80) NOT NULL,
                "ConfidenceLevel" character varying(80) NOT NULL, "SourceProduct" character varying(80) NOT NULL,
                "Evaluator" character varying(160) NOT NULL, "Score" integer NULL, "ObservationCount" integer NOT NULL,
                "DurationMinutes" integer NULL, "AttemptCount" integer NULL, "HintsUsed" integer NULL,
                "IntegrityStatus" character varying(80) NOT NULL, "ArtifactUrl" character varying(1000) NOT NULL,
                "MetadataJson" text NOT NULL, "CandidateConsent" boolean NOT NULL, "ObservedAt" timestamp with time zone NOT NULL,
                "ValidUntil" timestamp with time zone NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_TalentEvidenceRecords_Candidate_Category_Competency"
                ON "TalentEvidenceRecords" ("CandidatePassportSnapshotId", "Category", "CompetencyKey");
            """, cancellationToken);
    }
}
