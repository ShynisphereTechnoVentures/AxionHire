using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiHire.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHiringLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CloseReasonCode",
                table: "JobPostings",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CloseReasonText",
                table: "JobPostings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedAt",
                table: "JobPostings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VacancyCount",
                table: "JobPostings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "EmploymentStatus",
                table: "CandidatePassportSnapshots",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "HiredAt",
                table: "CandidatePassportSnapshots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HiredThroughJobApplicationId",
                table: "CandidatePassportSnapshots",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "JobApplicationStatusHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ToStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ChangedByRole = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ChangedByName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ReasonText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Feedback = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobApplicationStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobApplicationStatusHistory_JobApplications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "JobApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobInterviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    Mode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    LocationOrMeetingLink = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    EmployerStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CandidateStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    EmployerFeedback = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CandidateFeedback = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobInterviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobInterviews_JobApplications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "JobApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OfferLetters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SalaryDetails = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    JoiningDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Terms = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    LetterBody = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    Status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ReleasedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CandidateRespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfferLetters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OfferLetters_JobApplications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "JobApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JobApplicationStatusHistory_JobApplicationId_CreatedAt",
                table: "JobApplicationStatusHistory",
                columns: new[] { "JobApplicationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobInterviews_JobApplicationId",
                table: "JobInterviews",
                column: "JobApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OfferLetters_JobApplicationId",
                table: "OfferLetters",
                column: "JobApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OfferLetters_OfferNumber",
                table: "OfferLetters",
                column: "OfferNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobApplicationStatusHistory");

            migrationBuilder.DropTable(
                name: "JobInterviews");

            migrationBuilder.DropTable(
                name: "OfferLetters");

            migrationBuilder.DropColumn(
                name: "CloseReasonCode",
                table: "JobPostings");

            migrationBuilder.DropColumn(
                name: "CloseReasonText",
                table: "JobPostings");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "JobPostings");

            migrationBuilder.DropColumn(
                name: "VacancyCount",
                table: "JobPostings");

            migrationBuilder.DropColumn(
                name: "EmploymentStatus",
                table: "CandidatePassportSnapshots");

            migrationBuilder.DropColumn(
                name: "HiredAt",
                table: "CandidatePassportSnapshots");

            migrationBuilder.DropColumn(
                name: "HiredThroughJobApplicationId",
                table: "CandidatePassportSnapshots");
        }
    }
}
