using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiHire.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRecruiterOrganizationIsolationAndConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_CandidateShortlistEntries_CandidatePassportSnapshotId_Recru~\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_CandidateShortlistEntries_CandidatePassportSnapshotId_Recrui\";");

            migrationBuilder.AddColumn<Guid>(
                name: "RecruiterOrganizationId",
                table: "CandidateShortlistEntries",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "RecruiterOrganizationId",
                table: "CandidateRecruiterNotes",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "RecruiterOrganizationId",
                table: "CandidateAccessAuditEntries",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "CandidateSharingGrants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePassportSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecruiterOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Scope = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ChangedByCredentialId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSharingGrants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSharingGrants_CandidatePassportSnapshots_Candidate~",
                        column: x => x.CandidatePassportSnapshotId,
                        principalTable: "CandidatePassportSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidateSharingGrants_RecruiterOrganizations_RecruiterOrga~",
                        column: x => x.RecruiterOrganizationId,
                        principalTable: "RecruiterOrganizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateShortlistEntries_CandidatePassportSnapshotId_Recru~",
                table: "CandidateShortlistEntries",
                columns: new[] { "CandidatePassportSnapshotId", "RecruiterOrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateShortlistEntries_RecruiterOrganizationId",
                table: "CandidateShortlistEntries",
                column: "RecruiterOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateRecruiterNotes_RecruiterOrganizationId",
                table: "CandidateRecruiterNotes",
                column: "RecruiterOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateAccessAuditEntries_RecruiterOrganizationId",
                table: "CandidateAccessAuditEntries",
                column: "RecruiterOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSharingGrants_CandidatePassportSnapshotId_Recruite~",
                table: "CandidateSharingGrants",
                columns: new[] { "CandidatePassportSnapshotId", "RecruiterOrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSharingGrants_RecruiterOrganizationId",
                table: "CandidateSharingGrants",
                column: "RecruiterOrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateAccessAuditEntries_RecruiterOrganizations_Recruite~",
                table: "CandidateAccessAuditEntries",
                column: "RecruiterOrganizationId",
                principalTable: "RecruiterOrganizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateRecruiterNotes_RecruiterOrganizations_RecruiterOrg~",
                table: "CandidateRecruiterNotes",
                column: "RecruiterOrganizationId",
                principalTable: "RecruiterOrganizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateShortlistEntries_RecruiterOrganizations_RecruiterO~",
                table: "CandidateShortlistEntries",
                column: "RecruiterOrganizationId",
                principalTable: "RecruiterOrganizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CandidateAccessAuditEntries_RecruiterOrganizations_Recruite~",
                table: "CandidateAccessAuditEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_CandidateRecruiterNotes_RecruiterOrganizations_RecruiterOrg~",
                table: "CandidateRecruiterNotes");

            migrationBuilder.DropForeignKey(
                name: "FK_CandidateShortlistEntries_RecruiterOrganizations_RecruiterO~",
                table: "CandidateShortlistEntries");

            migrationBuilder.DropTable(
                name: "CandidateSharingGrants");

            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_CandidateShortlistEntries_CandidatePassportSnapshotId_Recru~\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_CandidateShortlistEntries_CandidatePassportSnapshotId_Recrui\";");

            migrationBuilder.DropIndex(
                name: "IX_CandidateShortlistEntries_RecruiterOrganizationId",
                table: "CandidateShortlistEntries");

            migrationBuilder.DropIndex(
                name: "IX_CandidateRecruiterNotes_RecruiterOrganizationId",
                table: "CandidateRecruiterNotes");

            migrationBuilder.DropIndex(
                name: "IX_CandidateAccessAuditEntries_RecruiterOrganizationId",
                table: "CandidateAccessAuditEntries");

            migrationBuilder.DropColumn(
                name: "RecruiterOrganizationId",
                table: "CandidateShortlistEntries");

            migrationBuilder.DropColumn(
                name: "RecruiterOrganizationId",
                table: "CandidateRecruiterNotes");

            migrationBuilder.DropColumn(
                name: "RecruiterOrganizationId",
                table: "CandidateAccessAuditEntries");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateShortlistEntries_CandidatePassportSnapshotId_Recru~",
                table: "CandidateShortlistEntries",
                columns: new[] { "CandidatePassportSnapshotId", "RecruiterEmail" });
        }
    }
}
