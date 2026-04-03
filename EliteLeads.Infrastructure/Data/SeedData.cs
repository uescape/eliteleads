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

        if (allExist)
            return;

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
}
