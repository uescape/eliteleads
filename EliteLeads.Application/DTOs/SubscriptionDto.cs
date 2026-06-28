namespace EliteLeads.Application.DTOs;

public class UpgradePromptDto
{
    public string CurrentPlan { get; set; } = string.Empty;
    public int? QuotaUsed { get; set; }
    public int? QuotaMax { get; set; }
    public string? Feature { get; set; }
    public string UpgradeMessage { get; set; } = string.Empty;
}

public class PlanInfoDto
{
    public long PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public decimal PriceMonthly { get; set; }
    public int MaxLeads { get; set; }
    public int MaxUsers { get; set; }
    public string QuotaResetType { get; set; } = string.Empty;
    public bool CanUsePipeline { get; set; }
    public bool CanUseActivityLog { get; set; }
    public bool CanExportData { get; set; }
    public bool CanManageCampaigns { get; set; }
    public bool CanUseRbac { get; set; }
    public bool CanBypassMasking { get; set; }
    public bool CanAccessMarketplace { get; set; }

    // Runtime usage fields
    public int LeadQuotaUsed { get; set; }
    public bool IsUnlimited => MaxLeads == -1;
}
