using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class Add_Phase_G_Entity_Configurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApiKeys_Agencies_AgencyId",
                table: "ApiKeys");

            migrationBuilder.DropForeignKey(
                name: "FK_OutboundCredentials_Agencies_AgencyId",
                table: "OutboundCredentials");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceMappings_Agencies_AgencyId",
                table: "SourceMappings");

            migrationBuilder.DropForeignKey(
                name: "FK_WebhookLogs_WebhookConfigs_WebhookConfigId",
                table: "WebhookLogs");

            migrationBuilder.DropIndex(
                name: "IX_WebhookLog_Direction",
                table: "WebhookLogs");

            migrationBuilder.DropIndex(
                name: "IX_WebhookLog_EventType",
                table: "WebhookLogs");

            migrationBuilder.DropIndex(
                name: "IX_WebhookLogs_WebhookConfigId",
                table: "WebhookLogs");

            migrationBuilder.DropIndex(
                name: "IX_WebhookConfig_AgencyUser",
                table: "WebhookConfigs");

            migrationBuilder.DropIndex(
                name: "IX_OutboundCredential_AgencyService",
                table: "OutboundCredentials");

            migrationBuilder.DropIndex(
                name: "IX_ApiKey_AgencyUser",
                table: "ApiKeys");

            migrationBuilder.DropIndex(
                name: "IX_ApiKey_KeyHash",
                table: "ApiKeys");

            migrationBuilder.RenameIndex(
                name: "IX_WebhookLog_AgencyUserTime",
                table: "WebhookLogs",
                newName: "IX_WebhookLog_Agency_User_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_SourceMapping_AgencyType",
                table: "SourceMappings",
                newName: "IX_SourceMappings_Agency_Type");

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                table: "WebhookLogs",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                table: "WebhookLogs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Direction",
                table: "WebhookLogs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<string>(
                name: "Url",
                table: "WebhookConfigs",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Secret",
                table: "WebhookConfigs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "SourceMappings",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<string>(
                name: "MappingType",
                table: "SourceMappings",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "ServiceName",
                table: "OutboundCredentials",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "OutboundCredentials",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: true);

            migrationBuilder.AddColumn<long>(
                name: "AgencyId",
                table: "ImportLogs",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ColumnMapId",
                table: "ImportLogs",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FilePath",
                table: "ImportLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "ImportLogs",
                type: "bit",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "KeyPrefix",
                table: "ApiKeys",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(8)",
                oldMaxLength: 8);

            migrationBuilder.AlterColumn<string>(
                name: "KeyName",
                table: "ApiKeys",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<string>(
                name: "KeyHash",
                table: "ApiKeys",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.CreateTable(
                name: "ApiConnectors",
                columns: table => new
                {
                    ConnectorId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AuthType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CredentialEncrypted = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HeadersJson = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())"),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiConnectors", x => x.ConnectorId);
                    table.ForeignKey(
                        name: "FK_ApiConnectors_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApiConnectors_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FetchRateLimitConfigs",
                columns: table => new
                {
                    ConfigId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    FetchesPerDay = table.Column<int>(type: "int", nullable: false, defaultValue: 10),
                    FetchesPerWeek = table.Column<int>(type: "int", nullable: false, defaultValue: 50),
                    FetchesPerMonth = table.Column<int>(type: "int", nullable: false, defaultValue: 200),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FetchRateLimitConfigs", x => x.ConfigId);
                    table.ForeignKey(
                        name: "FK_FetchRateLimitConfigs_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FetchLogs",
                columns: table => new
                {
                    LogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    ConnectorId = table.Column<long>(type: "bigint", nullable: false),
                    RecordsFetched = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Success = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    FetchedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FetchLogs", x => x.LogId);
                    table.ForeignKey(
                        name: "FK_FetchLogs_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FetchLogs_ApiConnectors_ConnectorId",
                        column: x => x.ConnectorId,
                        principalTable: "ApiConnectors",
                        principalColumn: "ConnectorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FetchLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WebhookLog_WebhookId_CreatedAt",
                table: "WebhookLogs",
                columns: new[] { "WebhookConfigId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WebhookConfig_Active_Agency_User",
                table: "WebhookConfigs",
                columns: new[] { "IsActive", "IsDeleted", "AgencyId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_WebhookConfigs_AgencyId",
                table: "WebhookConfigs",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboundCredentials_Agency_User",
                table: "OutboundCredentials",
                columns: new[] { "AgencyId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportLogs_AgencyId",
                table: "ImportLogs",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportLogs_ColumnMapId",
                table: "ImportLogs",
                column: "ColumnMapId");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_Agency_Active",
                table: "ApiKeys",
                columns: new[] { "AgencyId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_KeyPrefix",
                table: "ApiKeys",
                column: "KeyPrefix");

            migrationBuilder.CreateIndex(
                name: "IX_ApiConnector_Agency_User_IsDeleted",
                table: "ApiConnectors",
                columns: new[] { "AgencyId", "UserId", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_ApiConnectors_UserId",
                table: "ApiConnectors",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FetchLog_Agency_Connector_FetchedAt",
                table: "FetchLogs",
                columns: new[] { "AgencyId", "ConnectorId", "FetchedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FetchLogs_ConnectorId",
                table: "FetchLogs",
                column: "ConnectorId");

            migrationBuilder.CreateIndex(
                name: "IX_FetchLogs_UserId",
                table: "FetchLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FetchRateLimitConfig_Agency",
                table: "FetchRateLimitConfigs",
                column: "AgencyId",
                unique: true,
                filter: "[AgencyId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_ApiKeys_Agencies_AgencyId",
                table: "ApiKeys",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ImportLogs_Agencies_AgencyId",
                table: "ImportLogs",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_ImportLogs_SourceMappings_ColumnMapId",
                table: "ImportLogs",
                column: "ColumnMapId",
                principalTable: "SourceMappings",
                principalColumn: "MappingId");

            migrationBuilder.AddForeignKey(
                name: "FK_OutboundCredentials_Agencies_AgencyId",
                table: "OutboundCredentials",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceMappings_Agencies_AgencyId",
                table: "SourceMappings",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WebhookLogs_WebhookConfigs_WebhookConfigId",
                table: "WebhookLogs",
                column: "WebhookConfigId",
                principalTable: "WebhookConfigs",
                principalColumn: "WebhookId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApiKeys_Agencies_AgencyId",
                table: "ApiKeys");

            migrationBuilder.DropForeignKey(
                name: "FK_ImportLogs_Agencies_AgencyId",
                table: "ImportLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_ImportLogs_SourceMappings_ColumnMapId",
                table: "ImportLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_OutboundCredentials_Agencies_AgencyId",
                table: "OutboundCredentials");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceMappings_Agencies_AgencyId",
                table: "SourceMappings");

            migrationBuilder.DropForeignKey(
                name: "FK_WebhookLogs_WebhookConfigs_WebhookConfigId",
                table: "WebhookLogs");

            migrationBuilder.DropTable(
                name: "FetchLogs");

            migrationBuilder.DropTable(
                name: "FetchRateLimitConfigs");

            migrationBuilder.DropTable(
                name: "ApiConnectors");

            migrationBuilder.DropIndex(
                name: "IX_WebhookLog_WebhookId_CreatedAt",
                table: "WebhookLogs");

            migrationBuilder.DropIndex(
                name: "IX_WebhookConfig_Active_Agency_User",
                table: "WebhookConfigs");

            migrationBuilder.DropIndex(
                name: "IX_WebhookConfigs_AgencyId",
                table: "WebhookConfigs");

            migrationBuilder.DropIndex(
                name: "IX_OutboundCredentials_Agency_User",
                table: "OutboundCredentials");

            migrationBuilder.DropIndex(
                name: "IX_ImportLogs_AgencyId",
                table: "ImportLogs");

            migrationBuilder.DropIndex(
                name: "IX_ImportLogs_ColumnMapId",
                table: "ImportLogs");

            migrationBuilder.DropIndex(
                name: "IX_ApiKeys_Agency_Active",
                table: "ApiKeys");

            migrationBuilder.DropIndex(
                name: "IX_ApiKeys_KeyPrefix",
                table: "ApiKeys");

            migrationBuilder.DropColumn(
                name: "AgencyId",
                table: "ImportLogs");

            migrationBuilder.DropColumn(
                name: "ColumnMapId",
                table: "ImportLogs");

            migrationBuilder.DropColumn(
                name: "FilePath",
                table: "ImportLogs");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "ImportLogs");

            migrationBuilder.RenameIndex(
                name: "IX_WebhookLog_Agency_User_CreatedAt",
                table: "WebhookLogs",
                newName: "IX_WebhookLog_AgencyUserTime");

            migrationBuilder.RenameIndex(
                name: "IX_SourceMappings_Agency_Type",
                table: "SourceMappings",
                newName: "IX_SourceMapping_AgencyType");

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                table: "WebhookLogs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                table: "WebhookLogs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Direction",
                table: "WebhookLogs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "Url",
                table: "WebhookConfigs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2048)",
                oldMaxLength: 2048);

            migrationBuilder.AlterColumn<string>(
                name: "Secret",
                table: "WebhookConfigs",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "SourceMappings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MappingType",
                table: "SourceMappings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "ServiceName",
                table: "OutboundCredentials",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "OutboundCredentials",
                type: "bit",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AlterColumn<string>(
                name: "KeyPrefix",
                table: "ApiKeys",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "KeyName",
                table: "ApiKeys",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "KeyHash",
                table: "ApiKeys",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookLog_Direction",
                table: "WebhookLogs",
                column: "Direction");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookLog_EventType",
                table: "WebhookLogs",
                column: "EventType");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookLogs_WebhookConfigId",
                table: "WebhookLogs",
                column: "WebhookConfigId");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookConfig_AgencyUser",
                table: "WebhookConfigs",
                columns: new[] { "AgencyId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_OutboundCredential_AgencyService",
                table: "OutboundCredentials",
                columns: new[] { "AgencyId", "ServiceName" });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_AgencyUser",
                table: "ApiKeys",
                columns: new[] { "AgencyId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_KeyHash",
                table: "ApiKeys",
                column: "KeyHash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ApiKeys_Agencies_AgencyId",
                table: "ApiKeys",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OutboundCredentials_Agencies_AgencyId",
                table: "OutboundCredentials",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceMappings_Agencies_AgencyId",
                table: "SourceMappings",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WebhookLogs_WebhookConfigs_WebhookConfigId",
                table: "WebhookLogs",
                column: "WebhookConfigId",
                principalTable: "WebhookConfigs",
                principalColumn: "WebhookId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
