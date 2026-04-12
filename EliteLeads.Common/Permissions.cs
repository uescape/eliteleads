// EliteLeads.Common/Permissions.cs
namespace EliteLeads.Common;

public static class Permissions
{
    // Lead Center
    public const string ViewLeads           = "leads.view";
    public const string ManageLeads         = "leads.manage";
    public const string AssignLeads         = "leads.assign";
    public const string ImportLeads         = "leads.import";

    // Campaigns
    public const string ViewCampaigns       = "campaigns.view";
    public const string ManageCampaigns     = "campaigns.manage";

    // Tasks
    public const string ViewTasks           = "tasks.view";
    public const string ManageTasks         = "tasks.manage";
    public const string AssignTasks         = "tasks.assign";

    // Reports
    public const string ViewReports         = "reports.view";
    public const string ViewAgencyReport    = "reports.agency";

    // Admin
    public const string ManageUsers         = "admin.users";
    public const string ManageRoles         = "admin.roles";
    public const string ManageConfig        = "admin.config";
    public const string ViewAuditTrail      = "admin.audit";

    // Data
    public const string ManageIntegrations  = "data.integrations";

    // Platform (SuperAdmin only)
    public const string ManagePlatform      = "platform.manage";
    public const string ManageAgencies      = "platform.agencies";
    public const string UploadPlatformLeads = "platform.leads.upload";
    public const string ManageSubscriptions = "platform.subscriptions";

    // Returns all defined permission values via reflection
    public static IEnumerable<string> All() =>
        typeof(Permissions)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);
}
