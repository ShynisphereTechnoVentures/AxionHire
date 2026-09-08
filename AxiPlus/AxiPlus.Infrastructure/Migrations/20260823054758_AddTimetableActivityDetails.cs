using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiPlus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTimetableActivityDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActivityType",
                table: "BatchTimetableEntries",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Class");

            migrationBuilder.AddColumn<string>(
                name: "Format",
                table: "BatchTimetableEntries",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Purpose",
                table: "BatchTimetableEntries",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActivityType",
                table: "BatchTimetableEntries");

            migrationBuilder.DropColumn(
                name: "Format",
                table: "BatchTimetableEntries");

            migrationBuilder.DropColumn(
                name: "Purpose",
                table: "BatchTimetableEntries");
        }
    }
}
