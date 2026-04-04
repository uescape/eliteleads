using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EliteLeads.API.Migrations
{
    /// <inheritdoc />
    public partial class PlatformFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AgencyId",
                table: "Users",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LeadQuotaUsed",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubscriptionEnd",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SubscriptionPlanId",
                table: "Users",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubscriptionStart",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubscriptionStatus",
                table: "Users",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AgencyId",
                table: "Leads",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AcquiredAt",
                table: "LeadAcquisition",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AgencyId",
                table: "LeadAcquisition",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CampaignId",
                table: "LeadAcquisition",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PipelineStageId",
                table: "LeadAcquisition",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FieldMaskingConfigs",
                columns: table => new
                {
                    ConfigId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaskingFormat = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaskPattern = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AppliesToPlans = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UpdatedBy = table.Column<long>(type: "bigint", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldMaskingConfigs", x => x.ConfigId);
                    table.ForeignKey(
                        name: "FK_FieldMaskingConfigs_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LeadActivities",
                columns: table => new
                {
                    ActivityId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcquiredLeadId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    ActivityType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadActivities", x => x.ActivityId);
                    table.ForeignKey(
                        name: "FK_LeadActivities_LeadAcquisition_AcquiredLeadId",
                        column: x => x.AcquiredLeadId,
                        principalTable: "LeadAcquisition",
                        principalColumn: "AcquisitionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LeadActivities_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MarketplaceConfigs",
                columns: table => new
                {
                    ConfigId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreditsEarnedPerPublish = table.Column<int>(type: "int", nullable: false),
                    QuotaBoostPerPublish = table.Column<int>(type: "int", nullable: false),
                    CostToAcquireLead = table.Column<int>(type: "int", nullable: false),
                    MinContributionRatio = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    IsMarketplaceEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UpdatedBy = table.Column<long>(type: "bigint", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketplaceConfigs", x => x.ConfigId);
                    table.ForeignKey(
                        name: "FK_MarketplaceConfigs_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SubscriptionPlans",
                columns: table => new
                {
                    PlanId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlanName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PriceMonthly = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    MaxLeads = table.Column<int>(type: "int", nullable: false),
                    MaxUsers = table.Column<int>(type: "int", nullable: false),
                    QuotaResetType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CanUsePipeline = table.Column<bool>(type: "bit", nullable: false),
                    CanUseActivityLog = table.Column<bool>(type: "bit", nullable: false),
                    CanExportData = table.Column<bool>(type: "bit", nullable: false),
                    CanManageCampaigns = table.Column<bool>(type: "bit", nullable: false),
                    CanUseRbac = table.Column<bool>(type: "bit", nullable: false),
                    CanBypassMasking = table.Column<bool>(type: "bit", nullable: false),
                    CanAccessMarketplace = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedBy = table.Column<long>(type: "bigint", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionPlans", x => x.PlanId);
                    table.ForeignKey(
                        name: "FK_SubscriptionPlans_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Agencies",
                columns: table => new
                {
                    AgencyId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OwnerUserId = table.Column<long>(type: "bigint", nullable: false),
                    SubscriptionPlanId = table.Column<long>(type: "bigint", nullable: true),
                    SubscriptionStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SubscriptionStart = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SubscriptionEnd = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaxUsers = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Agencies", x => x.AgencyId);
                    table.ForeignKey(
                        name: "FK_Agencies_SubscriptionPlans_SubscriptionPlanId",
                        column: x => x.SubscriptionPlanId,
                        principalTable: "SubscriptionPlans",
                        principalColumn: "PlanId");
                    table.ForeignKey(
                        name: "FK_Agencies_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campaigns",
                columns: table => new
                {
                    CampaignId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Draft"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campaigns", x => x.CampaignId);
                    table.ForeignKey(
                        name: "FK_Campaigns_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Campaigns_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LeadCreditTransactions",
                columns: table => new
                {
                    TransactionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    UserId = table.Column<long>(type: "bigint", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Credits = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RelatedLeadId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadCreditTransactions", x => x.TransactionId);
                    table.ForeignKey(
                        name: "FK_LeadCreditTransactions_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId");
                    table.ForeignKey(
                        name: "FK_LeadCreditTransactions_Leads_RelatedLeadId",
                        column: x => x.RelatedLeadId,
                        principalTable: "Leads",
                        principalColumn: "LeadId");
                    table.ForeignKey(
                        name: "FK_LeadCreditTransactions_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LeadCreditTransactions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PipelineStages",
                columns: table => new
                {
                    StageId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    StageName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsWon = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsLost = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineStages", x => x.StageId);
                    table.ForeignKey(
                        name: "FK_PipelineStages_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId");
                });

            migrationBuilder.CreateTable(
                name: "CampaignLeads",
                columns: table => new
                {
                    CampaignId = table.Column<long>(type: "bigint", nullable: false),
                    AcquiredLeadId = table.Column<long>(type: "bigint", nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())"),
                    AddedBy = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignLeads", x => new { x.CampaignId, x.AcquiredLeadId });
                    table.ForeignKey(
                        name: "FK_CampaignLeads_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "CampaignId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CampaignLeads_LeadAcquisition_AcquiredLeadId",
                        column: x => x.AcquiredLeadId,
                        principalTable: "LeadAcquisition",
                        principalColumn: "AcquisitionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CampaignLeads_Users_AddedBy",
                        column: x => x.AddedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LeadTasks",
                columns: table => new
                {
                    TaskId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcquiredLeadId = table.Column<long>(type: "bigint", nullable: false),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    CampaignId = table.Column<long>(type: "bigint", nullable: true),
                    AssignedToUserId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Medium"),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadTasks", x => x.TaskId);
                    table.ForeignKey(
                        name: "FK_LeadTasks_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "AgencyId");
                    table.ForeignKey(
                        name: "FK_LeadTasks_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "CampaignId");
                    table.ForeignKey(
                        name: "FK_LeadTasks_LeadAcquisition_AcquiredLeadId",
                        column: x => x.AcquiredLeadId,
                        principalTable: "LeadAcquisition",
                        principalColumn: "AcquisitionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LeadTasks_Users_AssignedToUserId",
                        column: x => x.AssignedToUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeadTasks_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_AgencyId",
                table: "Users",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_SubscriptionPlanId",
                table: "Users",
                column: "SubscriptionPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_AgencyId",
                table: "Leads",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_AgencyId",
                table: "LeadAcquisition",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_CampaignId",
                table: "LeadAcquisition",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadAcquisition_PipelineStageId",
                table: "LeadAcquisition",
                column: "PipelineStageId");

            migrationBuilder.CreateIndex(
                name: "IX_Agencies_OwnerUserId",
                table: "Agencies",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Agencies_SubscriptionPlanId",
                table: "Agencies",
                column: "SubscriptionPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignLeads_AcquiredLeadId",
                table: "CampaignLeads",
                column: "AcquiredLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignLeads_AddedBy",
                table: "CampaignLeads",
                column: "AddedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_AgencyId",
                table: "Campaigns",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_CreatedBy",
                table: "Campaigns",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_FieldMaskingConfigs_UpdatedBy",
                table: "FieldMaskingConfigs",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LeadActivities_AcquiredLeadId",
                table: "LeadActivities",
                column: "AcquiredLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadActivities_UserId",
                table: "LeadActivities",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadCreditTransactions_AgencyId",
                table: "LeadCreditTransactions",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadCreditTransactions_CreatedBy",
                table: "LeadCreditTransactions",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LeadCreditTransactions_RelatedLeadId",
                table: "LeadCreditTransactions",
                column: "RelatedLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadCreditTransactions_UserId",
                table: "LeadCreditTransactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadTasks_AcquiredLeadId",
                table: "LeadTasks",
                column: "AcquiredLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadTasks_AgencyId",
                table: "LeadTasks",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadTasks_AssignedToUserId",
                table: "LeadTasks",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadTasks_CampaignId",
                table: "LeadTasks",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadTasks_CreatedBy",
                table: "LeadTasks",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceConfigs_UpdatedBy",
                table: "MarketplaceConfigs",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PipelineStages_AgencyId",
                table: "PipelineStages",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPlans_UpdatedBy",
                table: "SubscriptionPlans",
                column: "UpdatedBy");

            migrationBuilder.AddForeignKey(
                name: "FK_LeadAcquisition_Agencies_AgencyId",
                table: "LeadAcquisition",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_LeadAcquisition_Campaigns_CampaignId",
                table: "LeadAcquisition",
                column: "CampaignId",
                principalTable: "Campaigns",
                principalColumn: "CampaignId");

            migrationBuilder.AddForeignKey(
                name: "FK_LeadAcquisition_PipelineStages_PipelineStageId",
                table: "LeadAcquisition",
                column: "PipelineStageId",
                principalTable: "PipelineStages",
                principalColumn: "StageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Leads_Agencies_AgencyId",
                table: "Leads",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Agencies_AgencyId",
                table: "Users",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "AgencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_SubscriptionPlans_SubscriptionPlanId",
                table: "Users",
                column: "SubscriptionPlanId",
                principalTable: "SubscriptionPlans",
                principalColumn: "PlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LeadAcquisition_Agencies_AgencyId",
                table: "LeadAcquisition");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadAcquisition_Campaigns_CampaignId",
                table: "LeadAcquisition");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadAcquisition_PipelineStages_PipelineStageId",
                table: "LeadAcquisition");

            migrationBuilder.DropForeignKey(
                name: "FK_Leads_Agencies_AgencyId",
                table: "Leads");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Agencies_AgencyId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_SubscriptionPlans_SubscriptionPlanId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "CampaignLeads");

            migrationBuilder.DropTable(
                name: "FieldMaskingConfigs");

            migrationBuilder.DropTable(
                name: "LeadActivities");

            migrationBuilder.DropTable(
                name: "LeadCreditTransactions");

            migrationBuilder.DropTable(
                name: "LeadTasks");

            migrationBuilder.DropTable(
                name: "MarketplaceConfigs");

            migrationBuilder.DropTable(
                name: "PipelineStages");

            migrationBuilder.DropTable(
                name: "Campaigns");

            migrationBuilder.DropTable(
                name: "Agencies");

            migrationBuilder.DropTable(
                name: "SubscriptionPlans");

            migrationBuilder.DropIndex(
                name: "IX_Users_AgencyId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_SubscriptionPlanId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Leads_AgencyId",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_LeadAcquisition_AgencyId",
                table: "LeadAcquisition");

            migrationBuilder.DropIndex(
                name: "IX_LeadAcquisition_CampaignId",
                table: "LeadAcquisition");

            migrationBuilder.DropIndex(
                name: "IX_LeadAcquisition_PipelineStageId",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "AgencyId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LeadQuotaUsed",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "SubscriptionEnd",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "SubscriptionPlanId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "SubscriptionStart",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "SubscriptionStatus",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AgencyId",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "AcquiredAt",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "AgencyId",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "CampaignId",
                table: "LeadAcquisition");

            migrationBuilder.DropColumn(
                name: "PipelineStageId",
                table: "LeadAcquisition");
        }
    }
}
