namespace EliteLeads.Application.DTOs;

public class PlatformOverviewDto
{
    public int TotalAgencies { get; set; }
    public int ActiveAgencies { get; set; }
    public int TotalUsers { get; set; }
    public int MonthlyActiveUsers { get; set; }
    public int PublicLeadPoolSize { get; set; }
    public long TotalCreditsInCirculation { get; set; }
}

public class AgencySummaryDto
{
    public long AgencyId { get; set; }
    public string AgencyName { get; set; } = string.Empty;
    public string? PlanName { get; set; }
    public string? SubscriptionStatus { get; set; }
    public int MemberCount { get; set; }
    public int AcquiredLeads { get; set; }
    public long CreditBalance { get; set; }
}

public class AgencyDetailDto
{
    public long AgencyId { get; set; }
    public string AgencyName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public long? SubscriptionPlanId { get; set; }
    public string? PlanName { get; set; }
    public string? SubscriptionStatus { get; set; }
    public DateTime? SubscriptionStart { get; set; }
    public DateTime? SubscriptionEnd { get; set; }
    public int MaxUsers { get; set; }
    public bool IsActive { get; set; }
    public int TotalAcquiredLeads { get; set; }
    public long CreditBalance { get; set; }
    public List<MemberQuotaDto> Members { get; set; } = new();
}

public class MemberQuotaDto
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int LeadQuotaUsed { get; set; }
    public int QuotaLimit { get; set; }
}

public class SubscriptionPlanDto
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
    public bool IsActive { get; set; }
}

public class UpdateSubscriptionPlanDto
{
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
    public bool IsActive { get; set; }
}

public class FieldMaskingConfigDto
{
    public long ConfigId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string MaskingFormat { get; set; } = string.Empty;
    public string? MaskPattern { get; set; }
    public string AppliesToPlans { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class UpsertFieldMaskingConfigDto
{
    public string EntityName { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string MaskingFormat { get; set; } = string.Empty;
    public string? MaskPattern { get; set; }
    public string AppliesToPlans { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class MarketplaceConfigDto
{
    public long ConfigId { get; set; }
    public int CreditsEarnedPerPublish { get; set; }
    public int QuotaBoostPerPublish { get; set; }
    public int CostToAcquireLead { get; set; }
    public decimal MinContributionRatio { get; set; }
    public bool IsMarketplaceEnabled { get; set; }
}

public class UpdateMarketplaceConfigDto
{
    public int CreditsEarnedPerPublish { get; set; }
    public int QuotaBoostPerPublish { get; set; }
    public int CostToAcquireLead { get; set; }
    public decimal MinContributionRatio { get; set; }
    public bool IsMarketplaceEnabled { get; set; }
}

public class UpdateAgencyPlanDto
{
    public long PlanId { get; set; }
}

public class OverrideAgencyQuotaDto
{
    public int NewQuotaUsed { get; set; }
}

public class AdjustAgencyCreditDto
{
    public long Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
}
