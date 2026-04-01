using EliteLeads.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EliteLeads.Infrastructure.Data;

public static class SeedData
{
    public static async Task EnsureSeedDataAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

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
}
