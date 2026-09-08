using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiPlus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLessonPrerequisiteInstructor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                WITH primary_track AS (
                    SELECT "ModuleId", "TrackName", "BatchPrefix"
                    FROM (
                        SELECT
                            tm."ModuleId",
                            t."Name" AS "TrackName",
                            t."BatchPrefix",
                            row_number() OVER (
                                PARTITION BY tm."ModuleId"
                                ORDER BY CASE WHEN t."Priority" = 0 THEN 2147483647 ELSE t."Priority" END, t."Name"
                            ) AS rn
                        FROM "TrackModules" tm
                        INNER JOIN "Tracks" t ON t."Id" = tm."TrackId"
                    ) ranked_tracks
                    WHERE rn = 1
                ),
                lesson_base AS (
                    SELECT
                        l."Id",
                        upper(
                            coalesce(
                                nullif(left(regexp_replace(coalesce(trim(trailing '-' FROM pt."BatchPrefix"), ''), '[^A-Za-z0-9]', '', 'g'), 6), ''),
                                nullif(left(regexp_replace(coalesce(pt."TrackName", ''), '[^A-Za-z0-9]', '', 'g'), 4), ''),
                                'TRK'
                            ) || '-' ||
                            coalesce(
                                nullif(
                                    CASE
                                        WHEN array_length(words.module_words, 1) > 1 THEN
                                            left((
                                                SELECT string_agg(left(word, 1), '')
                                                FROM unnest(words.module_words) AS word
                                            ), 4)
                                        ELSE left(regexp_replace(coalesce(m."Title", ''), '[^A-Za-z0-9]', '', 'g'), 4)
                                    END,
                                    ''
                                ),
                                'LES'
                            ) || '-' ||
                            lpad(greatest(l."Order", 1)::text, 2, '0')
                        ) AS "BaseCode"
                    FROM "Lessons" l
                    INNER JOIN "Modules" m ON m."Id" = l."ModuleId"
                    LEFT JOIN primary_track pt ON pt."ModuleId" = m."Id"
                    LEFT JOIN LATERAL (
                        SELECT array_agg(word) AS module_words
                        FROM regexp_split_to_table(coalesce(m."Title", ''), '[[:space:]]+') AS word
                        WHERE word <> ''
                    ) words ON true
                ),
                lesson_codes AS (
                    SELECT
                        "Id",
                        CASE
                            WHEN count(*) OVER (PARTITION BY "BaseCode") = 1 THEN "BaseCode"
                            ELSE "BaseCode" || '-' || row_number() OVER (PARTITION BY "BaseCode" ORDER BY "Id")::text
                        END AS "GeneratedCode"
                    FROM lesson_base
                )
                UPDATE "Lessons" l
                SET "LessonCode" = lesson_codes."GeneratedCode"
                FROM lesson_codes
                WHERE l."Id" = lesson_codes."Id";
                """);

            migrationBuilder.DropColumn(
                name: "InstructorUserId",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "PrerequisiteLessonId",
                table: "Lessons");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "InstructorUserId",
                table: "Lessons",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PrerequisiteLessonId",
                table: "Lessons",
                type: "uuid",
                nullable: true);
        }
    }
}
