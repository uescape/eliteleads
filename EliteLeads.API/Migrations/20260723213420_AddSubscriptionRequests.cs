using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SubscriptionRequests",
                columns: table => new
                {
                    SubscriptionRequestId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    RequestedPlanId = table.Column<long>(type: "bigint", nullable: false),
                    RequestedAgencyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReviewedBy = table.Column<long>(type: "bigint", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionRequests", x => x.SubscriptionRequestId);
                    table.ForeignKey(
                        name: "FkSubscriptionRequestsPlan",
                        column: x => x.RequestedPlanId,
                        principalTable: "SubscriptionPlans",
                        principalColumn: "PlanId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FkSubscriptionRequestsReviewer",
                        column: x => x.ReviewedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FkSubscriptionRequestsUser",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionRequests_RequestedPlanId",
                table: "SubscriptionRequests",
                column: "RequestedPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionRequests_ReviewedBy",
                table: "SubscriptionRequests",
                column: "ReviewedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionRequests_Status",
                table: "SubscriptionRequests",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionRequests_UserId_Status",
                table: "SubscriptionRequests",
                columns: new[] { "UserId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubscriptionRequests");
        }
    }
}
