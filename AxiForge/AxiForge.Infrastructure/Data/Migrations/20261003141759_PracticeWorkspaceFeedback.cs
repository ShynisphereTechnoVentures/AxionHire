using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiForge.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PracticeWorkspaceFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CaseResultsJson",
                table: "CodingSubmissions",
                type: "text",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "CustomInput",
                table: "CodingSubmissions",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CaseResultsJson",
                table: "CodingSubmissions");

            migrationBuilder.DropColumn(
                name: "CustomInput",
                table: "CodingSubmissions");
        }
    }
}

