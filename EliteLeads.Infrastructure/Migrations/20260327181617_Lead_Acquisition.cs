using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Lead_Acquisition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                table: "Leads",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "LeadAcquisitionAcquisitionId",
                table: "LeadHistory",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LeadAcquisition",
                columns: table => new
                {
                    AcquisitionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeadId = table.Column<long>(type: "bigint", nullable: true),
                    FirstName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompanyId = table.Column<long>(type: "bigint", nullable: true),
                    StatusId = table.Column<long>(type: "bigint", nullable: false),
                    SourceId = table.Column<long>(type: "bigint", nullable: true),
                    OwnerId = table.Column<long>(type: "bigint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CustomFields = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: true),
                    CreatedByNavigationId = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedByNavigationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__LeadAcqu__C9E1B8F3B0F5A7B6", x => x.AcquisitionId);
                    table.ForeignKey(
                        name: "FK_LeadAcquisition_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "CompanyId");
                    table.ForeignKey(
                        name: "FK_LeadAcquisition_LeadSources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "LeadSources",
                        principalColumn: "SourceId");
                    table.ForeignKey(
                        name: "FK_LeadAcquisition_LeadStatuses_StatusId",
                        column: x => x.StatusId,
                        principalTable: "LeadStatuses",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LeadAcquisition_Users_CreatedByNavigationId",
                        column: x => x.CreatedByNavigationId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LeadAcquisition_Users_ModifiedByNavigationId",
                        column: x => x.ModifiedByNavigationId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LeadAcquisition_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LeadAcquisitionHistories",
                columns: table => new
                {
                    HistoryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcquisitionId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChangeTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LeadAcquisitionId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadAcquisitionHistories", x => x.HistoryId);
                    table.ForeignKey(
                        name: "FK_LeadAcquisitionHistories_LeadAcquisition_LeadAcquisitionId",
                        column: x => x.LeadAcquisitionId,
                        principalTable: "LeadAcquisition",
                        principalColumn: "AcquisitionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LeadAcquisitionHistories_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LeadHistory_LeadAcquisitionAcquisitionId",
                table: "LeadHistory",
                column: "LeadAcquisitionAcquisitionId");

            migrationBuilder.CreateIndex(
                name: "IdxLeadAcquisitionCompany",
                table: "LeadAcquisition",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IdxLeadAcquisitionEmail",
                table: "LeadAcquisition",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IdxLeadAcquisitionOwner",
                table: "LeadAcquisition",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IdxLeadAcquisitionPhone",
                table: "LeadAcquisition",
                column: "Phone");

            migrationBuilder.CreateIndex(
                name: "IdxLeadAcquisitionStatus",
                table: "LeadAcquisition",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_CreatedByNavigationId",
                table: "LeadAcquisition",
                column: "CreatedByNavigationId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_ModifiedByNavigationId",
                table: "LeadAcquisition",
                column: "ModifiedByNavigationId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_SourceId",
                table: "LeadAcquisition",
                column: "SourceId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisitionHistories_ChangedByUserId",
                table: "LeadAcquisitionHistories",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisitionHistories_LeadAcquisitionId",
                table: "LeadAcquisitionHistories",
                column: "LeadAcquisitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_LeadHistory_LeadAcquisition_LeadAcquisitionAcquisitionId",
                table: "LeadHistory",
                column: "LeadAcquisitionAcquisitionId",
                principalTable: "LeadAcquisition",
                principalColumn: "AcquisitionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LeadHistory_LeadAcquisition_LeadAcquisitionAcquisitionId",
                table: "LeadHistory");

            migrationBuilder.DropTable(
                name: "LeadAcquisitionHistories");

            migrationBuilder.DropTable(
                name: "LeadAcquisition");

            migrationBuilder.DropIndex(
                name: "IX_LeadHistory_LeadAcquisitionAcquisitionId",
                table: "LeadHistory");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "LeadAcquisitionAcquisitionId",
                table: "LeadHistory");
        }
    }
}
