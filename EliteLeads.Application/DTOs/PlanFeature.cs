namespace EliteLeads.Application.DTOs;

/// <summary>
/// String constants for plan feature names — used with IPlanEnforcementService.CheckFeatureAsync.
/// </summary>
public static class PlanFeature
{
    public const string Pipeline = "Pipeline";
    public const string ActivityLog = "ActivityLog";
    public const string ExportData = "ExportData";
    public const string Campaigns = "Campaigns";
    public const string Rbac = "Rbac";
    public const string BypassMasking = "BypassMasking";
    public const string Marketplace = "Marketplace";
}
