using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseG_ApiKeyAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiKeyAudits",
                columns: table => new
                {
                    ApiKeyAuditId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApiKeyId = table.Column<long>(type: "bigint", nullable: false),
                    RequestTimestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Endpoint = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: false),
                    ResponseTimeMs = table.Column<int>(type: "int", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiKeyAudits", x => x.ApiKeyAuditId);
                    table.ForeignKey(
                        name: "FK_ApiKeyAudits_ApiKeys_ApiKeyId",
                        column: x => x.ApiKeyId,
                        principalTable: "ApiKeys",
                        principalColumn: "ApiKeyId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeyAudit_KeyId_Timestamp",
                table: "ApiKeyAudits",
                columns: new[] { "ApiKeyId", "RequestTimestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeyAudit_Timestamp",
                table: "ApiKeyAudits",
                column: "RequestTimestamp");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ApiKeyAudits");
        }
    }
}
