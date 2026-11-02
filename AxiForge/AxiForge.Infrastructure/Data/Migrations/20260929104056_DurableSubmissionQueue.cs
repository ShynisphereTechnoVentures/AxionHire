using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiForge.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class DurableSubmissionQueue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Attempts",
                table: "CodingSubmissions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "AvailableAt",
                table: "CodingSubmissions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "CodingSubmissions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LeaseExpiresAt",
                table: "CodingSubmissions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LeaseId",
                table: "CodingSubmissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MemoryLimitKb",
                table: "CodingSubmissions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestId",
                table: "CodingSubmissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TestSnapshotHash",
                table: "CodingSubmissions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TestSnapshotJson",
                table: "CodingSubmissions",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "TimeLimitMilliseconds",
                table: "CodingSubmissions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "UseSampleOnly",
                table: "CodingSubmissions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_CodingSubmissions_AccountId_RequestId",
                table: "CodingSubmissions",
                columns: new[] { "AccountId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CodingSubmissions_Status_AvailableAt_SubmittedAt",
                table: "CodingSubmissions",
                columns: new[] { "Status", "AvailableAt", "SubmittedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CodingSubmissions_AccountId_RequestId",
                table: "CodingSubmissions");

            migrationBuilder.DropIndex(
                name: "IX_CodingSubmissions_Status_AvailableAt_SubmittedAt",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "Attempts",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "AvailableAt",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "LeaseExpiresAt",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "LeaseId",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "MemoryLimitKb",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "RequestId",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "TestSnapshotHash",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "TestSnapshotJson",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "TimeLimitMilliseconds",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "UseSampleOnly",
                table: "CodingSubmissions");
        }
    }
}
