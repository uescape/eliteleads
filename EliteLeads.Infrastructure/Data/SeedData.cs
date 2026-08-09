using EliteLeads.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EliteLeads.Infrastructure.Data;

public static class SeedData
{
    public static async Task EnsureSeedDataAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var context = services.GetRequiredService<EliteLeadsDbContext>();

        await SeedLookupsAsync(context);
        await SeedSubscriptionPlansAsync(context);
        await SeedPipelineStagesAsync(context);
        await SeedMarketplaceConfigAsync(context);
        await SeedFieldMaskingConfigAsync(context);
        await SeedMenusAsync(context);
        await EnsureAgencyDashboardMenuAsync(context, roleManager);
        await EnsureAgencySettingsMenuAsync(context, roleManager);
        await EnsureAgencyMembersMenuAsync(context, roleManager);
        await EnsureLeadInboxMenuAsync(context, roleManager);
        await EnsureMarketplaceMenuAsync(context, roleManager);

        var requiredRoles = new[] { "Admin", "Sales Manager", "Sales Rep", "Viewer" };

        bool allExist = true;
        foreach (var r in requiredRoles)
        {
            if (!await roleManager.RoleExistsAsync(r))
            {
                allExist = false;
                break;
            }
        }

        if (!allExist)
        {
            var rolesToCreate = new[]
            {
                new ApplicationRole
                {
                    Name = "Admin",
                    RoleName = "Admin",
                    NormalizedName = "ADMIN",
                    Description = "Full system access, including user management and imports.",
                    Permissions = "{\"can_create_users\": true, \"can_import\": true, \"can_manage_leads\": true, \"can_view_reports\": true}"
                },
                new ApplicationRole
                {
                    Name = "Sales Manager",
                    RoleName = "Sales Manager",
                    NormalizedName = "SALES_MANAGER",
                    Description = "Oversee sales teams, assign leads, view reports.",
                    Permissions = "{\"can_assign_leads\": true, \"can_manage_leads\": true, \"can_view_reports\": true}"
                },
                new ApplicationRole
                {
                    Name = "Sales Rep",
                    RoleName = "Sales Rep",
                    NormalizedName = "SALES_REP",
                    Description = "Manage assigned leads, update statuses.",
                    Permissions = "{\"can_manage_own_leads\": true}"
                },
                new ApplicationRole
                {
                    Name = "Viewer",
                    RoleName = "Viewer",
                    NormalizedName = "VIEWER",
                    Description = "Read-only access to leads and reports.",
                    Permissions = "{\"can_view_reports\": true}"
                }
            };

            foreach (var role in rolesToCreate)
            {
                var exists = await roleManager.FindByNameAsync(role.Name!);
                if (exists == null)
                {
                    var result = await roleManager.CreateAsync(role);
                    if (!result.Succeeded)
                        throw new Exception($"Failed to create role {role.Name}: {string.Join(',', result.Errors)}");
                }
            }

            var seedUsers = new[]
            {
                new { Username = "admin", Email = "admin@example.com", Password = "Password@2025", FullName = "System Admin", Role = "Admin" },
                new { Username = "manager1", Email = "manager1@example.com", Password = "Password@2025", FullName = "Sales Manager One", Role = "Sales Manager" },
                new { Username = "rep1", Email = "rep1@example.com", Password = "Password@2025", FullName = "Sales Rep One", Role = "Sales Rep" },
                new { Username = "rep2", Email = "rep2@example.com", Password = "Password@2025", FullName = "Sales Rep Two", Role = "Viewer" },
            };

            foreach (var su in seedUsers)
            {
                var existing = await userManager.FindByEmailAsync(su.Email);
                if (existing != null)
                {
                    var del = await userManager.DeleteAsync(existing);
                    if (!del.Succeeded)
                        throw new Exception($"Failed to delete existing user {su.Email}: {string.Join(',', del.Errors)}");
                }

                var user = new ApplicationUser
                {
                    UserName = su.Username,
                    Email = su.Email,
                    FullName = su.FullName,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var createRes = await userManager.CreateAsync(user, su.Password);
                if (!createRes.Succeeded)
                    throw new Exception($"Failed to create user {su.Email}: {string.Join(',', createRes.Errors)}");

                if (su.Role == "Admin")
                {
                    foreach (var r in requiredRoles)
                        await userManager.AddToRoleAsync(user, r);
                }
                else
                {
                    await userManager.AddToRoleAsync(user, su.Role);
                }
            }
        }

        // Seed role-menu assignments after roles are guaranteed to exist
        await SeedRoleMenusAsync(context, roleManager);

        // Seed role-permission assignments
        await SeedRolePermissionsAsync(context, roleManager);

        // Ensure SuperAdmin role and user exist independently (idempotent, never wipes existing data)
        await EnsureSuperAdminAsync(userManager, roleManager);
        await SeedDefaultAgencyAsync(context);
        await SeedCampaignsAsync(context);
        await SeedCreditTransactionsAsync(context);
        await SeedAuditLogsAsync(context);
        await SeedPayoutRecordsAsync(context);
        await SeedDataIntegrationAsync(context);
        await SeedLeadsWithLocationAsync(context);
    }

    private static async Task SeedLookupsAsync(EliteLeadsDbContext context)
    {
        if (await context.Lookups.AnyAsync())
            return;

        var lookups = new List<Lookup>
        {
            // Lead Statuses
            new() { TypeCode = "LEAD_STATUS", DisplayText = "New", ValueText = "NEW", Description = "Newly created lead" },
            new() { TypeCode = "LEAD_STATUS", DisplayText = "Contacted", ValueText = "CONTACTED", Description = "Lead has been contacted" },
            new() { TypeCode = "LEAD_STATUS", DisplayText = "Qualified", ValueText = "QUALIFIED", Description = "Lead is qualified" },
            new() { TypeCode = "LEAD_STATUS", DisplayText = "Proposal", ValueText = "PROPOSAL", Description = "Proposal sent to lead" },
            new() { TypeCode = "LEAD_STATUS", DisplayText = "Negotiation", ValueText = "NEGOTIATION", Description = "In negotiation phase" },
            new() { TypeCode = "LEAD_STATUS", DisplayText = "Won", ValueText = "WON", Description = "Deal won" },
            new() { TypeCode = "LEAD_STATUS", DisplayText = "Lost", ValueText = "LOST", Description = "Deal lost" },

            // Lead Sources
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Website", ValueText = "WEBSITE", Description = "Inbound from website" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Referral", ValueText = "REFERRAL", Description = "Referred by existing client" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Cold Call", ValueText = "COLD_CALL", Description = "Outbound cold call" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Email Campaign", ValueText = "EMAIL_CAMPAIGN", Description = "From email marketing" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Social Media", ValueText = "SOCIAL_MEDIA", Description = "From social media channels" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Trade Show", ValueText = "TRADE_SHOW", Description = "Met at trade show" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Partner", ValueText = "PARTNER", Description = "Through partner network" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Other", ValueText = "OTHER", Description = "Other sources" },

            // Industries
            new() { TypeCode = "INDUSTRY", DisplayText = "Technology", ValueText = "TECHNOLOGY" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Healthcare", ValueText = "HEALTHCARE" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Finance", ValueText = "FINANCE" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Manufacturing", ValueText = "MANUFACTURING" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Retail", ValueText = "RETAIL" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Education", ValueText = "EDUCATION" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Real Estate", ValueText = "REAL_ESTATE" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Consulting", ValueText = "CONSULTING" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Legal", ValueText = "LEGAL" },
            new() { TypeCode = "INDUSTRY", DisplayText = "Other", ValueText = "OTHER" },

            // Company Sizes
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "1-10", ValueText = "1-10", Description = "Startup" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "11-50", ValueText = "11-50", Description = "Small business" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "51-200", ValueText = "51-200", Description = "Mid-size" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "201-1000", ValueText = "201-1000", Description = "Large" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "1000+", ValueText = "1000+", Description = "Enterprise" },

            // Lead Priorities
            new() { TypeCode = "PRIORITY", DisplayText = "Low", ValueText = "LOW", CustomParam = "#22C55E" },
            new() { TypeCode = "PRIORITY", DisplayText = "Medium", ValueText = "MEDIUM", CustomParam = "#F59E0B" },
            new() { TypeCode = "PRIORITY", DisplayText = "High", ValueText = "HIGH", CustomParam = "#EF4444" },
            new() { TypeCode = "PRIORITY", DisplayText = "Critical", ValueText = "CRITICAL", CustomParam = "#7C3AED" },

            // Countries (common)
            new() { TypeCode = "COUNTRY", DisplayText = "United States", ValueText = "US" },
            new() { TypeCode = "COUNTRY", DisplayText = "United Kingdom", ValueText = "GB" },
            new() { TypeCode = "COUNTRY", DisplayText = "Canada", ValueText = "CA" },
            new() { TypeCode = "COUNTRY", DisplayText = "Australia", ValueText = "AU" },
            new() { TypeCode = "COUNTRY", DisplayText = "United Arab Emirates", ValueText = "AE" },
            new() { TypeCode = "COUNTRY", DisplayText = "India", ValueText = "IN" },
            new() { TypeCode = "COUNTRY", DisplayText = "Germany", ValueText = "DE" },
            new() { TypeCode = "COUNTRY", DisplayText = "France", ValueText = "FR" },
            new() { TypeCode = "COUNTRY", DisplayText = "Pakistan", ValueText = "PK" },

            // Communication preferences
            new() { TypeCode = "COMM_PREF", DisplayText = "Email", ValueText = "EMAIL" },
            new() { TypeCode = "COMM_PREF", DisplayText = "Phone", ValueText = "PHONE" },
            new() { TypeCode = "COMM_PREF", DisplayText = "WhatsApp", ValueText = "WHATSAPP" },
            new() { TypeCode = "COMM_PREF", DisplayText = "SMS", ValueText = "SMS" },
        };

        foreach (var l in lookups)
        {
            l.CreatedOn = DateTime.UtcNow;
            l.IsActive = true;
        }

        context.Lookups.AddRange(lookups);
        await context.SaveChangesAsync();
    }

    private static async Task SeedMenusAsync(EliteLeadsDbContext context)
    {
        if (await context.Menus.AnyAsync())
            return;

        // Parent groups (ParentMenuId = null)
        var parents = new List<Menu>
        {
            new() { MenuName = "Insights",       MenuPath = null, ParentMenuId = null, DisplayOrder = 1, Icon = "pi pi-chart-bar" },
            new() { MenuName = "Lead Center",    MenuPath = null, ParentMenuId = null, DisplayOrder = 2, Icon = "pi pi-users" },
            new() { MenuName = "Inventory",      MenuPath = null, ParentMenuId = null, DisplayOrder = 3, Icon = "pi pi-box" },
            new() { MenuName = "Data",           MenuPath = null, ParentMenuId = null, DisplayOrder = 4, Icon = "pi pi-database" },
            new() { MenuName = "Agencies",       MenuPath = null, ParentMenuId = null, DisplayOrder = 5, Icon = "pi pi-building" },
            new() { MenuName = "Settings/Admin", MenuPath = null, ParentMenuId = null, DisplayOrder = 6, Icon = "pi pi-cog" },
        };

        context.Menus.AddRange(parents);
        await context.SaveChangesAsync();

        // Map names to saved IDs
        var saved = await context.Menus.AsNoTracking().ToListAsync();
        long Id(string name) => saved.First(m => m.MenuName == name).MenuId;

        var children = new List<Menu>
        {
            // Insights
            new() { MenuName = "Global Dashboard",     MenuPath = "/insights/dashboard",           ParentMenuId = Id("Insights"),       DisplayOrder = 1, Icon = "pi pi-chart-line" },
            new() { MenuName = "Agency Performance",   MenuPath = "/insights/agency-performance",  ParentMenuId = Id("Insights"),       DisplayOrder = 2, Icon = "pi pi-building" },
            new() { MenuName = "Lead Velocity",        MenuPath = "/insights/lead-velocity",       ParentMenuId = Id("Insights"),       DisplayOrder = 3, Icon = "pi pi-bolt" },
            new() { MenuName = "Conversion Reports",   MenuPath = "/insights/conversion-reports",  ParentMenuId = Id("Insights"),       DisplayOrder = 4, Icon = "pi pi-chart-bar" },

            // Lead Center
            new() { MenuName = "Search",               MenuPath = "/leads/search",                 ParentMenuId = Id("Lead Center"),    DisplayOrder = 1, Icon = "pi pi-search" },
            new() { MenuName = "My Active Pipeline",   MenuPath = "/leads/pipeline",               ParentMenuId = Id("Lead Center"),    DisplayOrder = 2, Icon = "pi pi-filter" },
            new() { MenuName = "Unassigned Pool",      MenuPath = "/leads/unassigned",             ParentMenuId = Id("Lead Center"),    DisplayOrder = 3, Icon = "pi pi-inbox" },
            new() { MenuName = "Campaigns",            MenuPath = "/leads/campaigns",              ParentMenuId = Id("Lead Center"),    DisplayOrder = 4, Icon = "pi pi-megaphone" },
            new() { MenuName = "Task Scheduler",       MenuPath = "/leads/tasks",                  ParentMenuId = Id("Lead Center"),    DisplayOrder = 5, Icon = "pi pi-calendar" },
            new() { MenuName = "Lost & Archived",      MenuPath = "/leads/archived",               ParentMenuId = Id("Lead Center"),    DisplayOrder = 6, Icon = "pi pi-folder" },

            // Inventory
            new() { MenuName = "Live Listings",        MenuPath = "/inventory/listings",           ParentMenuId = Id("Inventory"),      DisplayOrder = 1, Icon = "pi pi-list" },
            new() { MenuName = "Interactive Map",      MenuPath = "/inventory/map",                ParentMenuId = Id("Inventory"),      DisplayOrder = 2, Icon = "pi pi-map" },
            new() { MenuName = "Inventory Logs",       MenuPath = "/inventory/logs",               ParentMenuId = Id("Inventory"),      DisplayOrder = 3, Icon = "pi pi-history" },

            // Data
            new() { MenuName = "API Configuration",   MenuPath = "/data/api-config",              ParentMenuId = Id("Data"),           DisplayOrder = 1, Icon = "pi pi-cog" },
            new() { MenuName = "Webhook Monitor",      MenuPath = "/data/webhooks",                ParentMenuId = Id("Data"),           DisplayOrder = 2, Icon = "pi pi-share-alt" },
            new() { MenuName = "Bulk Import Hub",      MenuPath = "/data/import",                  ParentMenuId = Id("Data"),           DisplayOrder = 3, Icon = "pi pi-upload" },
            new() { MenuName = "Source Mapping",       MenuPath = "/data/source-mapping",          ParentMenuId = Id("Data"),           DisplayOrder = 4, Icon = "pi pi-sitemap" },

            // Agencies
            new() { MenuName = "Agency Directory",     MenuPath = "/agencies/directory",           ParentMenuId = Id("Agencies"),       DisplayOrder = 1, Icon = "pi pi-list" },
            new() { MenuName = "Commission Manager",   MenuPath = "/agencies/commissions",         ParentMenuId = Id("Agencies"),       DisplayOrder = 2, Icon = "pi pi-percentage" },
            new() { MenuName = "Payout Records",       MenuPath = "/agencies/payouts",             ParentMenuId = Id("Agencies"),       DisplayOrder = 3, Icon = "pi pi-wallet" },

            // Settings/Admin
            new() { MenuName = "Staff Accounts",       MenuPath = "/admin/staff",                  ParentMenuId = Id("Settings/Admin"), DisplayOrder = 1, Icon = "pi pi-user" },
            new() { MenuName = "Roles & RBAC",         MenuPath = "/admin/rbac",                   ParentMenuId = Id("Settings/Admin"), DisplayOrder = 2, Icon = "pi pi-lock" },
            new() { MenuName = "User Permissions",     MenuPath = "/admin/user-permissions",       ParentMenuId = Id("Settings/Admin"), DisplayOrder = 3, Icon = "pi pi-user-edit" },
            new() { MenuName = "System Audit Trail",   MenuPath = "/admin/audit",                  ParentMenuId = Id("Settings/Admin"), DisplayOrder = 4, Icon = "pi pi-shield" },
            new() { MenuName = "Global Config",        MenuPath = "/admin/config",                 ParentMenuId = Id("Settings/Admin"), DisplayOrder = 5, Icon = "pi pi-sliders-h" },
        };

        context.Menus.AddRange(children);
        await context.SaveChangesAsync();
    }

    private static async Task SeedRoleMenusAsync(EliteLeadsDbContext context, RoleManager<ApplicationRole> roleManager)
    {
        if (await context.RoleMenus.AnyAsync())
            return;

        var menus = await context.Menus.AsNoTracking().ToListAsync();
        if (!menus.Any())
            return;

        long MenuId(string name) => menus.First(m => m.MenuName == name).MenuId;

        // Helper: get all menu IDs for given leaf names + their parent IDs
        List<long> MenuSet(params string[] leafNames)
        {
            var leafIds = leafNames.Select(MenuId).ToList();
            var parentIds = menus
                .Where(m => leafIds.Contains(m.MenuId) && m.ParentMenuId.HasValue)
                .Select(m => m.ParentMenuId!.Value)
                .Distinct()
                .ToList();
            return leafIds.Concat(parentIds).Distinct().ToList();
        }

        var roleAssignments = new Dictionary<string, List<long>>
        {
            ["Admin"] = menus.Select(m => m.MenuId).ToList(),

            ["Sales Manager"] = MenuSet(
                "Global Dashboard", "Conversion Reports",
                "Search", "My Active Pipeline", "Unassigned Pool", "Campaigns",
                "Task Scheduler", "Lost & Archived"),

            ["Sales Rep"] = MenuSet(
                "Global Dashboard",
                "Search", "My Active Pipeline", "Task Scheduler"),

            ["Viewer"] = MenuSet(
                "Global Dashboard", "Conversion Reports"),
        };

        var entries = new List<RoleMenu>();
        foreach (var (roleName, menuIds) in roleAssignments)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role == null) continue;

            entries.AddRange(menuIds.Select(menuId => new RoleMenu
            {
                RoleId = role.Id,
                MenuId = menuId,
                GrantedAt = DateTime.UtcNow
            }));
        }

        await context.RoleMenus.AddRangeAsync(entries);
        await context.SaveChangesAsync();
    }

    private static async Task SeedSubscriptionPlansAsync(EliteLeadsDbContext context)
    {
        if (await context.SubscriptionPlans.AnyAsync())
            return;

        var plans = new List<SubscriptionPlan>
        {
            new()
            {
                PlanName = "Free",
                PriceMonthly = 0,
                MaxLeads = 50,
                MaxUsers = 1,
                QuotaResetType = "Lifetime",
                CanUsePipeline = false,
                CanUseActivityLog = false,
                CanExportData = false,
                CanManageCampaigns = false,
                CanUseRbac = false,
                CanBypassMasking = false,
                CanAccessMarketplace = true,
                IsActive = true
            },
            new()
            {
                PlanName = "Pro",
                PriceMonthly = 29,
                MaxLeads = 500,
                MaxUsers = 1,
                QuotaResetType = "Monthly",
                CanUsePipeline = true,
                CanUseActivityLog = true,
                CanExportData = true,
                CanManageCampaigns = false,
                CanUseRbac = false,
                CanBypassMasking = false,
                CanAccessMarketplace = true,
                IsActive = true
            },
            new()
            {
                PlanName = "Team",
                PriceMonthly = 99,
                MaxLeads = -1,
                MaxUsers = -1,
                QuotaResetType = "Monthly",
                CanUsePipeline = true,
                CanUseActivityLog = true,
                CanExportData = true,
                CanManageCampaigns = true,
                CanUseRbac = true,
                CanBypassMasking = true,
                CanAccessMarketplace = true,
                IsActive = true
            }
        };

        context.SubscriptionPlans.AddRange(plans);
        await context.SaveChangesAsync();
    }

    private static async Task SeedPipelineStagesAsync(EliteLeadsDbContext context)
    {
        if (await context.PipelineStages.AnyAsync())
            return;

        var stages = new List<PipelineStage>
        {
            new() { AgencyId = null, StageName = "New",         DisplayOrder = 1, Color = "#94A3B8", IsWon = false, IsLost = false },
            new() { AgencyId = null, StageName = "Contacted",   DisplayOrder = 2, Color = "#60A5FA", IsWon = false, IsLost = false },
            new() { AgencyId = null, StageName = "Qualified",   DisplayOrder = 3, Color = "#A78BFA", IsWon = false, IsLost = false },
            new() { AgencyId = null, StageName = "Proposal",    DisplayOrder = 4, Color = "#F59E0B", IsWon = false, IsLost = false },
            new() { AgencyId = null, StageName = "Negotiation", DisplayOrder = 5, Color = "#F97316", IsWon = false, IsLost = false },
            new() { AgencyId = null, StageName = "Won",         DisplayOrder = 6, Color = "#22C55E", IsWon = true,  IsLost = false },
            new() { AgencyId = null, StageName = "Lost",        DisplayOrder = 7, Color = "#EF4444", IsWon = false, IsLost = true  },
        };

        context.PipelineStages.AddRange(stages);
        await context.SaveChangesAsync();
    }

    private static async Task SeedMarketplaceConfigAsync(EliteLeadsDbContext context)
    {
        if (await context.MarketplaceConfigs.AnyAsync())
            return;

        context.MarketplaceConfigs.Add(new MarketplaceConfig
        {
            CreditsEarnedPerPublish = 3,
            QuotaBoostPerPublish = 2,
            CostToAcquireLead = 5,
            MinContributionRatio = 0,
            IsMarketplaceEnabled = true,
            UpdatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
    }

    private static async Task SeedFieldMaskingConfigAsync(EliteLeadsDbContext context)
    {
        if (await context.FieldMaskingConfigs.AnyAsync())
            return;

        var configs = new List<FieldMaskingConfig>
        {
            new()
            {
                EntityName = "Lead",
                FieldName = "Email",
                MaskingFormat = "Custom",
                MaskPattern = "***@***.com",
                AppliesToPlans = "Free,Pro",
                IsActive = true,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                EntityName = "Lead",
                FieldName = "Phone",
                MaskingFormat = "Partial",
                MaskPattern = "***-***-{last4}",
                AppliesToPlans = "Free",
                IsActive = true,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                EntityName = "Lead",
                FieldName = "Website",
                MaskingFormat = "Full",
                MaskPattern = null,
                AppliesToPlans = "Free",
                IsActive = true,
                UpdatedAt = DateTime.UtcNow
            }
        };

        context.FieldMaskingConfigs.AddRange(configs);
        await context.SaveChangesAsync();
    }

    private static async Task EnsureSuperAdminAsync(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        // Ensure the SuperAdmin role exists
        var role = await roleManager.FindByNameAsync("SuperAdmin");
        if (role == null)
        {
            var roleResult = await roleManager.CreateAsync(new ApplicationRole
            {
                Name = "SuperAdmin",
                RoleName = "SuperAdmin",
                NormalizedName = "SUPERADMIN",
                Description = "Platform-level super administrator with full cross-agency access.",
                Permissions = "{\"can_manage_platform\": true, \"can_manage_agencies\": true, \"can_manage_subscriptions\": true}"
            });
            if (!roleResult.Succeeded)
                throw new Exception($"Failed to create SuperAdmin role: {string.Join(',', roleResult.Errors)}");
        }

        // Ensure the superadmin user exists
        var user = await userManager.FindByEmailAsync("superadmin@eliteleads.com");
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = "superadmin",
                Email = "superadmin@eliteleads.com",
                FullName = "Super Admin",
                EmailConfirmed = true,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, "SuperAdmin@2025");
            if (!createResult.Succeeded)
                throw new Exception($"Failed to create superadmin user: {string.Join(',', createResult.Errors)}");
        }

        // Ensure the user has the SuperAdmin role
        if (!await userManager.IsInRoleAsync(user, "SuperAdmin"))
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, "SuperAdmin");
            if (!addRoleResult.Succeeded)
                throw new Exception($"Failed to assign SuperAdmin role: {string.Join(',', addRoleResult.Errors)}");
        }
    }

    private static async Task SeedRolePermissionsAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        if (await context.RolePermissions.AnyAsync())
            return;

        var assignments = new Dictionary<string, string[]>
        {
            ["Admin"] = new[]
            {
                EliteLeads.Common.Permissions.ViewLeads,
                EliteLeads.Common.Permissions.ManageLeads,
                EliteLeads.Common.Permissions.AssignLeads,
                EliteLeads.Common.Permissions.ImportLeads,
                EliteLeads.Common.Permissions.ViewCampaigns,
                EliteLeads.Common.Permissions.ManageCampaigns,
                EliteLeads.Common.Permissions.ViewTasks,
                EliteLeads.Common.Permissions.ManageTasks,
                EliteLeads.Common.Permissions.AssignTasks,
                EliteLeads.Common.Permissions.ViewReports,
                EliteLeads.Common.Permissions.ViewAgencyReport,
                EliteLeads.Common.Permissions.ManageUsers,
                EliteLeads.Common.Permissions.ManageRoles,
                EliteLeads.Common.Permissions.ManageConfig,
                EliteLeads.Common.Permissions.ViewAuditTrail,
                EliteLeads.Common.Permissions.ManageIntegrations,
            },
            ["Sales Manager"] = new[]
            {
                EliteLeads.Common.Permissions.ViewLeads,
                EliteLeads.Common.Permissions.ManageLeads,
                EliteLeads.Common.Permissions.AssignLeads,
                EliteLeads.Common.Permissions.ViewCampaigns,
                EliteLeads.Common.Permissions.ManageCampaigns,
                EliteLeads.Common.Permissions.ViewTasks,
                EliteLeads.Common.Permissions.ManageTasks,
                EliteLeads.Common.Permissions.AssignTasks,
                EliteLeads.Common.Permissions.ViewReports,
            },
            ["Sales Rep"] = new[]
            {
                EliteLeads.Common.Permissions.ViewLeads,
                EliteLeads.Common.Permissions.ManageLeads,
                EliteLeads.Common.Permissions.ViewTasks,
                EliteLeads.Common.Permissions.ManageTasks,
                EliteLeads.Common.Permissions.ViewReports,
            },
            ["Viewer"] = new[]
            {
                EliteLeads.Common.Permissions.ViewReports,
            },
            ["SuperAdmin"] = new[]
            {
                EliteLeads.Common.Permissions.ManagePlatform,
                EliteLeads.Common.Permissions.ManageAgencies,
                EliteLeads.Common.Permissions.UploadPlatformLeads,
                EliteLeads.Common.Permissions.ManageSubscriptions,
            },
        };

        var entries = new List<Domain.Entities.RolePermission>();
        foreach (var (roleName, perms) in assignments)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role == null) continue;
            entries.AddRange(perms.Select(p => new Domain.Entities.RolePermission
            {
                RoleId = role.Id,
                Permission = p,
                GrantedAt = DateTime.UtcNow
            }));
        }

        await context.RolePermissions.AddRangeAsync(entries);
        await context.SaveChangesAsync();
    }

    public static async Task MigrateRoleMenusAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var context = services.GetRequiredService<EliteLeadsDbContext>();

        // Wipe standard role menus (preserves custom/manually-added entries)
        var standardRoles = new[] { "Admin", "Sales Manager", "Sales Rep", "Viewer" };
        var roleIds = await context.Roles
            .Where(r => standardRoles.Contains(r.Name!))
            .Select(r => r.Id)
            .ToListAsync();

        var toDelete = await context.RoleMenus
            .Where(rm => roleIds.Contains(rm.RoleId))
            .ToListAsync();
        context.RoleMenus.RemoveRange(toDelete);
        await context.SaveChangesAsync();

        // Re-seed with updated matrix
        await SeedRoleMenusAsync(context, roleManager);
    }

    private static async Task EnsureAgencyDashboardMenuAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        const string menuName = "Agency Dashboard";
        const string menuPath = "/agencies/dashboard";

        if (await context.Menus.AnyAsync(m => m.MenuName == menuName))
            return;

        var agenciesParent = await context.Menus
            .FirstOrDefaultAsync(m => m.MenuName == "Agencies");
        if (agenciesParent == null)
            return;

        var menu = new Menu
        {
            MenuName = menuName,
            MenuPath = menuPath,
            ParentMenuId = agenciesParent.MenuId,
            DisplayOrder = 4,
            Icon = "pi pi-chart-pie"
        };
        context.Menus.Add(menu);

        // Pre-load roles before adding to context, so a missing role just skips (no partial state)
        var roleNames = new[] { "Admin", "Sales Manager" };
        foreach (var roleName in roleNames)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role == null) continue;

            // Use the menu navigation property — EF resolves the FK in a single SaveChangesAsync
            context.RoleMenus.Add(new RoleMenu
            {
                RoleId = role.Id,
                Menu = menu,
                GrantedAt = DateTime.UtcNow
            });
        }

        // Single save — menu + role assignments in one atomic operation
        await context.SaveChangesAsync();
    }

    private static async Task EnsureAgencySettingsMenuAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        const string menuName = "Agency Settings";
        const string menuPath = "/agencies/settings";

        if (await context.Menus.AnyAsync(m => m.MenuName == menuName))
            return;

        var agenciesParent = await context.Menus
            .FirstOrDefaultAsync(m => m.MenuName == "Agencies");
        if (agenciesParent == null)
            return;

        var menu = new Menu
        {
            MenuName = menuName,
            MenuPath = menuPath,
            ParentMenuId = agenciesParent.MenuId,
            DisplayOrder = 5,
            Icon = "pi pi-cog"
        };
        context.Menus.Add(menu);

        var role = await roleManager.FindByNameAsync("Admin");
        if (role != null)
        {
            context.RoleMenus.Add(new RoleMenu
            {
                RoleId = role.Id,
                Menu = menu,
                GrantedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task EnsureAgencyMembersMenuAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        const string menuName = "Agency Members";
        const string menuPath = "/agencies/members";

        if (await context.Menus.AnyAsync(m => m.MenuName == menuName))
            return;

        var agenciesParent = await context.Menus
            .FirstOrDefaultAsync(m => m.MenuName == "Agencies");
        if (agenciesParent == null)
            return;

        var menu = new Menu
        {
            MenuName = menuName,
            MenuPath = menuPath,
            ParentMenuId = agenciesParent.MenuId,
            DisplayOrder = 6,
            Icon = "pi pi-users"
        };
        context.Menus.Add(menu);

        var role = await roleManager.FindByNameAsync("Admin");
        if (role != null)
        {
            context.RoleMenus.Add(new RoleMenu
            {
                RoleId = role.Id,
                Menu = menu,
                GrantedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task EnsureLeadInboxMenuAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        const string menuName = "Lead Inbox";
        const string menuPath = "/leads/inbox";

        var menu = await context.Menus.FirstOrDefaultAsync(m => m.MenuName == menuName);
        if (menu == null)
        {
            var parent = await context.Menus
                .FirstOrDefaultAsync(m => m.MenuName == "Lead Center");
            if (parent == null) return;

            menu = new Menu
            {
                MenuName     = menuName,
                MenuPath     = menuPath,
                ParentMenuId = parent.MenuId,
                DisplayOrder = 0,
                Icon         = "pi pi-inbox"
            };
            context.Menus.Add(menu);
            await context.SaveChangesAsync();
        }

        var adminRole = await roleManager.FindByNameAsync("Admin");
        if (adminRole == null) return;

        var exists = await context.RoleMenus.AnyAsync(
            rm => rm.RoleId == adminRole.Id && rm.MenuId == menu.MenuId);
        if (!exists)
        {
            context.RoleMenus.Add(new RoleMenu
            {
                RoleId    = adminRole.Id,
                MenuId    = menu.MenuId,
                GrantedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }
    }

    private static async Task EnsureMarketplaceMenuAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        const string menuName = "Marketplace";
        const string menuPath = "/leads/marketplace";

        if (await context.Menus.AnyAsync(m => m.MenuName == menuName))
            return;

        var leadCenterParent = await context.Menus
            .FirstOrDefaultAsync(m => m.MenuName == "Lead Center");
        if (leadCenterParent == null)
            return;

        var menu = new Menu
        {
            MenuName = menuName,
            MenuPath = menuPath,
            ParentMenuId = leadCenterParent.MenuId,
            DisplayOrder = 7,
            Icon = "pi pi-shopping-cart"
        };
        context.Menus.Add(menu);

        var roleNames = new[] { "Admin", "Sales Manager", "Sales Rep" };
        foreach (var roleName in roleNames)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role == null) continue;

            context.RoleMenus.Add(new RoleMenu
            {
                RoleId = role.Id,
                Menu = menu,
                GrantedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedCampaignsAsync(EliteLeadsDbContext context)
    {
        var admin = await context.Users
            .FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin?.AgencyId == null) return;

        if (await context.Campaigns.AnyAsync(c => c.AgencyId == admin.AgencyId.Value)) return;

        var campaigns = new List<Campaign>
        {
            new()
            {
                AgencyId    = admin.AgencyId.Value,
                Name        = "Q2 Enterprise Outreach",
                Description = "Target enterprise accounts in the Q2 window.",
                Status      = "Active",
                StartDate   = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                EndDate     = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy   = admin.Id,
                CreatedAt   = DateTime.UtcNow,
                IsDeleted   = false
            },
            new()
            {
                AgencyId    = admin.AgencyId.Value,
                Name        = "SMB Re-engagement",
                Description = "Re-engage lapsed SMB prospects.",
                Status      = "Active",
                StartDate   = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc),
                EndDate     = new DateTime(2026, 7, 31, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy   = admin.Id,
                CreatedAt   = DateTime.UtcNow,
                IsDeleted   = false
            },
            new()
            {
                AgencyId    = admin.AgencyId.Value,
                Name        = "Tech Sector Push",
                Description = "Focused outreach to technology sector leads.",
                Status      = "Draft",
                StartDate   = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                EndDate     = new DateTime(2026, 8, 31, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy   = admin.Id,
                CreatedAt   = DateTime.UtcNow,
                IsDeleted   = false
            }
        };

        await context.Campaigns.AddRangeAsync(campaigns);
        await context.SaveChangesAsync();
    }

    private static async Task SeedDefaultAgencyAsync(EliteLeadsDbContext context)
    {
        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin == null) return;

        var teamPlan = await context.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.PlanName == "Team");
        if (teamPlan == null) return;

        if (admin.AgencyId != null)
        {
            // Agency already exists — ensure it's on the Team plan (idempotent upgrade)
            var existing = await context.Agencies.FindAsync(admin.AgencyId.Value);
            if (existing != null && existing.SubscriptionPlanId != teamPlan.PlanId)
            {
                existing.SubscriptionPlanId = teamPlan.PlanId;
                await context.SaveChangesAsync();
            }
            return;
        }

        var agency = new Agency
        {
            AgencyName         = "EliteLeads Demo Agency",
            OwnerUserId        = admin.Id,
            SubscriptionPlanId = teamPlan.PlanId,
            SubscriptionStatus = "Active",
            SubscriptionStart  = DateTime.UtcNow,
            MaxUsers           = -1,
            IsActive           = true,
            CreatedAt          = DateTime.UtcNow
        };
        context.Agencies.Add(agency);
        await context.SaveChangesAsync();

        var seedEmails = new[] {
            "admin@example.com", "manager1@example.com",
            "rep1@example.com",  "rep2@example.com"
        };
        var users = await context.Users
            .Where(u => seedEmails.Contains(u.Email!))
            .ToListAsync();
        foreach (var user in users)
            user.AgencyId = agency.AgencyId;
        await context.SaveChangesAsync();
    }

    private static async Task SeedCreditTransactionsAsync(EliteLeadsDbContext context)
    {
        if (await context.LeadCreditTransactions.AnyAsync()) return;

        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin == null) return;

        var agencyId = admin.AgencyId;
        var baseTime = DateTime.UtcNow.AddDays(-30);

        var transactions = new[]
        {
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Earned", Credits = 500, Reason = "Initial credit grant on account creation", CreatedBy = admin.Id, CreatedAt = baseTime },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Earned", Credits = 200, Reason = "Referral bonus — referred new agency", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(3) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Spent",  Credits = -50, Reason = "Lead acquisition from marketplace", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(5) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Spent",  Credits = -30, Reason = "Lead acquisition from marketplace", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(7) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Earned", Credits = 100, Reason = "Monthly subscription credit top-up", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(10) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Spent",  Credits = -75, Reason = "Bulk lead acquisition — 3 leads", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(12) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Adjusted", Credits = 25, Reason = "Admin credit adjustment — billing correction", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(15) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Spent",  Credits = -50, Reason = "Lead acquisition from marketplace", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(18) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Earned", Credits = 50,  Reason = "Published 2 leads to marketplace", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(20) },
            new LeadCreditTransaction { AgencyId = agencyId, UserId = admin.Id, Type = "Spent",  Credits = -25, Reason = "Lead acquisition from marketplace", CreatedBy = admin.Id, CreatedAt = baseTime.AddDays(25) },
        };

        context.LeadCreditTransactions.AddRange(transactions);
        await context.SaveChangesAsync();
    }

    private static async Task SeedAuditLogsAsync(EliteLeadsDbContext context)
    {
        if (await context.AuditLogs.AnyAsync()) return;

        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin == null) return;

        var agencyId = admin.AgencyId;
        var baseTime = DateTime.UtcNow.AddDays(-14);

        var logs = new[]
        {
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "User",     EntityId = admin.Id.ToString(), Action = "Login",     Details = "Successful login from web application",                     IpAddress = "192.168.1.1",   CreatedAt = baseTime },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Lead",     EntityId = "1",                 Action = "Created",   Details = "New lead added: John Smith (Acme Corp)",                    IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddHours(1) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Campaign",  EntityId = "1",                 Action = "Created",   Details = "Campaign created: Q2 Enterprise Outreach",                  IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddHours(2) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Lead",     EntityId = "2",                 Action = "Updated",   Details = "Lead status changed: New → Contacted",                      IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddHours(4) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "ApiKey",   EntityId = "1",                 Action = "Created",   Details = "API key generated: Production Integration Key",              IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(1) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Webhook",  EntityId = "1",                 Action = "Configured", Details = "Webhook endpoint configured: https://api.example.com/hook", IpAddress = "192.168.1.100", CreatedAt = baseTime.AddDays(2) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "User",     EntityId = "2",                 Action = "Created",   Details = "New user created: manager1@example.com (Sales Manager role)", IpAddress = "192.168.1.1",  CreatedAt = baseTime.AddDays(2).AddHours(1) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Lead",     EntityId = "3",                 Action = "Exported",  Details = "Lead data exported to CSV — 47 records",                    IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(3) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Campaign",  EntityId = "2",                 Action = "Updated",   Details = "Campaign status changed: Active → Paused",                  IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(4) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Lead",     EntityId = "5",                 Action = "Deleted",   Details = "Lead soft-deleted: duplicate entry removed",                IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(5) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Agency",   EntityId = agencyId?.ToString(), Action = "Updated",  Details = "Agency subscription upgraded to Team plan",                  IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(6) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "User",     EntityId = "3",                 Action = "Updated",   Details = "User role changed: Sales Rep → Sales Manager",              IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(7) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "ApiKey",   EntityId = "1",                 Action = "Deleted",   Details = "API key revoked: Production Integration Key",               IpAddress = "192.168.1.50",  CreatedAt = baseTime.AddDays(9) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "Lead",     EntityId = "10",                Action = "Updated",   Details = "Lead assigned to new owner: rep1@example.com",             IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(11) },
            new AuditLog { AgencyId = agencyId, UserId = admin.Id, EntityType = "User",     EntityId = admin.Id.ToString(), Action = "Login",     Details = "Successful login from web application",                     IpAddress = "192.168.1.1",   CreatedAt = baseTime.AddDays(13) },
        };

        context.AuditLogs.AddRange(logs);
        await context.SaveChangesAsync();
    }

    private static async Task SeedPayoutRecordsAsync(EliteLeadsDbContext context)
    {
        if (await context.PayoutRecords.AnyAsync()) return;

        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin?.AgencyId == null) return;

        var agencyId = admin.AgencyId;
        var now = DateTime.UtcNow;

        var records = new[]
        {
            new PayoutRecord { AgencyId = agencyId, Amount = 1250.00m, Currency = "USD", Status = "Completed",  Period = "April 2026",    Method = "Bank Transfer", Notes = "Monthly referral earnings",               CreatedAt = now.AddDays(-45), ProcessedAt = now.AddDays(-43) },
            new PayoutRecord { AgencyId = agencyId, Amount = 875.50m,  Currency = "USD", Status = "Completed",  Period = "March 2026",    Method = "Bank Transfer", Notes = "Q1 performance bonus included",           CreatedAt = now.AddDays(-75), ProcessedAt = now.AddDays(-73) },
            new PayoutRecord { AgencyId = agencyId, Amount = 620.00m,  Currency = "USD", Status = "Completed",  Period = "February 2026", Method = "PayPal",        Notes = null,                                      CreatedAt = now.AddDays(-105), ProcessedAt = now.AddDays(-103) },
            new PayoutRecord { AgencyId = agencyId, Amount = 430.75m,  Currency = "USD", Status = "Completed",  Period = "January 2026",  Method = "PayPal",        Notes = "Adjusted for credit dispute resolution",  CreatedAt = now.AddDays(-135), ProcessedAt = now.AddDays(-132) },
            new PayoutRecord { AgencyId = agencyId, Amount = 1580.00m, Currency = "USD", Status = "Processing", Period = "May 2026",      Method = "Bank Transfer", Notes = "Processing — ETA 3–5 business days",      CreatedAt = now.AddDays(-5),  ProcessedAt = null },
            new PayoutRecord { AgencyId = agencyId, Amount = 95.00m,   Currency = "USD", Status = "Failed",     Period = "March 2026",    Method = "Bank Transfer", Notes = "Bank routing number invalid — resubmit",  CreatedAt = now.AddDays(-80), ProcessedAt = null },
            new PayoutRecord { AgencyId = agencyId, Amount = 310.00m,  Currency = "USD", Status = "Pending",    Period = "May 2026",      Method = "Bank Transfer", Notes = "Awaiting end-of-month processing",        CreatedAt = now.AddDays(-2),  ProcessedAt = null },
            new PayoutRecord { AgencyId = agencyId, Amount = 2100.00m, Currency = "USD", Status = "Completed",  Period = "December 2025", Method = "Bank Transfer", Notes = "Year-end payout + annual bonus",           CreatedAt = now.AddDays(-165), ProcessedAt = now.AddDays(-162) },
        };

        context.PayoutRecords.AddRange(records);
        await context.SaveChangesAsync();
    }

    private static async Task SeedDataIntegrationAsync(EliteLeadsDbContext context)
    {
        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin == null) return;

        var now = DateTime.UtcNow;

        // ── API Keys ──────────────────────────────────────────────────────────
        if (!await context.ApiKeys.AnyAsync(k => k.UserId == admin.Id))
        {
            context.ApiKeys.AddRange(
                new ApiKey { AgencyId = admin.AgencyId, UserId = admin.Id, KeyName = "Production Integration", KeyPrefix = "el_prod_a1", KeyHash = "a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2", IsActive = true,  CreatedAt = now.AddDays(-90), LastUsedAt = now.AddDays(-1)  },
                new ApiKey { AgencyId = admin.AgencyId, UserId = admin.Id, KeyName = "Development / Staging", KeyPrefix = "el_dev_b2",  KeyHash = "b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3", IsActive = true,  CreatedAt = now.AddDays(-60), LastUsedAt = now.AddDays(-5)  },
                new ApiKey { AgencyId = admin.AgencyId, UserId = admin.Id, KeyName = "Analytics Reporting",   KeyPrefix = "el_anl_c3",  KeyHash = "c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4", IsActive = false, CreatedAt = now.AddDays(-120), LastUsedAt = now.AddDays(-45) }
            );
            await context.SaveChangesAsync();
        }

        // ── Outbound Credentials ──────────────────────────────────────────────
        if (!await context.OutboundCredentials.AnyAsync(c => c.UserId == admin.Id))
        {
            context.OutboundCredentials.AddRange(
                new OutboundCredential { AgencyId = admin.AgencyId, UserId = admin.Id, ServiceName = "Salesforce CRM",      CredentialJson = "{\"clientId\":\"3MVG9...demo\",\"clientSecret\":\"••••••••\",\"instanceUrl\":\"https://demo.salesforce.com\"}",  IsActive = true,  CreatedAt = now.AddDays(-60), UpdatedAt = now.AddDays(-5)  },
                new OutboundCredential { AgencyId = admin.AgencyId, UserId = admin.Id, ServiceName = "HubSpot Marketing",   CredentialJson = "{\"apiKey\":\"hspot-demo-key\",\"portalId\":\"12345678\"}",                                                         IsActive = true,  CreatedAt = now.AddDays(-30), UpdatedAt = now.AddDays(-2)  },
                new OutboundCredential { AgencyId = admin.AgencyId, UserId = admin.Id, ServiceName = "Mailchimp Campaigns", CredentialJson = "{\"apiKey\":\"mc-demo-key\",\"server\":\"us14\",\"listId\":\"abc123\"}",                                              IsActive = false, CreatedAt = now.AddDays(-90), UpdatedAt = now.AddDays(-45) }
            );
            await context.SaveChangesAsync();
        }

        // ── Webhook Configs + Logs ────────────────────────────────────────────
        // Patch any existing webhooks that were mistakenly seeded with AgencyId set
        // (GetAllWebhooksAsync with null agencyId filters AgencyId == null)
        var wrongWebhooks = await context.WebhookConfigs
            .Where(w => w.UserId == admin.Id && w.AgencyId != null)
            .ToListAsync();
        if (wrongWebhooks.Count > 0)
        {
            foreach (var wh in wrongWebhooks) wh.AgencyId = null;
            await context.SaveChangesAsync();
        }

        if (!await context.WebhookConfigs.AnyAsync(w => w.UserId == admin.Id))
        {
            var wh1 = new WebhookConfig
            {
                AgencyId = null, UserId = admin.Id,
                Url = "https://hooks.zapier.com/hooks/catch/demo/lead-created",
                EventTypes = "[\"lead.created\",\"lead.updated\"]",
                Secret = "zap_secret_demo_1",
                IsActive = true, CreatedAt = now.AddDays(-45), UpdatedAt = now.AddDays(-1)
            };
            var wh2 = new WebhookConfig
            {
                AgencyId = null, UserId = admin.Id,
                Url = "https://api.yoursystem.com/webhooks/eliteleads",
                EventTypes = "[\"lead.won\",\"lead.lost\"]",
                Secret = string.Empty,
                IsActive = true, CreatedAt = now.AddDays(-20), UpdatedAt = now.AddDays(-2)
            };
            context.WebhookConfigs.AddRange(wh1, wh2);
            await context.SaveChangesAsync();

            // Webhook logs linked to wh1
            context.WebhookLogs.AddRange(
                new WebhookLog { AgencyId = admin.AgencyId, UserId = admin.Id, WebhookConfigId = wh1.WebhookId, Direction = "Outbound", EventType = "lead.created", Payload = "{\"leadId\":101,\"firstName\":\"Alice\",\"lastName\":\"Chen\",\"status\":\"New\"}",              StatusCode = 200, IsSuccess = true,  CreatedAt = now.AddDays(-1)  },
                new WebhookLog { AgencyId = admin.AgencyId, UserId = admin.Id, WebhookConfigId = wh1.WebhookId, Direction = "Outbound", EventType = "lead.updated", Payload = "{\"leadId\":101,\"status\":\"Contacted\"}",                                                      StatusCode = 200, IsSuccess = true,  CreatedAt = now.AddDays(-1).AddHours(2) },
                new WebhookLog { AgencyId = admin.AgencyId, UserId = admin.Id, WebhookConfigId = wh1.WebhookId, Direction = "Outbound", EventType = "lead.created", Payload = "{\"leadId\":102,\"firstName\":\"James\",\"lastName\":\"Okafor\",\"status\":\"New\"}",            StatusCode = 200, IsSuccess = true,  CreatedAt = now.AddDays(-2)  },
                new WebhookLog { AgencyId = admin.AgencyId, UserId = admin.Id, WebhookConfigId = wh1.WebhookId, Direction = "Outbound", EventType = "lead.created", Payload = "{\"leadId\":103,\"firstName\":\"Maria\",\"lastName\":\"Santos\",\"status\":\"New\"}",            StatusCode = 503, IsSuccess = false, CreatedAt = now.AddDays(-3)  },
                new WebhookLog { AgencyId = admin.AgencyId, UserId = admin.Id, WebhookConfigId = wh2.WebhookId, Direction = "Outbound", EventType = "lead.won",     Payload = "{\"leadId\":95,\"dealValue\":12500,\"closedAt\":\"2026-05-20\"}",                              StatusCode = 201, IsSuccess = true,  CreatedAt = now.AddDays(-5)  },
                new WebhookLog { AgencyId = admin.AgencyId, UserId = admin.Id, WebhookConfigId = wh2.WebhookId, Direction = "Outbound", EventType = "lead.lost",    Payload = "{\"leadId\":88,\"reason\":\"Budget constraints\"}",                                            StatusCode = 200, IsSuccess = true,  CreatedAt = now.AddDays(-7)  }
            );
            await context.SaveChangesAsync();
        }

        // ── Source Mappings ───────────────────────────────────────────────────
        if (!await context.SourceMappings.AnyAsync(m => m.UserId == admin.Id))
        {
            context.SourceMappings.AddRange(
                new SourceMapping { AgencyId = admin.AgencyId, UserId = admin.Id, MappingType = "inbound", Name = "Website Contact Form",    ConfigJson = "{\"endpoint\":\"/contact\",\"fieldMap\":{\"name\":\"firstName\",\"email\":\"email\",\"company\":\"companyName\"}}", CreatedAt = now.AddDays(-60), UpdatedAt = now.AddDays(-10) },
                new SourceMapping { AgencyId = admin.AgencyId, UserId = admin.Id, MappingType = "inbound", Name = "LinkedIn Lead Gen Form",  ConfigJson = "{\"platform\":\"linkedin\",\"fieldMap\":{\"first_name\":\"firstName\",\"last_name\":\"lastName\",\"email\":\"email\",\"job_title\":\"title\"}}", CreatedAt = now.AddDays(-30), UpdatedAt = now.AddDays(-5) },
                new SourceMapping { AgencyId = admin.AgencyId, UserId = admin.Id, MappingType = "outbound", Name = "Salesforce Lead Export", ConfigJson = "{\"object\":\"Lead\",\"fieldMap\":{\"firstName\":\"FirstName\",\"lastName\":\"LastName\",\"email\":\"Email\",\"companyName\":\"Company\"}}", CreatedAt = now.AddDays(-45), UpdatedAt = now.AddDays(-3) }
            );
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedLeadsWithLocationAsync(EliteLeadsDbContext context)
    {
        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin?.AgencyId == null) return;

        // Skip if location-enriched leads already exist for this agency
        if (await context.Leads.AnyAsync(l => l.AgencyId == admin.AgencyId && l.Country != null && l.IsDeleted != true))
            return;

        var newStatus = await context.Lookups
            .Where(l => l.TypeCode == "LEAD_STATUS" && l.ValueText == "NEW").Select(l => l.Id).FirstOrDefaultAsync();
        var contactedStatus = await context.Lookups
            .Where(l => l.TypeCode == "LEAD_STATUS" && l.ValueText == "CONTACTED").Select(l => l.Id).FirstOrDefaultAsync();
        var qualifiedStatus = await context.Lookups
            .Where(l => l.TypeCode == "LEAD_STATUS" && l.ValueText == "QUALIFIED").Select(l => l.Id).FirstOrDefaultAsync();

        if (newStatus == 0) return; // lookups not seeded yet

        var now = DateTime.UtcNow;
        long aid = admin.AgencyId!.Value;
        long uid = admin.Id;

        Lead L(string first, string last, string email, string title, string company, string city, string state, string country,
               string industry, string rating, int score, long statusId, int daysAgo) => new Lead
        {
            FirstName = first, LastName = last, Email = email, Title = title, CompanyName = company,
            City = city, State = state, Country = country,
            Industry = industry, LeadRating = rating, LeadScore = score,
            StatusId = statusId, AgencyId = aid, OwnerId = uid, CreatedBy = uid,
            CreatedAt = now.AddDays(-daysAgo), UpdatedAt = now.AddDays(-daysAgo),
            IsDeleted = false, IsPublic = false
        };

        var leads = new[]
        {
            // United States (8)
            L("Alice",   "Chen",       "alice.chen@novatech.io",       "VP of Engineering",      "NovaTech",          "San Francisco", "CA", "United States", "Technology",  "Hot",  88, qualifiedStatus, 12),
            L("James",   "Okafor",     "j.okafor@pinnaclehealth.com",  "Chief Medical Officer",  "Pinnacle Health",   "New York",      "NY", "United States", "Healthcare",  "Warm", 72, contactedStatus, 20),
            L("Maria",   "Santos",     "msantos@verdefinance.com",     "CFO",                    "Verde Finance",     "Chicago",       "IL", "United States", "Finance",     "Hot",  91, qualifiedStatus, 8),
            L("David",   "Nguyen",     "d.nguyen@clearwavemfg.com",    "Operations Director",    "Clearwave Mfg",     "Houston",       "TX", "United States", "Manufacturing","Warm",65, contactedStatus, 25),
            L("Emily",   "Blackwood",  "emily.b@horizonretail.com",    "Head of Partnerships",   "Horizon Retail",    "Seattle",       "WA", "United States", "Retail",      "Cold", 41, newStatus,       35),
            L("Michael", "Torres",     "m.torres@apexconsulting.com",  "Managing Partner",       "Apex Consulting",   "Austin",        "TX", "United States", "Consulting",  "Hot",  85, qualifiedStatus, 5),
            L("Sophie",  "Larkin",     "s.larkin@brightpath.edu",      "Director of IT",         "Brightpath Edu",    "Boston",        "MA", "United States", "Education",   "Warm", 60, contactedStatus, 18),
            L("Brandon", "Ellis",      "b.ellis@elevatelegal.com",     "IT Manager",             "Elevate Legal",     "Miami",         "FL", "United States", "Legal",       "Cold", 38, newStatus,       42),

            // United Kingdom (4)
            L("Oliver",  "Hartley",    "o.hartley@ukventures.co.uk",   "Investment Director",    "UK Ventures",       "London",        "England",  "United Kingdom", "Finance",     "Hot",  82, qualifiedStatus, 15),
            L("Charlotte","Whitmore",  "c.whitmore@healthbridgeuk.com","Clinical IT Lead",       "HealthBridge UK",   "Manchester",    "England",  "United Kingdom", "Healthcare",  "Warm", 68, contactedStatus, 22),
            L("Harry",   "Pemberton",  "h.pemberton@britlextile.com",  "Supply Chain Manager",   "Britlex Textiles",  "Birmingham",    "England",  "United Kingdom", "Manufacturing","Cold",44, newStatus,       38),
            L("Isla",    "MacGregor",  "i.macgregor@scotedtech.com",   "Head of Digital",        "ScotEdTech",        "Edinburgh",     "Scotland", "United Kingdom", "Education",   "Warm", 55, contactedStatus, 28),

            // Canada (3)
            L("Liam",    "Beaumont",   "l.beaumont@nordicsys.ca",      "CTO",                    "Nordic Systems",    "Toronto",       "ON", "Canada", "Technology",  "Hot",  79, qualifiedStatus, 10),
            L("Ava",     "Tremblay",   "a.tremblay@quebecfinance.ca",  "Finance Controller",     "Québec Finance",    "Montreal",      "QC", "Canada", "Finance",     "Warm", 63, contactedStatus, 30),
            L("Noah",    "Henderson",  "n.henderson@pacificretail.ca", "Marketing Director",     "Pacific Retail Co", "Vancouver",     "BC", "Canada", "Retail",      "Cold", 35, newStatus,       50),

            // Australia (2)
            L("Charlotte","Morrison",  "c.morrison@aushealth.com.au",  "Digital Health Lead",    "AusHealth Group",   "Sydney",        "NSW", "Australia", "Healthcare",  "Warm", 71, contactedStatus, 14),
            L("Jack",    "Thornton",   "j.thornton@oztech.com.au",     "Solutions Architect",    "OzTech",            "Melbourne",     "VIC", "Australia", "Technology",  "Hot",  84, qualifiedStatus, 7),

            // Germany (2)
            L("Lukas",   "Schneider",  "l.schneider@techwerk.de",      "Head of Engineering",    "TechWerk GmbH",     "Berlin",        "Berlin",  "Germany", "Technology",  "Hot",  87, qualifiedStatus, 9),
            L("Anna",    "Hoffmann",   "a.hoffmann@medfirst.de",       "IT Director",            "MedFirst AG",       "Munich",        "Bavaria", "Germany", "Healthcare",  "Warm", 66, contactedStatus, 19),

            // United Arab Emirates (1)
            L("Rania",   "Al-Farsi",   "r.alfarsi@gulfbizgroup.ae",    "Chief Digital Officer",  "Gulf Biz Group",    "Dubai",         "Dubai",   "United Arab Emirates", "Finance", "Hot", 90, qualifiedStatus, 6),
        };

        context.Leads.AddRange(leads);
        await context.SaveChangesAsync();
    }
}
