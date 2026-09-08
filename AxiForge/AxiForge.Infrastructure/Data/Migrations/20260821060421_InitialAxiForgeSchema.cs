using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiForge.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialAxiForgeSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdminAuditEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ActorEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminAuditEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    PassingScore = table.Column<int>(type: "integer", nullable: false),
                    ClassTags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CompanyTags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovalStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SubmittedForApprovalAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    RejectionReason = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CodingProblems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    InputFormat = table.Column<string>(type: "text", nullable: false),
                    OutputFormat = table.Column<string>(type: "text", nullable: false),
                    Constraints = table.Column<string>(type: "text", nullable: false),
                    Examples = table.Column<string>(type: "text", nullable: false),
                    Explanation = table.Column<string>(type: "text", nullable: false),
                    HintsJson = table.Column<string>(type: "text", nullable: false),
                    Difficulty = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Topic = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Tags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ClassTags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CompanyTags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StarterCode = table.Column<string>(type: "text", nullable: false),
                    StarterCodeByLanguage = table.Column<string>(type: "text", nullable: false),
                    ExpectedOutput = table.Column<string>(type: "text", nullable: false),
                    TimeLimitMilliseconds = table.Column<int>(type: "integer", nullable: false, defaultValue: 1000),
                    MemoryLimitKb = table.Column<int>(type: "integer", nullable: false, defaultValue: 262144),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovalStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SubmittedForApprovalAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    RejectionReason = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodingProblems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RoadmapTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Level = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ClassTags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CompanyTags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovalStatus = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SubmittedForApprovalAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    RejectionReason = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoadmapTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaxonomyItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Slug = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxonomyItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentTemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentAttempts_AssessmentTemplates_AssessmentTemplateId",
                        column: x => x.AssessmentTemplateId,
                        principalTable: "AssessmentTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentQuestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentTemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Prompt = table.Column<string>(type: "text", nullable: false),
                    OptionA = table.Column<string>(type: "text", nullable: false),
                    OptionB = table.Column<string>(type: "text", nullable: false),
                    OptionC = table.Column<string>(type: "text", nullable: false),
                    OptionD = table.Column<string>(type: "text", nullable: false),
                    CorrectOption = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentQuestions_AssessmentTemplates_AssessmentTemplateId",
                        column: x => x.AssessmentTemplateId,
                        principalTable: "AssessmentTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CodingProblemBookmarks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProblemId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodingProblemBookmarks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodingProblemBookmarks_CodingProblems_ProblemId",
                        column: x => x.ProblemId,
                        principalTable: "CodingProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CodingSubmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProblemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Language = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    LanguageId = table.Column<int>(type: "integer", nullable: false),
                    SourceCode = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Output = table.Column<string>(type: "text", nullable: false),
                    Error = table.Column<string>(type: "text", nullable: false),
                    RuntimeMilliseconds = table.Column<double>(type: "double precision", nullable: false),
                    MemoryKb = table.Column<int>(type: "integer", nullable: false),
                    Judge0Tokens = table.Column<string>(type: "text", nullable: false),
                    Judge0RawResult = table.Column<string>(type: "text", nullable: false),
                    PassedTests = table.Column<int>(type: "integer", nullable: false),
                    TotalTests = table.Column<int>(type: "integer", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodingSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodingSubmissions_CodingProblems_ProblemId",
                        column: x => x.ProblemId,
                        principalTable: "CodingProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CodingTestCases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProblemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Input = table.Column<string>(type: "text", nullable: false),
                    ExpectedOutput = table.Column<string>(type: "text", nullable: false),
                    IsHidden = table.Column<bool>(type: "boolean", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodingTestCases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodingTestCases_CodingProblems_ProblemId",
                        column: x => x.ProblemId,
                        principalTable: "CodingProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LessonPracticeSets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceLessonId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProblemId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceProduct = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonPracticeSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonPracticeSets_CodingProblems_ProblemId",
                        column: x => x.ProblemId,
                        principalTable: "CodingProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoadmapSteps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapTemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    ProblemId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoadmapSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoadmapSteps_CodingProblems_ProblemId",
                        column: x => x.ProblemId,
                        principalTable: "CodingProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RoadmapSteps_RoadmapTemplates_RoadmapTemplateId",
                        column: x => x.RoadmapTemplateId,
                        principalTable: "RoadmapTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentRoadmaps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapTemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProgressPercentage = table.Column<int>(type: "integer", nullable: false),
                    EnrolledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentRoadmaps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentRoadmaps_RoadmapTemplates_RoadmapTemplateId",
                        column: x => x.RoadmapTemplateId,
                        principalTable: "RoadmapTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentQuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SelectedOption = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentAnswers_AssessmentAttempts_AssessmentAttemptId",
                        column: x => x.AssessmentAttemptId,
                        principalTable: "AssessmentAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AssessmentAnswers_AssessmentQuestions_AssessmentQuestionId",
                        column: x => x.AssessmentQuestionId,
                        principalTable: "AssessmentQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentRoadmapStepProgress",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentRoadmapId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodingSubmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentRoadmapStepProgress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentRoadmapStepProgress_CodingSubmissions_CodingSubmissi~",
                        column: x => x.CodingSubmissionId,
                        principalTable: "CodingSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_StudentRoadmapStepProgress_RoadmapSteps_RoadmapStepId",
                        column: x => x.RoadmapStepId,
                        principalTable: "RoadmapSteps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudentRoadmapStepProgress_StudentRoadmaps_StudentRoadmapId",
                        column: x => x.StudentRoadmapId,
                        principalTable: "StudentRoadmaps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdminAuditEntries_EntityType_EntityId",
                table: "AdminAuditEntries",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentAnswers_AssessmentAttemptId",
                table: "AssessmentAnswers",
                column: "AssessmentAttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentAnswers_AssessmentQuestionId",
                table: "AssessmentAnswers",
                column: "AssessmentQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentAttempts_AccountId",
                table: "AssessmentAttempts",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentAttempts_AssessmentTemplateId",
                table: "AssessmentAttempts",
                column: "AssessmentTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQuestions_AssessmentTemplateId",
                table: "AssessmentQuestions",
                column: "AssessmentTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentTemplates_Slug",
                table: "AssessmentTemplates",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CodingProblemBookmarks_AccountId_ProblemId",
                table: "CodingProblemBookmarks",
                columns: new[] { "AccountId", "ProblemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CodingProblemBookmarks_ProblemId",
                table: "CodingProblemBookmarks",
                column: "ProblemId");

            migrationBuilder.CreateIndex(
                name: "IX_CodingProblems_Slug",
                table: "CodingProblems",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CodingSubmissions_AccountId",
                table: "CodingSubmissions",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CodingSubmissions_ProblemId",
                table: "CodingSubmissions",
                column: "ProblemId");

            migrationBuilder.CreateIndex(
                name: "IX_CodingTestCases_ProblemId",
                table: "CodingTestCases",
                column: "ProblemId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonPracticeSets_ProblemId",
                table: "LessonPracticeSets",
                column: "ProblemId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonPracticeSets_SourceLessonId_ProblemId",
                table: "LessonPracticeSets",
                columns: new[] { "SourceLessonId", "ProblemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoadmapSteps_ProblemId",
                table: "RoadmapSteps",
                column: "ProblemId");

            migrationBuilder.CreateIndex(
                name: "IX_RoadmapSteps_RoadmapTemplateId",
                table: "RoadmapSteps",
                column: "RoadmapTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_RoadmapTemplates_Slug",
                table: "RoadmapTemplates",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentRoadmaps_AccountId_RoadmapTemplateId",
                table: "StudentRoadmaps",
                columns: new[] { "AccountId", "RoadmapTemplateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentRoadmaps_RoadmapTemplateId",
                table: "StudentRoadmaps",
                column: "RoadmapTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentRoadmapStepProgress_CodingSubmissionId",
                table: "StudentRoadmapStepProgress",
                column: "CodingSubmissionId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentRoadmapStepProgress_RoadmapStepId",
                table: "StudentRoadmapStepProgress",
                column: "RoadmapStepId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentRoadmapStepProgress_StudentRoadmapId_RoadmapStepId",
                table: "StudentRoadmapStepProgress",
                columns: new[] { "StudentRoadmapId", "RoadmapStepId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxonomyItems_Type_Slug",
                table: "TaxonomyItems",
                columns: new[] { "Type", "Slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdminAuditEntries");

            migrationBuilder.DropTable(
                name: "AssessmentAnswers");

            migrationBuilder.DropTable(
                name: "CodingProblemBookmarks");

            migrationBuilder.DropTable(
                name: "CodingTestCases");

            migrationBuilder.DropTable(
                name: "LessonPracticeSets");

            migrationBuilder.DropTable(
                name: "StudentRoadmapStepProgress");

            migrationBuilder.DropTable(
                name: "TaxonomyItems");

            migrationBuilder.DropTable(
                name: "AssessmentAttempts");

            migrationBuilder.DropTable(
                name: "AssessmentQuestions");

            migrationBuilder.DropTable(
                name: "CodingSubmissions");

            migrationBuilder.DropTable(
                name: "RoadmapSteps");

            migrationBuilder.DropTable(
                name: "StudentRoadmaps");

            migrationBuilder.DropTable(
                name: "AssessmentTemplates");

            migrationBuilder.DropTable(
                name: "CodingProblems");

            migrationBuilder.DropTable(
                name: "RoadmapTemplates");
        }
    }
}
