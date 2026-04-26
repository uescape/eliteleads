using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseG_WebhookEventQueue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WebhookEventQueues",
                columns: table => new
                {
                    WebhookEventQueueId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WebhookConfigId = table.Column<long>(type: "bigint", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LeadDataJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    NextRetryAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebhookEventQueues", x => x.WebhookEventQueueId);
                    table.ForeignKey(
                        name: "FK_WebhookEventQueues_WebhookConfigs_WebhookConfigId",
                        column: x => x.WebhookConfigId,
                        principalTable: "WebhookConfigs",
                        principalColumn: "WebhookId",
                        onDelete: ReferentialAction.Cascade);
                });

            // Index for background job polling: queries Status=Pending where NextRetryAt <= NOW()
            migrationBuilder.CreateIndex(
                name: "IX_WebhookEventQueue_Status_NextRetryAt",
                table: "WebhookEventQueues",
                columns: new[] { "Status", "NextRetryAt" });

            // Index for per-webhook queue lookups
            migrationBuilder.CreateIndex(
                name: "IX_WebhookEventQueue_WebhookConfigId",
                table: "WebhookEventQueues",
                column: "WebhookConfigId");

            // Additional indexes on existing tables (Phase G enhancement)
            // Index to filter active webhooks quickly
            migrationBuilder.CreateIndex(
                name: "IX_WebhookConfigs_IsActive",
                table: "WebhookConfigs",
                column: "IsActive");

            // Index for dashboard log views: per-webhook ordered by creation time
            migrationBuilder.CreateIndex(
                name: "IX_WebhookLogs_WebhookConfigId_CreatedAt",
                table: "WebhookLogs",
                columns: new[] { "WebhookConfigId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "WebhookEventQueues");

            migrationBuilder.DropIndex(
                name: "IX_WebhookConfigs_IsActive",
                table: "WebhookConfigs");

            migrationBuilder.DropIndex(
                name: "IX_WebhookLogs_WebhookConfigId_CreatedAt",
                table: "WebhookLogs");
        }
    }
}
