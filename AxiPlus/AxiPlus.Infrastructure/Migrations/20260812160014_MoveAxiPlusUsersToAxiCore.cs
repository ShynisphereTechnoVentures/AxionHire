using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AxiPlus.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveAxiPlusUsersToAxiCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The startup migration copies local AxiPlus users to AxiCore before
            // removing the physical tables. This EF migration updates the model snapshot only.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Local AxiPlus users are intentionally not recreated after migration to AxiCore.
        }
    }
}
