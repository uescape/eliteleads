using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class AddLeadDataEnrichment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LeadAcquisition_AgencyId",
                table: "LeadAcquisition");

            migrationBuilder.AddColumn<string>(
                name: "AddressLine1",
                table: "Leads",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Budget",
                table: "Leads",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompanyName",
                table: "Leads",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Leads",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true,
                defaultValue: "USD");

            migrationBuilder.AddColumn<string>(
                name: "Department",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotCall",
                table: "Leads",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotEmail",
                table: "Leads",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Industry",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastContactedAt",
                table: "Leads",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeadRating",
                table: "Leads",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LeadScore",
                table: "Leads",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LinkedInUrl",
                table: "Leads",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MobilePhone",
                table: "Leads",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "Leads",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferredBy",
                table: "Leads",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Timezone",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TwitterHandle",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UTMCampaign",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UTMMedium",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UTMSource",
                table: "Leads",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "Leads",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "LeadAcquisition",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true,
                defaultValue: "USD");

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedValue",
                table: "LeadAcquisition",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpectedCloseDate",
                table: "LeadAcquisition",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastContactedAt",
                table: "LeadAcquisition",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LostAt",
                table: "LeadAcquisition",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LostReason",
                table: "LeadAcquisition",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextFollowUpAt",
                table: "LeadAcquisition",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Probability",
                table: "LeadAcquisition",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WonAt",
                table: "LeadAcquisition",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LeadTags",
                columns: table => new
                {
                    TagId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadTags", x => x.TagId);
                    table.ForeignKey(
                        name: "FK_LeadTags_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LeadTags_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "LeadAcquisitionTags",
                columns: table => new
                {
                    AcquisitionId = table.Column<long>(type: "bigint", nullable: false),
                    TagId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadAcquisitionTags", x => new { x.AcquisitionId, x.TagId });
                    table.ForeignKey(
                        name: "FK_LeadAcquisitionTags_LeadAcquisition_AcquisitionId",
                        column: x => x.AcquisitionId,
                        principalTable: "LeadAcquisition",
                        principalColumn: "AcquisitionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LeadAcquisitionTags_LeadTags_TagId",
                        column: x => x.TagId,
                        principalTable: "LeadTags",
                        principalColumn: "TagId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_Country",
                table: "Leads",
                columns: new[] { "AgencyId", "Country" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_Industry",
                table: "Leads",
                columns: new[] { "AgencyId", "Industry" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_LeadRating",
                table: "Leads",
                columns: new[] { "AgencyId", "LeadRating" });

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_ExpectedCloseDate",
                table: "LeadAcquisition",
                columns: new[] { "AgencyId", "ExpectedCloseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_NextFollowUpAt",
                table: "LeadAcquisition",
                columns: new[] { "AgencyId", "NextFollowUpAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisitionTags_TagId",
                table: "LeadAcquisitionTags",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadTags_CreatedBy",
                table: "LeadTags",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "UQ_LeadTags_AgencyName",
                table: "LeadTags",
                columns: new[] { "AgencyId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LeadAcquisitionTags");

            migrationBuilder.DropTable(
                name: "LeadTags");

            migrationBuilder.DropIndex(
                name: "IX_Leads_Country",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_Leads_Industry",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_Leads_LeadRating",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_LeadAcquisition_ExpectedCloseDate",
                table: "LeadAcquisition");

            migrationBuilder.DropIndex(
                name: "IX_LeadAcquisition_NextFollowUpAt",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "AddressLine1",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Budget",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "City",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "CompanyName",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Department",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "DoNotCall",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "DoNotEmail",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Industry",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "LastContactedAt",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "LeadRating",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "LeadScore",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "LinkedInUrl",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "MobilePhone",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ReferredBy",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "State",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Timezone",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "TwitterHandle",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "UTMCampaign",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "UTMMedium",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "UTMSource",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "EstimatedValue",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "ExpectedCloseDate",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "LastContactedAt",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "LostAt",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "LostReason",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "NextFollowUpAt",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "Probability",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "WonAt",
                table: "LeadAcquisition");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_AgencyId",
                table: "LeadAcquisition",
                column: "AgencyId");
        }
    }
}
