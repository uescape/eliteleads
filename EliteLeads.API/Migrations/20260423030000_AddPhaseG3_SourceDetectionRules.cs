using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseG3_SourceDetectionRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── SourceDetectionRules table ────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "SourceDetectionRules",
                columns: table => new
                {
                    SourceDetectionRuleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MappingId = table.Column<long>(type: "bigint", nullable: false),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    RuleType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Operator = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false, defaultValue: 100),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getutcdate())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getutcdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceDetectionRules", x => x.SourceDetectionRuleId);
                    table.ForeignKey(
                        name: "FK_SourceDetectionRules_SourceMappings_MappingId",
                        column: x => x.MappingId,
                        principalTable: "SourceMappings",
                        principalColumn: "MappingId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SourceDetectionRules_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Index: primary query pattern (rules for a mapping in priority order)
            migrationBuilder.CreateIndex(
                name: "IX_SourceDetectionRule_MappingId_Priority",
                table: "SourceDetectionRules",
                columns: new[] { "MappingId", "Priority", "IsActive" });

            // Index: agency-scoped active rule lookup
            migrationBuilder.CreateIndex(
                name: "IX_SourceDetectionRule_AgencyId_Active",
                table: "SourceDetectionRules",
                columns: new[] { "AgencyId", "IsActive" });

            // ── Lead performance indexes ───────────────────────────────────────
            // Duplicate detection queries use these indexed lookups

            migrationBuilder.CreateIndex(
                name: "IX_Lead_AgencyId_Email",
                table: "Leads",
                columns: new[] { "AgencyId", "Email" });

            migrationBuilder.CreateIndex(
                name: "IX_Lead_AgencyId_Phone",
                table: "Leads",
                columns: new[] { "AgencyId", "Phone" });

            migrationBuilder.CreateIndex(
                name: "IX_Lead_AgencyId_SourceId",
                table: "Leads",
                columns: new[] { "AgencyId", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lead_AgencyId_OwnerId",
                table: "Leads",
                columns: new[] { "AgencyId", "OwnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lead_AgencyId_CreatedAt",
                table: "Leads",
                columns: new[] { "AgencyId", "CreatedAt" });

            // ── ApiKeyAudit usage tracking index ───────────────────────────────
            // Already covered by IX_ApiKeyAudit_KeyId_Timestamp — no additional needed.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Lead indexes
            migrationBuilder.DropIndex(name: "IX_Lead_AgencyId_Email", table: "Leads");
            migrationBuilder.DropIndex(name: "IX_Lead_AgencyId_Phone", table: "Leads");
            migrationBuilder.DropIndex(name: "IX_Lead_AgencyId_SourceId", table: "Leads");
            migrationBuilder.DropIndex(name: "IX_Lead_AgencyId_OwnerId", table: "Leads");
            migrationBuilder.DropIndex(name: "IX_Lead_AgencyId_CreatedAt", table: "Leads");

            // SourceDetectionRules
            migrationBuilder.DropTable(name: "SourceDetectionRules");
        }
    }
}
