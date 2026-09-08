using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiHire.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CorrectHiringLifecycleDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "JobPostings"
                SET "VacancyCount" = 1
                WHERE "VacancyCount" <= 0;

                UPDATE "CandidatePassportSnapshots"
                SET "EmploymentStatus" = 'OpenToWork'
                WHERE "EmploymentStatus" IS NULL OR btrim("EmploymentStatus") = '';
                """);

            migrationBuilder.AlterColumn<int>(
                name: "VacancyCount",
                table: "JobPostings",
                type: "integer",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "EmploymentStatus",
                table: "CandidatePassportSnapshots",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "OpenToWork",
                oldClrType: typeof(string),
                oldType: "character varying(80)",
                oldMaxLength: 80);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "VacancyCount",
                table: "JobPostings",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "EmploymentStatus",
                table: "CandidatePassportSnapshots",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(80)",
                oldMaxLength: 80,
                oldDefaultValue: "OpenToWork");
        }
    }
}
