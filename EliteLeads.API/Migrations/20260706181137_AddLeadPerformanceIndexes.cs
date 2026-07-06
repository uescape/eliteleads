using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class AddLeadPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Leads_AgencyId_IsDeleted_CreatedAt",
                table: "Leads",
                columns: new[] { "AgencyId", "IsDeleted", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_AgencyId_IsDeleted_StatusId",
                table: "Leads",
                columns: new[] { "AgencyId", "IsDeleted", "StatusId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Leads_AgencyId_IsDeleted_CreatedAt",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_Leads_AgencyId_IsDeleted_StatusId",
                table: "Leads");
        }
    }
}
