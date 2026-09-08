using AxiForge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiForge.Infrastructure.Data.Migrations;

[DbContext(typeof(AxiForgeDbContext))]
[Migration("20260821062000_LegacySchemaCompatibility")]
public sealed class LegacySchemaCompatibility : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "HintsJson" text NOT NULL DEFAULT '[]';
            ALTER TABLE "AssessmentAttempts" ADD COLUMN IF NOT EXISTS "ExpiresAt" timestamp with time zone;
            UPDATE "AssessmentAttempts" SET "ExpiresAt" = "StartedAt" + interval '60 minutes' WHERE "ExpiresAt" IS NULL;
            ALTER TABLE "AssessmentAttempts" ALTER COLUMN "ExpiresAt" SET NOT NULL;
            ALTER TABLE "RoadmapSteps" ADD COLUMN IF NOT EXISTS "ProblemId" uuid NULL;

            CREATE TABLE IF NOT EXISTS "CodingProblemBookmarks" (
                "Id" uuid NOT NULL,
                "AccountId" uuid NOT NULL,
                "ProblemId" uuid NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_CodingProblemBookmarks" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_CodingProblemBookmarks_CodingProblems_ProblemId" FOREIGN KEY ("ProblemId") REFERENCES "CodingProblems" ("Id") ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_CodingProblemBookmarks_AccountId_ProblemId" ON "CodingProblemBookmarks" ("AccountId", "ProblemId");
            CREATE INDEX IF NOT EXISTS "IX_CodingProblemBookmarks_ProblemId" ON "CodingProblemBookmarks" ("ProblemId");

            CREATE TABLE IF NOT EXISTS "StudentRoadmapStepProgress" (
                "Id" uuid NOT NULL,
                "StudentRoadmapId" uuid NOT NULL,
                "RoadmapStepId" uuid NOT NULL,
                "CodingSubmissionId" uuid NULL,
                "CompletedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_StudentRoadmapStepProgress" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_StudentRoadmapStepProgress_StudentRoadmaps_StudentRoadmapId" FOREIGN KEY ("StudentRoadmapId") REFERENCES "StudentRoadmaps" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_StudentRoadmapStepProgress_RoadmapSteps_RoadmapStepId" FOREIGN KEY ("RoadmapStepId") REFERENCES "RoadmapSteps" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_StudentRoadmapStepProgress_CodingSubmissions_CodingSubmissionId" FOREIGN KEY ("CodingSubmissionId") REFERENCES "CodingSubmissions" ("Id") ON DELETE SET NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_StudentRoadmapStepProgress_StudentRoadmapId_RoadmapStepId" ON "StudentRoadmapStepProgress" ("StudentRoadmapId", "RoadmapStepId");
            CREATE INDEX IF NOT EXISTS "IX_StudentRoadmapStepProgress_RoadmapStepId" ON "StudentRoadmapStepProgress" ("RoadmapStepId");
            CREATE INDEX IF NOT EXISTS "IX_StudentRoadmapStepProgress_CodingSubmissionId" ON "StudentRoadmapStepProgress" ("CodingSubmissionId");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Compatibility migrations are intentionally forward-only to protect legacy production data.
    }
}
