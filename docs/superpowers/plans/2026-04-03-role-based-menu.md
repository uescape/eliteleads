# Role-Based Menu (RBAC) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Seed a 29-item hierarchical menu into the database, implement a dynamic menu API driven by roles, restructure all Angular routes, and deliver an admin screen for assigning screens to roles.

**Architecture:** Backend uses `MenuService` (injected with `EliteLeadsDbContext` + `UserManager`) and a `MenusController` with 5 endpoints. Frontend replaces the hardcoded sidebar with an API call to `GET /api/menus/my-menus`, adds a `ComingSoonComponent` for 15 placeholder screens, and a `RoleScreensComponent` admin page. All entities (`Menu`, `RoleMenu`) already exist in the schema.

**Tech Stack:** ASP.NET Core 8, EF Core, ASP.NET Identity, Angular 19, PrimeNG 18, `ApiResponse<T>` wrapper pattern.

---

## File Map

### Backend (create/modify)

| File | Action |
|------|--------|
| `EliteLeads.Application/DTOs/MenuDto.cs` | Create — 4 DTOs |
| `EliteLeads.Application/Interfaces/IMenuService.cs` | Modify — replace empty stub with 5 signatures |
| `EliteLeads.Application/Services/MenuService.cs` | Create — 5 implementations |
| `EliteLeads.API/Controllers/MenusController.cs` | Create — 5 endpoints |
| `EliteLeads.API/Program.cs` | Modify — register MenuService |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Modify — add SeedMenusAsync + SeedRoleMenusAsync |

### Frontend (create/modify)

| File | Action |
|------|--------|
| `frontend/eliteleads-ui/src/app/core/models/menu.model.ts` | Create |
| `frontend/eliteleads-ui/src/app/core/services/menu.service.ts` | Create |
| `frontend/eliteleads-ui/src/app/shared/components/coming-soon/coming-soon.component.ts` | Create |
| `frontend/eliteleads-ui/src/app/features/auth/components/no-access/no-access.component.ts` | Create |
| `frontend/eliteleads-ui/src/app/app.routes.ts` | Rewrite |
| `frontend/eliteleads-ui/src/app/features/insights/insights.routes.ts` | Create |
| `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts` | Create |
| `frontend/eliteleads-ui/src/app/features/inventory/inventory.routes.ts` | Create |
| `frontend/eliteleads-ui/src/app/features/data/data.routes.ts` | Create |
| `frontend/eliteleads-ui/src/app/features/agencies/agencies.routes.ts` | Create |
| `frontend/eliteleads-ui/src/app/features/admin/admin.routes.ts` | Rewrite |
| `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.ts` | Create |
| `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.html` | Create |
| `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.scss` | Create |
| `frontend/eliteleads-ui/src/app/layout/layout.component.ts` | Modify |
| `frontend/eliteleads-ui/src/app/layout/layout.component.html` | Modify |
| `frontend/eliteleads-ui/src/app/layout/layout.component.scss` | Modify |

---

## Task 1: Backend — Create DTOs

**Files:**
- Create: `EliteLeads.Application/DTOs/MenuDto.cs`

- [ ] **Step 1: Create `MenuDto.cs`**

```csharp
namespace EliteLeads.Application.DTOs;

public class MenuItemDto
{
    public long MenuId { get; set; }
    public string MenuName { get; set; } = string.Empty;
    public string? MenuPath { get; set; }
    public long? ParentMenuId { get; set; }
    public int DisplayOrder { get; set; }
    public string? Icon { get; set; }
    public List<MenuItemDto> Children { get; set; } = new();
}

public class RoleDto
{
    public long RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
}

public class RoleMenuAssignmentDto
{
    public long RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public List<long> AssignedMenuIds { get; set; } = new();
}

public class UpdateRoleMenusDto
{
    public List<long> MenuIds { get; set; } = new();
}
```

- [ ] **Step 2: Commit**

```bash
git add EliteLeads.Application/DTOs/MenuDto.cs
git commit -m "feat: add menu DTOs (MenuItemDto, RoleDto, RoleMenuAssignmentDto)"
```

---

## Task 2: Backend — IMenuService Interface

**Files:**
- Modify: `EliteLeads.Application/Interfaces/IMenuService.cs`

- [ ] **Step 1: Replace the empty stub**

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IMenuService
{
    Task<ApiResponse<List<MenuItemDto>>> GetMenusForUserAsync(long userId);
    Task<ApiResponse<List<MenuItemDto>>> GetAllMenusAsync();
    Task<ApiResponse<List<RoleDto>>> GetAllRolesAsync();
    Task<ApiResponse<RoleMenuAssignmentDto>> GetRoleMenuAssignmentAsync(long roleId);
    Task<ApiResponse<object>> UpdateRoleMenusAsync(long roleId, List<long> menuIds);
}
```

- [ ] **Step 2: Commit**

```bash
git add EliteLeads.Application/Interfaces/IMenuService.cs
git commit -m "feat: define IMenuService with 5 method signatures"
```

---

## Task 3: Backend — MenuService Implementation

**Files:**
- Create: `EliteLeads.Application/Services/MenuService.cs`

- [ ] **Step 1: Create `MenuService.cs`**

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class MenuService : IMenuService
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public MenuService(
        EliteLeadsDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<ApiResponse<List<MenuItemDto>>> GetMenusForUserAsync(long userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse<List<MenuItemDto>>.Fail("User not found.");

        var roleNames = await _userManager.GetRolesAsync(user);
        var roleIds = await _context.Roles
            .Where(r => roleNames.Contains(r.Name!))
            .Select(r => r.Id)
            .ToListAsync();

        var assignedMenuIds = await _context.RoleMenus
            .Where(rm => roleIds.Contains(rm.RoleId))
            .Select(rm => rm.MenuId)
            .Distinct()
            .ToListAsync();

        var leafMenus = await _context.Menus
            .Where(m => assignedMenuIds.Contains(m.MenuId) && m.IsDeleted != true)
            .AsNoTracking()
            .ToListAsync();

        // Also load parent menus that are not already in the assigned set
        var parentIds = leafMenus
            .Where(m => m.ParentMenuId.HasValue)
            .Select(m => m.ParentMenuId!.Value)
            .Distinct()
            .Where(id => !assignedMenuIds.Contains(id))
            .ToList();

        if (parentIds.Count > 0)
        {
            var parents = await _context.Menus
                .Where(m => parentIds.Contains(m.MenuId) && m.IsDeleted != true)
                .AsNoTracking()
                .ToListAsync();
            leafMenus.AddRange(parents);
        }

        var tree = BuildTree(leafMenus);
        return ApiResponse<List<MenuItemDto>>.Ok(tree);
    }

    public async Task<ApiResponse<List<MenuItemDto>>> GetAllMenusAsync()
    {
        var menus = await _context.Menus
            .Where(m => m.IsDeleted != true)
            .AsNoTracking()
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync();

        var result = menus.Select(m => new MenuItemDto
        {
            MenuId = m.MenuId,
            MenuName = m.MenuName,
            MenuPath = m.MenuPath,
            ParentMenuId = m.ParentMenuId,
            DisplayOrder = m.DisplayOrder ?? 0,
            Icon = m.Icon
        }).ToList();

        return ApiResponse<List<MenuItemDto>>.Ok(result);
    }

    public async Task<ApiResponse<List<RoleDto>>> GetAllRolesAsync()
    {
        var roles = await _roleManager.Roles
            .OrderBy(r => r.Name)
            .Select(r => new RoleDto { RoleId = r.Id, RoleName = r.Name! })
            .ToListAsync();

        return ApiResponse<List<RoleDto>>.Ok(roles);
    }

    public async Task<ApiResponse<RoleMenuAssignmentDto>> GetRoleMenuAssignmentAsync(long roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
            return ApiResponse<RoleMenuAssignmentDto>.Fail("Role not found.");

        var assignedMenuIds = await _context.RoleMenus
            .Where(rm => rm.RoleId == roleId)
            .Select(rm => rm.MenuId)
            .ToListAsync();

        var dto = new RoleMenuAssignmentDto
        {
            RoleId = roleId,
            RoleName = role.Name!,
            AssignedMenuIds = assignedMenuIds
        };

        return ApiResponse<RoleMenuAssignmentDto>.Ok(dto);
    }

    public async Task<ApiResponse<object>> UpdateRoleMenusAsync(long roleId, List<long> menuIds)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
            return ApiResponse<object>.Fail("Role not found.");

        var existing = await _context.RoleMenus
            .Where(rm => rm.RoleId == roleId)
            .ToListAsync();

        _context.RoleMenus.RemoveRange(existing);

        var newEntries = menuIds.Select(menuId => new RoleMenu
        {
            RoleId = roleId,
            MenuId = menuId,
            GrantedAt = DateTime.UtcNow
        }).ToList();

        await _context.RoleMenus.AddRangeAsync(newEntries);
        await _context.SaveChangesAsync();

        return ApiResponse<object>.Ok(new { });
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static List<MenuItemDto> BuildTree(List<Menu> menus)
    {
        return menus
            .Where(m => m.ParentMenuId == null)
            .OrderBy(m => m.DisplayOrder)
            .Select(parent => new MenuItemDto
            {
                MenuId = parent.MenuId,
                MenuName = parent.MenuName,
                MenuPath = parent.MenuPath,
                ParentMenuId = parent.ParentMenuId,
                DisplayOrder = parent.DisplayOrder ?? 0,
                Icon = parent.Icon,
                Children = menus
                    .Where(c => c.ParentMenuId == parent.MenuId)
                    .OrderBy(c => c.DisplayOrder)
                    .Select(c => new MenuItemDto
                    {
                        MenuId = c.MenuId,
                        MenuName = c.MenuName,
                        MenuPath = c.MenuPath,
                        ParentMenuId = c.ParentMenuId,
                        DisplayOrder = c.DisplayOrder ?? 0,
                        Icon = c.Icon
                    })
                    .ToList()
            })
            .ToList();
    }
}
```

- [ ] **Step 2: Build check**

```bash
dotnet build EliteLeads.Application 2>&1 | tail -10
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.Application/Services/MenuService.cs
git commit -m "feat: implement MenuService with tree-building and role assignment"
```

---

## Task 4: Backend — MenusController

**Files:**
- Create: `EliteLeads.API/Controllers/MenusController.cs`

- [ ] **Step 1: Create `MenusController.cs`**

```csharp
using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MenusController : ControllerBase
{
    private readonly IMenuService _menuService;

    public MenusController(IMenuService menuService)
    {
        _menuService = menuService;
    }

    /// <summary>Returns the menu tree for the currently authenticated user.</summary>
    [HttpGet("my-menus")]
    public async Task<IActionResult> GetMyMenus()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var result = await _menuService.GetMenusForUserAsync(userId);
        return Ok(result);
    }

    /// <summary>Returns the full flat menu list (admin use).</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllMenus()
    {
        var result = await _menuService.GetAllMenusAsync();
        return Ok(result);
    }

    /// <summary>Returns all roles with IDs for the assignment dropdown.</summary>
    [HttpGet("roles")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllRoles()
    {
        var result = await _menuService.GetAllRolesAsync();
        return Ok(result);
    }

    /// <summary>Returns a role's currently assigned menu IDs.</summary>
    [HttpGet("roles/{roleId:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetRoleMenuAssignment(long roleId)
    {
        var result = await _menuService.GetRoleMenuAssignmentAsync(roleId);
        if (!result.Success)
            return NotFound(result);
        return Ok(result);
    }

    /// <summary>Replaces all menu assignments for a role.</summary>
    [HttpPut("roles/{roleId:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRoleMenus(long roleId, [FromBody] UpdateRoleMenusDto dto)
    {
        var result = await _menuService.UpdateRoleMenusAsync(roleId, dto.MenuIds);
        if (!result.Success)
            return BadRequest(result);
        return Ok(result);
    }
}
```

- [ ] **Step 2: Build check**

```bash
dotnet build EliteLeads.API 2>&1 | tail -10
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.API/Controllers/MenusController.cs
git commit -m "feat: add MenusController with 5 endpoints"
```

---

## Task 5: Backend — DI Registration + Menu Seeding

**Files:**
- Modify: `EliteLeads.API/Program.cs`
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs`

- [ ] **Step 1: Register MenuService in `Program.cs`**

After the `ILookupService` registration line (line ~81), add:

```csharp
builder.Services.AddScoped<IMenuService, MenuService>();
```

- [ ] **Step 2: Add menu seeding to `SeedData.cs`**

Add two new private methods at the end of the `SeedData` class, and call them from `EnsureSeedDataAsync`. Replace the full file content with:

```csharp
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
        await SeedMenusAsync(context);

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

        await SeedRoleMenusAsync(context, roleManager);
    }

    private static async Task SeedMenusAsync(EliteLeadsDbContext context)
    {
        if (await context.Menus.AnyAsync())
            return;

        var now = DateTime.UtcNow;

        // Parents first (no ParentMenuId)
        var parents = new[]
        {
            new Menu { MenuName = "Insights",       MenuPath = null, ParentMenuId = null, DisplayOrder = 1, Icon = "pi pi-chart-bar",  IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Lead Center",    MenuPath = null, ParentMenuId = null, DisplayOrder = 2, Icon = "pi pi-users",      IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Inventory",      MenuPath = null, ParentMenuId = null, DisplayOrder = 3, Icon = "pi pi-box",        IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Data",           MenuPath = null, ParentMenuId = null, DisplayOrder = 4, Icon = "pi pi-database",   IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Agencies",       MenuPath = null, ParentMenuId = null, DisplayOrder = 5, Icon = "pi pi-building",   IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Settings/Admin", MenuPath = null, ParentMenuId = null, DisplayOrder = 6, Icon = "pi pi-cog",        IsDeleted = false, CreatedAt = now },
        };

        await context.Menus.AddRangeAsync(parents);
        await context.SaveChangesAsync();

        // Re-query to get assigned IDs
        var saved = await context.Menus.AsNoTracking().ToListAsync();
        long InsightsId()      => saved.First(m => m.MenuName == "Insights").MenuId;
        long LeadCenterId()    => saved.First(m => m.MenuName == "Lead Center").MenuId;
        long InventoryId()     => saved.First(m => m.MenuName == "Inventory").MenuId;
        long DataId()          => saved.First(m => m.MenuName == "Data").MenuId;
        long AgenciesId()      => saved.First(m => m.MenuName == "Agencies").MenuId;
        long SettingsAdminId() => saved.First(m => m.MenuName == "Settings/Admin").MenuId;

        var children = new[]
        {
            // Insights
            new Menu { MenuName = "Global Dashboard",    MenuPath = "/insights/dashboard",            ParentMenuId = InsightsId(),      DisplayOrder = 1, Icon = "pi pi-chart-line",  IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Agency Performance",  MenuPath = "/insights/agency-performance",   ParentMenuId = InsightsId(),      DisplayOrder = 2, Icon = "pi pi-building",    IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Lead Velocity",       MenuPath = "/insights/lead-velocity",        ParentMenuId = InsightsId(),      DisplayOrder = 3, Icon = "pi pi-bolt",        IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Conversion Reports",  MenuPath = "/insights/conversion-reports",   ParentMenuId = InsightsId(),      DisplayOrder = 4, Icon = "pi pi-chart-bar",   IsDeleted = false, CreatedAt = now },
            // Lead Center
            new Menu { MenuName = "Search",              MenuPath = "/leads/search",                  ParentMenuId = LeadCenterId(),    DisplayOrder = 1, Icon = "pi pi-search",      IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "My Active Pipeline",  MenuPath = "/leads/pipeline",                ParentMenuId = LeadCenterId(),    DisplayOrder = 2, Icon = "pi pi-filter",      IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Unassigned Pool",     MenuPath = "/leads/unassigned",              ParentMenuId = LeadCenterId(),    DisplayOrder = 3, Icon = "pi pi-inbox",       IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Task Scheduler",      MenuPath = "/leads/tasks",                   ParentMenuId = LeadCenterId(),    DisplayOrder = 4, Icon = "pi pi-calendar",    IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Lost & Archived",     MenuPath = "/leads/archived",                ParentMenuId = LeadCenterId(),    DisplayOrder = 5, Icon = "pi pi-archive",     IsDeleted = false, CreatedAt = now },
            // Inventory
            new Menu { MenuName = "Live Listings",       MenuPath = "/inventory/listings",            ParentMenuId = InventoryId(),     DisplayOrder = 1, Icon = "pi pi-list",        IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Interactive Map",     MenuPath = "/inventory/map",                 ParentMenuId = InventoryId(),     DisplayOrder = 2, Icon = "pi pi-map",         IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Inventory Logs",      MenuPath = "/inventory/logs",                ParentMenuId = InventoryId(),     DisplayOrder = 3, Icon = "pi pi-history",     IsDeleted = false, CreatedAt = now },
            // Data
            new Menu { MenuName = "API Configuration",   MenuPath = "/data/api-config",               ParentMenuId = DataId(),          DisplayOrder = 1, Icon = "pi pi-cog",         IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Webhook Monitor",     MenuPath = "/data/webhooks",                 ParentMenuId = DataId(),          DisplayOrder = 2, Icon = "pi pi-share-alt",   IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Bulk Import Hub",     MenuPath = "/data/import",                   ParentMenuId = DataId(),          DisplayOrder = 3, Icon = "pi pi-upload",      IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Source Mapping",      MenuPath = "/data/source-mapping",           ParentMenuId = DataId(),          DisplayOrder = 4, Icon = "pi pi-sitemap",     IsDeleted = false, CreatedAt = now },
            // Agencies
            new Menu { MenuName = "Agency Directory",    MenuPath = "/agencies/directory",            ParentMenuId = AgenciesId(),      DisplayOrder = 1, Icon = "pi pi-list",        IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Commission Manager",  MenuPath = "/agencies/commissions",          ParentMenuId = AgenciesId(),      DisplayOrder = 2, Icon = "pi pi-percentage",  IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Payout Records",      MenuPath = "/agencies/payouts",              ParentMenuId = AgenciesId(),      DisplayOrder = 3, Icon = "pi pi-wallet",      IsDeleted = false, CreatedAt = now },
            // Settings/Admin
            new Menu { MenuName = "Staff Accounts",      MenuPath = "/admin/staff",                   ParentMenuId = SettingsAdminId(), DisplayOrder = 1, Icon = "pi pi-user",        IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Roles & RBAC",        MenuPath = "/admin/rbac",                    ParentMenuId = SettingsAdminId(), DisplayOrder = 2, Icon = "pi pi-lock",        IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "System Audit Trail",  MenuPath = "/admin/audit",                   ParentMenuId = SettingsAdminId(), DisplayOrder = 3, Icon = "pi pi-shield",      IsDeleted = false, CreatedAt = now },
            new Menu { MenuName = "Global Config",       MenuPath = "/admin/config",                  ParentMenuId = SettingsAdminId(), DisplayOrder = 4, Icon = "pi pi-sliders-h",   IsDeleted = false, CreatedAt = now },
        };

        await context.Menus.AddRangeAsync(children);
        await context.SaveChangesAsync();
    }

    private static async Task SeedRoleMenusAsync(EliteLeadsDbContext context, RoleManager<ApplicationRole> roleManager)
    {
        if (await context.RoleMenus.AnyAsync())
            return;

        var allMenus = await context.Menus.AsNoTracking().ToListAsync();
        if (allMenus.Count == 0)
            return;

        long MenuId(string name) => allMenus.First(m => m.MenuName == name).MenuId;

        var adminRole   = await roleManager.FindByNameAsync("Admin");
        var managerRole = await roleManager.FindByNameAsync("Sales Manager");
        var repRole     = await roleManager.FindByNameAsync("Sales Rep");
        var viewerRole  = await roleManager.FindByNameAsync("Viewer");

        if (adminRole == null || managerRole == null || repRole == null || viewerRole == null)
            return; // Roles not yet seeded — will be called again on next startup

        var now = DateTime.UtcNow;
        var entries = new List<RoleMenu>();

        // Admin — all menus
        foreach (var menu in allMenus)
            entries.Add(new RoleMenu { RoleId = adminRole.Id, MenuId = menu.MenuId, GrantedAt = now });

        // Sales Manager — Insights (all), Lead Center (all), Agencies (Directory only) + their parents
        var managerMenus = new[]
        {
            "Insights", "Global Dashboard", "Agency Performance", "Lead Velocity", "Conversion Reports",
            "Lead Center", "Search", "My Active Pipeline", "Unassigned Pool", "Task Scheduler", "Lost & Archived",
            "Agencies", "Agency Directory"
        };
        foreach (var name in managerMenus)
            entries.Add(new RoleMenu { RoleId = managerRole.Id, MenuId = MenuId(name), GrantedAt = now });

        // Sales Rep — Insights (Dashboard only), Lead Center (Search, Pipeline, Tasks) + their parents
        var repMenus = new[]
        {
            "Insights", "Global Dashboard",
            "Lead Center", "Search", "My Active Pipeline", "Task Scheduler"
        };
        foreach (var name in repMenus)
            entries.Add(new RoleMenu { RoleId = repRole.Id, MenuId = MenuId(name), GrantedAt = now });

        // Viewer — Insights (Dashboard, Conversion Reports) + parent
        var viewerMenus = new[]
        {
            "Insights", "Global Dashboard", "Conversion Reports"
        };
        foreach (var name in viewerMenus)
            entries.Add(new RoleMenu { RoleId = viewerRole.Id, MenuId = MenuId(name), GrantedAt = now });

        await context.RoleMenus.AddRangeAsync(entries);
        await context.SaveChangesAsync();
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
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Website", ValueText = "WEBSITE", Description = "Inbound from website" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Referral", ValueText = "REFERRAL", Description = "Referred by existing client" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Cold Call", ValueText = "COLD_CALL", Description = "Outbound cold call" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Email Campaign", ValueText = "EMAIL_CAMPAIGN", Description = "From email marketing" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Social Media", ValueText = "SOCIAL_MEDIA", Description = "From social media channels" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Trade Show", ValueText = "TRADE_SHOW", Description = "Met at trade show" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Partner", ValueText = "PARTNER", Description = "Through partner network" },
            new() { TypeCode = "LEAD_SOURCE", DisplayText = "Other", ValueText = "OTHER", Description = "Other sources" },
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
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "1-10", ValueText = "1-10", Description = "Startup" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "11-50", ValueText = "11-50", Description = "Small business" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "51-200", ValueText = "51-200", Description = "Mid-size" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "201-1000", ValueText = "201-1000", Description = "Large" },
            new() { TypeCode = "COMPANY_SIZE", DisplayText = "1000+", ValueText = "1000+", Description = "Enterprise" },
            new() { TypeCode = "PRIORITY", DisplayText = "Low", ValueText = "LOW", CustomParam = "#22C55E" },
            new() { TypeCode = "PRIORITY", DisplayText = "Medium", ValueText = "MEDIUM", CustomParam = "#F59E0B" },
            new() { TypeCode = "PRIORITY", DisplayText = "High", ValueText = "HIGH", CustomParam = "#EF4444" },
            new() { TypeCode = "PRIORITY", DisplayText = "Critical", ValueText = "CRITICAL", CustomParam = "#7C3AED" },
            new() { TypeCode = "COUNTRY", DisplayText = "United States", ValueText = "US" },
            new() { TypeCode = "COUNTRY", DisplayText = "United Kingdom", ValueText = "GB" },
            new() { TypeCode = "COUNTRY", DisplayText = "Canada", ValueText = "CA" },
            new() { TypeCode = "COUNTRY", DisplayText = "Australia", ValueText = "AU" },
            new() { TypeCode = "COUNTRY", DisplayText = "United Arab Emirates", ValueText = "AE" },
            new() { TypeCode = "COUNTRY", DisplayText = "India", ValueText = "IN" },
            new() { TypeCode = "COUNTRY", DisplayText = "Germany", ValueText = "DE" },
            new() { TypeCode = "COUNTRY", DisplayText = "France", ValueText = "FR" },
            new() { TypeCode = "COUNTRY", DisplayText = "Pakistan", ValueText = "PK" },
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
```

- [ ] **Step 3: Build and run API briefly to verify seeding**

```bash
dotnet build EliteLeads.API 2>&1 | tail -5
```

Expected: `Build succeeded.`

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.API/Program.cs EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "feat: register MenuService, seed 29 menus and RoleMenu assignments"
```

---

## Task 6: Frontend — Menu Model + Service

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/models/menu.model.ts`
- Create: `frontend/eliteleads-ui/src/app/core/services/menu.service.ts`

All paths below are relative to `frontend/eliteleads-ui/`.

- [ ] **Step 1: Create `src/app/core/models/menu.model.ts`**

```typescript
export interface MenuItemDto {
  menuId: number;
  menuName: string;
  menuPath: string | null;
  parentMenuId: number | null;
  displayOrder: number;
  icon: string | null;
  children: MenuItemDto[];
}

export interface RoleDto {
  roleId: number;
  roleName: string;
}

export interface RoleMenuAssignmentDto {
  roleId: number;
  roleName: string;
  assignedMenuIds: number[];
}
```

- [ ] **Step 2: Create `src/app/core/services/menu.service.ts`**

```typescript
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { MenuItemDto, RoleDto, RoleMenuAssignmentDto } from '../models/menu.model';

@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly apiUrl = `${environment.apiUrl}/menus`;

  constructor(private http: HttpClient) {}

  getMyMenus(): Observable<ApiResponse<MenuItemDto[]>> {
    return this.http.get<ApiResponse<MenuItemDto[]>>(`${this.apiUrl}/my-menus`);
  }

  getAllMenus(): Observable<ApiResponse<MenuItemDto[]>> {
    return this.http.get<ApiResponse<MenuItemDto[]>>(this.apiUrl);
  }

  getAllRoles(): Observable<ApiResponse<RoleDto[]>> {
    return this.http.get<ApiResponse<RoleDto[]>>(`${this.apiUrl}/roles`);
  }

  getRoleMenus(roleId: number): Observable<ApiResponse<RoleMenuAssignmentDto>> {
    return this.http.get<ApiResponse<RoleMenuAssignmentDto>>(`${this.apiUrl}/roles/${roleId}`);
  }

  updateRoleMenus(roleId: number, menuIds: number[]): Observable<ApiResponse<object>> {
    return this.http.put<ApiResponse<object>>(`${this.apiUrl}/roles/${roleId}`, { menuIds });
  }
}
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/menu.model.ts \
        frontend/eliteleads-ui/src/app/core/services/menu.service.ts
git commit -m "feat: add MenuItemDto model and MenuService"
```

---

## Task 7: Frontend — ComingSoonComponent

**Files:**
- Create: `frontend/eliteleads-ui/src/app/shared/components/coming-soon/coming-soon.component.ts`

- [ ] **Step 1: Create the shared placeholder component**

```typescript
import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { CardModule } from 'primeng/card';

@Component({
  selector: 'app-coming-soon',
  standalone: true,
  imports: [CardModule],
  template: `
    <div class="coming-soon-wrapper">
      <p-card>
        <div class="coming-soon-content">
          <i class="pi pi-wrench coming-soon-icon"></i>
          <h2 class="coming-soon-title">{{ title }}</h2>
          <p class="coming-soon-message">This screen is coming soon.</p>
        </div>
      </p-card>
    </div>
  `,
  styles: [`
    .coming-soon-wrapper {
      display: flex;
      align-items: center;
      justify-content: center;
      min-height: 60vh;
      padding: 2rem;
    }
    .coming-soon-content {
      text-align: center;
      padding: 2rem 3rem;
    }
    .coming-soon-icon {
      font-size: 3rem;
      color: var(--p-primary-400);
      margin-bottom: 1rem;
      display: block;
    }
    .coming-soon-title {
      font-size: 1.5rem;
      font-weight: 700;
      color: var(--el-content-text);
      margin: 0 0 0.5rem;
    }
    .coming-soon-message {
      color: var(--p-text-muted-color);
      margin: 0;
    }
  `]
})
export class ComingSoonComponent implements OnInit {
  title = '';

  constructor(private route: ActivatedRoute) {}

  ngOnInit(): void {
    this.title = this.route.snapshot.data['title'] ?? 'Coming Soon';
  }
}
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/components/coming-soon/coming-soon.component.ts
git commit -m "feat: add shared ComingSoonComponent for placeholder screens"
```

---

## Task 8: Frontend — NoAccessComponent

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/auth/components/no-access/no-access.component.ts`

- [ ] **Step 1: Create the no-access page**

```typescript
import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { AuthService } from '../../../../core/services/auth.service';

@Component({
  selector: 'app-no-access',
  standalone: true,
  imports: [ButtonModule],
  template: `
    <div class="no-access-wrapper">
      <div class="no-access-card">
        <i class="pi pi-lock no-access-icon"></i>
        <h1 class="no-access-title">No Access</h1>
        <p class="no-access-message">
          You don't have access to any screens.<br>
          Please contact your administrator.
        </p>
        <p-button
          label="Logout"
          icon="pi pi-sign-out"
          severity="secondary"
          (onClick)="logout()"
        />
      </div>
    </div>
  `,
  styles: [`
    .no-access-wrapper {
      display: flex;
      align-items: center;
      justify-content: center;
      min-height: 100vh;
      background: var(--el-content-bg, #f0f4fb);
    }
    .no-access-card {
      text-align: center;
      padding: 3rem;
      background: var(--p-surface-0, #fff);
      border-radius: 16px;
      box-shadow: 0 4px 24px rgba(0,0,0,0.08);
      max-width: 420px;
      width: 100%;
    }
    .no-access-icon {
      font-size: 3.5rem;
      color: var(--p-primary-400);
      display: block;
      margin-bottom: 1.25rem;
    }
    .no-access-title {
      font-size: 1.75rem;
      font-weight: 700;
      margin: 0 0 0.75rem;
      color: var(--el-content-text, #1e293b);
    }
    .no-access-message {
      color: var(--p-text-muted-color);
      line-height: 1.6;
      margin: 0 0 1.5rem;
    }
  `]
})
export class NoAccessComponent {
  constructor(private authService: AuthService, private router: Router) {}

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }
}
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/auth/components/no-access/no-access.component.ts
git commit -m "feat: add NoAccessComponent for users with no assigned screens"
```

---

## Task 9: Frontend — Route Restructure

**Files:**
- Rewrite: `frontend/eliteleads-ui/src/app/app.routes.ts`
- Create: `frontend/eliteleads-ui/src/app/features/insights/insights.routes.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts`
- Create: `frontend/eliteleads-ui/src/app/features/inventory/inventory.routes.ts`
- Create: `frontend/eliteleads-ui/src/app/features/data/data.routes.ts`
- Create: `frontend/eliteleads-ui/src/app/features/agencies/agencies.routes.ts`

- [ ] **Step 1: Create `src/app/features/insights/insights.routes.ts`**

```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const INSIGHTS_ROUTES: Routes = [
  {
    path: 'dashboard',
    loadComponent: () => import('../dashboard/components/dashboard/dashboard.component').then(m => m.DashboardComponent)
  },
  {
    path: 'agency-performance',
    component: ComingSoonComponent,
    data: { title: 'Agency Performance' }
  },
  {
    path: 'lead-velocity',
    component: ComingSoonComponent,
    data: { title: 'Lead Velocity' }
  },
  {
    path: 'conversion-reports',
    component: ComingSoonComponent,
    data: { title: 'Conversion Reports' }
  },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
];
```

- [ ] **Step 2: Create `src/app/features/lead-center/lead-center.routes.ts`**

```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const LEAD_CENTER_ROUTES: Routes = [
  {
    path: 'search',
    loadComponent: () => import('../leads/components/lead-list/lead-list.component').then(m => m.LeadListComponent)
  },
  {
    path: 'pipeline',
    component: ComingSoonComponent,
    data: { title: 'My Active Pipeline' }
  },
  {
    path: 'unassigned',
    component: ComingSoonComponent,
    data: { title: 'Unassigned Pool' }
  },
  {
    path: 'tasks',
    component: ComingSoonComponent,
    data: { title: 'Task Scheduler' }
  },
  {
    path: 'archived',
    component: ComingSoonComponent,
    data: { title: 'Lost & Archived' }
  },
  { path: '', redirectTo: 'search', pathMatch: 'full' }
];
```

- [ ] **Step 3: Create `src/app/features/inventory/inventory.routes.ts`**

```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const INVENTORY_ROUTES: Routes = [
  {
    path: 'listings',
    component: ComingSoonComponent,
    data: { title: 'Live Listings' }
  },
  {
    path: 'map',
    component: ComingSoonComponent,
    data: { title: 'Interactive Map' }
  },
  {
    path: 'logs',
    component: ComingSoonComponent,
    data: { title: 'Inventory Logs' }
  },
  { path: '', redirectTo: 'listings', pathMatch: 'full' }
];
```

- [ ] **Step 4: Create `src/app/features/data/data.routes.ts`**

```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const DATA_ROUTES: Routes = [
  {
    path: 'api-config',
    component: ComingSoonComponent,
    data: { title: 'API Configuration' }
  },
  {
    path: 'webhooks',
    component: ComingSoonComponent,
    data: { title: 'Webhook Monitor' }
  },
  {
    path: 'import',
    component: ComingSoonComponent,
    data: { title: 'Bulk Import Hub' }
  },
  {
    path: 'source-mapping',
    component: ComingSoonComponent,
    data: { title: 'Source Mapping' }
  },
  { path: '', redirectTo: 'api-config', pathMatch: 'full' }
];
```

- [ ] **Step 5: Create `src/app/features/agencies/agencies.routes.ts`**

```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const AGENCIES_ROUTES: Routes = [
  {
    path: 'directory',
    loadComponent: () => import('../companies/components/company-list/company-list.component').then(m => m.CompanyListComponent)
  },
  {
    path: 'commissions',
    component: ComingSoonComponent,
    data: { title: 'Commission Manager' }
  },
  {
    path: 'payouts',
    component: ComingSoonComponent,
    data: { title: 'Payout Records' }
  },
  { path: '', redirectTo: 'directory', pathMatch: 'full' }
];
```

- [ ] **Step 6: Rewrite `src/app/app.routes.ts`**

```typescript
import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { LayoutComponent } from './layout/layout.component';

export const routes: Routes = [
  // Auth
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then(m => m.AUTH_ROUTES)
  },
  // No-access (outside layout shell)
  {
    path: 'no-access',
    loadComponent: () => import('./features/auth/components/no-access/no-access.component').then(m => m.NoAccessComponent)
  },
  // Authenticated layout shell
  {
    path: '',
    component: LayoutComponent,
    canActivate: [authGuard],
    children: [
      // Insights
      {
        path: 'insights',
        loadChildren: () => import('./features/insights/insights.routes').then(m => m.INSIGHTS_ROUTES)
      },
      // Lead Center
      {
        path: 'leads',
        loadChildren: () => import('./features/lead-center/lead-center.routes').then(m => m.LEAD_CENTER_ROUTES)
      },
      // Inventory
      {
        path: 'inventory',
        loadChildren: () => import('./features/inventory/inventory.routes').then(m => m.INVENTORY_ROUTES)
      },
      // Data
      {
        path: 'data',
        loadChildren: () => import('./features/data/data.routes').then(m => m.DATA_ROUTES)
      },
      // Agencies
      {
        path: 'agencies',
        loadChildren: () => import('./features/agencies/agencies.routes').then(m => m.AGENCIES_ROUTES)
      },
      // Admin
      {
        path: 'admin',
        loadChildren: () => import('./features/admin/admin.routes').then(m => m.ADMIN_ROUTES)
      },
      // Profile (unchanged)
      {
        path: 'profile',
        loadComponent: () => import('./features/admin/components/profile/profile.component').then(m => m.ProfileComponent)
      },
      // Legacy redirects
      { path: 'dashboard', redirectTo: '/insights/dashboard', pathMatch: 'full' },
      { path: 'companies', redirectTo: '/agencies/directory', pathMatch: 'full' },
      // Default
      { path: '', redirectTo: '/insights/dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: '/insights/dashboard' }
];
```

- [ ] **Step 7: Commit**

```bash
git add frontend/eliteleads-ui/src/app/app.routes.ts \
        frontend/eliteleads-ui/src/app/features/insights/insights.routes.ts \
        frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts \
        frontend/eliteleads-ui/src/app/features/inventory/inventory.routes.ts \
        frontend/eliteleads-ui/src/app/features/data/data.routes.ts \
        frontend/eliteleads-ui/src/app/features/agencies/agencies.routes.ts
git commit -m "feat: restructure routes into feature groups with 5 legacy redirects"
```

---

## Task 10: Frontend — Admin Routes + RoleScreensComponent

**Files:**
- Rewrite: `frontend/eliteleads-ui/src/app/features/admin/admin.routes.ts`
- Create: `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.scss`

- [ ] **Step 1: Rewrite `src/app/features/admin/admin.routes.ts`**

```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'staff',
    loadComponent: () => import('./components/user-list/user-list.component').then(m => m.UserListComponent)
  },
  {
    path: 'rbac',
    loadComponent: () => import('./components/role-screens/role-screens.component').then(m => m.RoleScreensComponent)
  },
  {
    path: 'audit',
    component: ComingSoonComponent,
    data: { title: 'System Audit Trail' }
  },
  {
    path: 'config',
    loadComponent: () => import('./components/lookup-list/lookup-list.component').then(m => m.LookupListComponent)
  },
  {
    path: '',
    loadComponent: () => import('./components/admin-dashboard/admin-dashboard.component').then(m => m.AdminDashboardComponent)
  },
  // Legacy redirects for old admin paths
  { path: 'users', redirectTo: 'staff', pathMatch: 'full' },
  { path: 'lookups', redirectTo: 'config', pathMatch: 'full' }
];
```

- [ ] **Step 2: Create `role-screens.component.ts`**

```typescript
import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { ButtonModule } from 'primeng/button';
import { ToastModule } from 'primeng/toast';
import { CardModule } from 'primeng/card';
import { MessageService } from 'primeng/api';
import { MenuService } from '../../../../core/services/menu.service';
import { MenuItemDto, RoleDto } from '../../../../core/models/menu.model';

@Component({
  selector: 'app-role-screens',
  standalone: true,
  imports: [CommonModule, FormsModule, SelectModule, CheckboxModule, ButtonModule, ToastModule, CardModule],
  providers: [MessageService],
  templateUrl: './role-screens.component.html',
  styleUrl: './role-screens.component.scss'
})
export class RoleScreensComponent implements OnInit {
  roles: { label: string; value: number }[] = [];
  allMenus: MenuItemDto[] = [];
  selectedRoleId: number | null = null;
  selectedMenuIds = new Set<number>();
  loading = false;
  saving = false;

  constructor(private menuService: MenuService, private messageService: MessageService) {}

  ngOnInit(): void {
    this.loading = true;
    forkJoin({
      roles: this.menuService.getAllRoles(),
      menus: this.menuService.getAllMenus()
    }).subscribe({
      next: ({ roles, menus }) => {
        this.roles = (roles.data ?? []).map((r: RoleDto) => ({ label: r.roleName, value: r.roleId }));
        this.allMenus = menus.data ?? [];
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  onRoleChange(): void {
    if (this.selectedRoleId == null) return;
    this.selectedMenuIds.clear();
    this.menuService.getRoleMenus(this.selectedRoleId).subscribe(res => {
      (res.data?.assignedMenuIds ?? []).forEach(id => this.selectedMenuIds.add(id));
    });
  }

  isSelected(menuId: number): boolean {
    return this.selectedMenuIds.has(menuId);
  }

  toggleMenu(menu: MenuItemDto): void {
    if (this.selectedMenuIds.has(menu.menuId)) {
      this.selectedMenuIds.delete(menu.menuId);
      // If no siblings remain checked, remove the parent too
      if (menu.parentMenuId != null) {
        const parent = this.allMenus.find(m => m.menuId === menu.parentMenuId);
        const siblings = this.allMenus.filter(m => m.parentMenuId === menu.parentMenuId);
        const anyChecked = siblings.some(s => s.menuId !== menu.menuId && this.selectedMenuIds.has(s.menuId));
        if (!anyChecked && parent) {
          this.selectedMenuIds.delete(parent.menuId);
        }
      }
    } else {
      this.selectedMenuIds.add(menu.menuId);
      // Auto-include parent
      if (menu.parentMenuId != null) {
        this.selectedMenuIds.add(menu.parentMenuId);
      }
    }
  }

  // Leaf menus: menus with a MenuPath (non-null path = navigable screen)
  get leafMenus(): MenuItemDto[] {
    return this.allMenus.filter(m => m.menuPath != null);
  }

  // Parent menus that have at least one leaf child
  get parentMenus(): MenuItemDto[] {
    const parentIds = new Set(this.leafMenus.map(m => m.parentMenuId).filter(id => id != null));
    return this.allMenus
      .filter(m => parentIds.has(m.menuId))
      .sort((a, b) => a.displayOrder - b.displayOrder);
  }

  childrenOf(parentId: number): MenuItemDto[] {
    return this.allMenus
      .filter(m => m.parentMenuId === parentId && m.menuPath != null)
      .sort((a, b) => a.displayOrder - b.displayOrder);
  }

  save(): void {
    if (this.selectedRoleId == null) return;
    this.saving = true;
    const menuIds = Array.from(this.selectedMenuIds);
    this.menuService.updateRoleMenus(this.selectedRoleId, menuIds).subscribe({
      next: () => {
        this.saving = false;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Role screens updated successfully.' });
      },
      error: () => {
        this.saving = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save role screens.' });
      }
    });
  }
}
```

- [ ] **Step 3: Create `role-screens.component.html`**

```html
<p-toast />

<div class="role-screens-page">
  <div class="page-header">
    <h2>Roles &amp; RBAC</h2>
    <p class="page-subtitle">Assign screens to roles. Users see only screens their role has access to.</p>
  </div>

  <p-card>
    <div class="role-selector">
      <label class="role-label">Select Role</label>
      <p-select
        [(ngModel)]="selectedRoleId"
        [options]="roles"
        optionLabel="label"
        optionValue="value"
        placeholder="Select a role..."
        (onChange)="onRoleChange()"
        styleClass="role-dropdown"
      />
    </div>

    @if (selectedRoleId != null) {
      <div class="screens-list">
        @for (parent of parentMenus; track parent.menuId) {
          <div class="screen-group">
            <div class="group-header">
              <i [class]="parent.icon ?? 'pi pi-folder'"></i>
              <span>{{ parent.menuName }}</span>
            </div>
            @for (child of childrenOf(parent.menuId); track child.menuId) {
              <div class="screen-item">
                <p-checkbox
                  [binary]="true"
                  [ngModel]="isSelected(child.menuId)"
                  (ngModelChange)="toggleMenu(child)"
                  [inputId]="'menu-' + child.menuId"
                />
                <label [for]="'menu-' + child.menuId" class="screen-label">
                  <i [class]="child.icon ?? 'pi pi-circle'"></i>
                  {{ child.menuName }}
                </label>
              </div>
            }
          </div>
        }
      </div>

      <div class="save-row">
        <p-button
          label="Save Changes"
          icon="pi pi-save"
          (onClick)="save()"
          [loading]="saving"
        />
      </div>
    }

    @if (selectedRoleId == null && !loading) {
      <p class="select-prompt">Select a role above to manage its screen access.</p>
    }
  </p-card>
</div>
```

- [ ] **Step 4: Create `role-screens.component.scss`**

```scss
.role-screens-page {
  padding: 2rem;
  max-width: 800px;
  margin: 0 auto;
}

.page-header {
  margin-bottom: 1.5rem;

  h2 {
    font-size: 1.5rem;
    font-weight: 700;
    color: var(--el-content-text);
    margin: 0 0 0.25rem;
  }
}

.page-subtitle {
  color: var(--p-text-muted-color);
  margin: 0;
  font-size: 0.9rem;
}

.role-selector {
  margin-bottom: 1.5rem;
}

.role-label {
  display: block;
  font-weight: 600;
  margin-bottom: 0.5rem;
  color: var(--el-content-text);
  font-size: 0.875rem;
}

:host ::ng-deep .role-dropdown {
  width: 320px;
}

.screens-list {
  border: 1px solid var(--el-content-border);
  border-radius: 8px;
  overflow: hidden;
  margin-bottom: 1.5rem;
}

.screen-group {
  & + & {
    border-top: 1px solid var(--el-content-border);
  }
}

.group-header {
  display: flex;
  align-items: center;
  gap: 0.625rem;
  padding: 0.75rem 1rem;
  background: var(--p-surface-50, rgba(0,0,0,0.03));
  font-weight: 600;
  font-size: 0.875rem;
  color: var(--el-content-text);

  i { opacity: 0.7; }
}

.screen-item {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.625rem 1rem 0.625rem 2rem;
  border-top: 1px solid var(--el-content-border);

  &:first-of-type { border-top: none; }
}

.screen-label {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  cursor: pointer;
  font-size: 0.9rem;
  color: var(--el-content-text);

  i { opacity: 0.6; font-size: 0.85rem; }
}

.save-row {
  display: flex;
  justify-content: flex-end;
}

.select-prompt {
  color: var(--p-text-muted-color);
  text-align: center;
  padding: 2rem;
  margin: 0;
}
```

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/admin/admin.routes.ts \
        frontend/eliteleads-ui/src/app/features/admin/components/role-screens/
git commit -m "feat: add RoleScreensComponent and update admin routes"
```

---

## Task 11: Frontend — Layout Component Logic

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/layout/layout.component.ts`

- [ ] **Step 1: Replace the full `layout.component.ts` content**

Read the current file first, then replace with:

```typescript
import { Component, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { MenuModule } from 'primeng/menu';
import { DrawerModule } from 'primeng/drawer';
import { SkeletonModule } from 'primeng/skeleton';
import { AuthService } from '../core/services/auth.service';
import { ThemeService } from '../core/services/theme.service';
import { MenuService } from '../core/services/menu.service';
import { MenuItemDto } from '../core/models/menu.model';
import { UserInfo } from '../core/models/auth.model';
import { MenuItem } from 'primeng/api';

@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [CommonModule, RouterModule, ButtonModule, TooltipModule, MenuModule, DrawerModule, SkeletonModule],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss',
})
export class LayoutComponent implements OnInit {
  sidebarCollapsed = false;
  mobileSidebarVisible = false;
  isMobile = false;
  menuLoading = true;
  menuItems: MenuItemDto[] = [];
  currentUser: UserInfo | null;
  profileMenuItems: MenuItem[] = [];
  openGroups = new Set<number>();

  constructor(
    private authService: AuthService,
    private router: Router,
    private menuService: MenuService,
    public themeService: ThemeService,
  ) {
    this.currentUser = this.authService.getCurrentUser();
    this.profileMenuItems = [
      { label: 'Profile Settings', icon: 'pi pi-user', command: () => this.router.navigate(['/profile']) },
      { separator: true },
      { label: 'Logout', icon: 'pi pi-sign-out', command: () => this.logout() },
    ];
  }

  ngOnInit(): void {
    this.themeService.initTheme();
    this.checkMobile();
    this.loadMenu();
  }

  @HostListener('window:resize')
  onResize(): void {
    this.checkMobile();
  }

  private loadMenu(): void {
    this.menuService.getMyMenus().subscribe({
      next: (res) => {
        this.menuLoading = false;
        const items = res.data ?? [];
        if (items.length === 0) {
          this.router.navigate(['/no-access']);
          return;
        }
        this.menuItems = items;
        // Auto-open group if a child route is currently active
        const currentUrl = this.router.url;
        items.forEach(item => {
          if (item.children?.some(c => c.menuPath && currentUrl.startsWith(c.menuPath))) {
            this.openGroups.add(item.menuId);
          }
        });
      },
      error: () => {
        this.menuLoading = false;
        this.router.navigate(['/no-access']);
      }
    });
  }

  toggleGroup(menuId: number): void {
    if (this.openGroups.has(menuId)) {
      this.openGroups.delete(menuId);
    } else {
      this.openGroups.add(menuId);
    }
  }

  isGroupOpen(menuId: number): boolean {
    return this.openGroups.has(menuId);
  }

  private checkMobile(): void {
    this.isMobile = window.innerWidth < 992;
    if (this.isMobile) {
      this.sidebarCollapsed = true;
    }
  }

  toggleSidebar(): void {
    if (this.isMobile) {
      this.mobileSidebarVisible = !this.mobileSidebarVisible;
    } else {
      this.sidebarCollapsed = !this.sidebarCollapsed;
    }
  }

  onMobileNavClick(): void {
    if (this.isMobile) {
      this.mobileSidebarVisible = false;
    }
  }

  onThemeChange(theme: any): void {
    this.themeService.setTheme(theme);
  }

  toggleMode(): void {
    this.themeService.toggleMode();
  }

  getUserInitials(): string {
    if (!this.currentUser?.fullName) return '?';
    return this.currentUser.fullName
      .split(' ')
      .map((p: string) => p.charAt(0))
      .join('')
      .substring(0, 2)
      .toUpperCase();
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }
}
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/layout/layout.component.ts
git commit -m "feat: layout loads menu from API, handles groups and no-access redirect"
```

---

## Task 12: Frontend — Layout Template

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/layout/layout.component.html`

- [ ] **Step 1: Replace the full template**

```html
<div
  [class]="'app-layout el-theme-' + themeService.activeTheme().key + (sidebarCollapsed ? ' sidebar-collapsed' : '') + (isMobile ? ' mobile' : '')"
>
  <!-- Desktop Sidebar -->
  @if (!isMobile) {
    <aside class="sidebar">
      <div class="sidebar-header">
        @if (!sidebarCollapsed) {
          <span class="brand">EliteLeads</span>
        }
        <p-button
          [icon]="sidebarCollapsed ? 'pi pi-angle-right' : 'pi pi-angle-left'"
          [rounded]="true"
          [text]="true"
          (onClick)="toggleSidebar()"
          styleClass="toggle-btn"
        />
      </div>

      <nav class="sidebar-nav">
        @if (menuLoading) {
          <div class="nav-skeleton">
            <p-skeleton width="80%" height="2rem" styleClass="mb-2" />
            <p-skeleton width="70%" height="2rem" styleClass="mb-2" />
            <p-skeleton width="75%" height="2rem" styleClass="mb-2" />
          </div>
        } @else {
          @for (item of menuItems; track item.menuId) {
            @if (!item.children || item.children.length === 0) {
              <!-- Flat nav item -->
              <a
                [routerLink]="item.menuPath"
                routerLinkActive="active"
                class="nav-item"
              >
                <i [class]="item.icon ?? 'pi pi-circle'"></i>
                @if (!sidebarCollapsed) {
                  <span>{{ item.menuName }}</span>
                }
              </a>
            } @else {
              <!-- Group with children -->
              <div class="nav-group">
                <div
                  class="nav-group-header"
                  [class.open]="isGroupOpen(item.menuId)"
                  (click)="toggleGroup(item.menuId)"
                >
                  <i [class]="item.icon ?? 'pi pi-folder'"></i>
                  @if (!sidebarCollapsed) {
                    <span class="group-label">{{ item.menuName }}</span>
                    <i class="pi pi-chevron-down group-chevron" [class.rotated]="isGroupOpen(item.menuId)"></i>
                  }
                </div>
                @if (isGroupOpen(item.menuId) && !sidebarCollapsed) {
                  @for (child of item.children; track child.menuId) {
                    <a
                      [routerLink]="child.menuPath"
                      routerLinkActive="active"
                      class="nav-item nav-child"
                    >
                      <i [class]="child.icon ?? 'pi pi-circle'"></i>
                      <span>{{ child.menuName }}</span>
                    </a>
                  }
                }
              </div>
            }
          }
        }
      </nav>

      @if (!sidebarCollapsed) {
        <div class="sidebar-footer">
          <span class="theme-label">Theme</span>
          <div class="theme-swatches">
            @for (theme of themeService.themes; track theme.key) {
              <button
                class="theme-swatch"
                [class.active]="themeService.activeTheme().key === theme.key"
                [style.background]="theme.swatchColor"
                [title]="theme.label"
                (click)="onThemeChange(theme)"
              ></button>
            }
          </div>
        </div>
      }
    </aside>
  }

  <!-- Mobile Drawer -->
  <p-drawer
    [(visible)]="mobileSidebarVisible"
    [modal]="true"
    [style]="{ width: '260px' }"
  >
    <ng-template #header>
      <span class="mobile-brand">EliteLeads</span>
    </ng-template>
    <nav class="sidebar-nav mobile-nav">
      @for (item of menuItems; track item.menuId) {
        @if (!item.children || item.children.length === 0) {
          <a
            [routerLink]="item.menuPath"
            routerLinkActive="active"
            class="nav-item"
            (click)="onMobileNavClick()"
          >
            <i [class]="item.icon ?? 'pi pi-circle'"></i>
            <span>{{ item.menuName }}</span>
          </a>
        } @else {
          <div class="nav-group">
            <div
              class="nav-group-header"
              (click)="toggleGroup(item.menuId)"
            >
              <i [class]="item.icon ?? 'pi pi-folder'"></i>
              <span class="group-label">{{ item.menuName }}</span>
              <i class="pi pi-chevron-down group-chevron" [class.rotated]="isGroupOpen(item.menuId)"></i>
            </div>
            @if (isGroupOpen(item.menuId)) {
              @for (child of item.children; track child.menuId) {
                <a
                  [routerLink]="child.menuPath"
                  routerLinkActive="active"
                  class="nav-item nav-child"
                  (click)="onMobileNavClick()"
                >
                  <i [class]="child.icon ?? 'pi pi-circle'"></i>
                  <span>{{ child.menuName }}</span>
                </a>
              }
            }
          </div>
        }
      }
    </nav>
    <div class="sidebar-footer">
      <span class="theme-label" style="color: var(--p-text-muted-color)">Theme</span>
      <div class="theme-swatches" style="margin-top:0.5rem">
        @for (theme of themeService.themes; track theme.key) {
          <button
            class="theme-swatch"
            [class.active]="themeService.activeTheme().key === theme.key"
            [style.background]="theme.swatchColor"
            [title]="theme.label"
            (click)="onThemeChange(theme)"
          ></button>
        }
      </div>
    </div>
  </p-drawer>

  <!-- Main -->
  <div class="main-area">
    <header class="topbar">
      <div class="topbar-left">
        @if (isMobile) {
          <p-button
            icon="pi pi-bars"
            [rounded]="true"
            [text]="true"
            (onClick)="toggleSidebar()"
          />
          <span class="topbar-brand">EliteLeads</span>
        }
      </div>
      <div class="topbar-right">
        <p-button
          [icon]="themeService.activeMode() === 'dark' ? 'pi pi-sun' : 'pi pi-moon'"
          [rounded]="true"
          [text]="true"
          (onClick)="toggleMode()"
          styleClass="mode-toggle-btn"
          [pTooltip]="themeService.activeMode() === 'dark' ? 'Switch to Light' : 'Switch to Dark'"
          tooltipPosition="bottom"
        />
        <button class="profile-trigger-btn" (click)="profileMenu.toggle($event)">
          <span class="profile-avatar">{{ getUserInitials() }}</span>
          @if (!isMobile && currentUser) {
            <span class="user-name">{{ currentUser.fullName }}</span>
          }
          <i class="pi pi-chevron-down profile-chevron"></i>
        </button>
        <p-menu #profileMenu [model]="profileMenuItems" [popup]="true" appendTo="body" />
      </div>
    </header>

    <main class="content">
      <router-outlet />
    </main>
  </div>
</div>
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/layout/layout.component.html
git commit -m "feat: layout template supports two-level dynamic menu with group toggle"
```

---

## Task 13: Frontend — Layout Styles

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/layout/layout.component.scss`

- [ ] **Step 1: Add group header and nav-child styles**

After the `.nav-item` rule block (after the `&.active` closing brace), add:

```scss
// ── Nav groups ──────────────────────────────────────────────────────────────
.nav-group-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.625rem 0.875rem;
  margin: 2px 0;
  border-radius: 8px;
  color: var(--el-sidebar-text, rgba(255, 255, 255, 0.85));
  font-size: 0.9rem;
  font-weight: 500;
  cursor: pointer;
  white-space: nowrap;
  transition: background 0.15s ease;
  user-select: none;

  i:first-child {
    font-size: 1rem;
    width: 1.25rem;
    text-align: center;
    flex-shrink: 0;
    opacity: 0.8;
  }

  &:hover {
    background: var(--el-sidebar-hover);
  }

  .group-label {
    flex: 1;
  }

  .group-chevron {
    font-size: 0.7rem;
    opacity: 0.6;
    transition: transform 0.2s ease;

    &.rotated {
      transform: rotate(180deg);
    }
  }
}

// Children indented under the group
.nav-child {
  padding-left: 2.5rem !important;
  font-size: 0.875rem !important;
}

// Skeleton placeholder for menu loading state
.nav-skeleton {
  padding: 0.5rem;
}
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/layout/layout.component.scss
git commit -m "fix: add nav-group, nav-child, and nav-skeleton styles to layout"
```

---

## Task 14: Build Verification

**Files:** None modified.

- [ ] **Step 1: Build backend**

```bash
dotnet build EliteLeads.API 2>&1 | tail -5
```

Expected: `Build succeeded.`

- [ ] **Step 2: Build frontend**

```bash
cd frontend/eliteleads-ui && npx ng build 2>&1 | tail -10
```

Expected: `Application bundle generation complete.` with 0 errors.

- [ ] **Step 3: Run API and verify seeding**

```bash
dotnet run --project EliteLeads.API
```

Open Swagger at `https://localhost:{port}/swagger`. Authenticate as `admin@example.com` / `Password@2025`. Call `GET /api/menus/my-menus`. Expected: tree of 6 groups each with their children. Call `GET /api/menus/roles` — expected: 4 roles with IDs.

- [ ] **Step 4: Run Angular and smoke test**

```bash
cd frontend/eliteleads-ui && npx ng serve
```

Open `http://localhost:4200`. Verify:
1. Login as `admin@example.com` → sidebar shows 6 groups (Insights, Lead Center, Inventory, Data, Agencies, Settings/Admin)
2. Click a group header → expands to show children
3. Click "Global Dashboard" → loads dashboard at `/insights/dashboard`
4. Click "Search" (Lead Center) → loads leads list at `/leads/search`
5. Click "Agency Directory" → loads companies at `/agencies/directory`
6. Click "Roles & RBAC" (Settings/Admin) → loads role assignment page
7. Select "Sales Rep" role → checklist shows only Insights + Lead Center sections with correct items checked
8. Save → success toast appears
9. Login as `rep1@example.com` → sidebar shows only Insights (Dashboard) and Lead Center (Search, Pipeline, Tasks)
10. Navigate to `/admin/staff` → redirects to `/admin/staff` correctly (not 404)
11. Navigate to `/dashboard` (old URL) → redirects to `/insights/dashboard`

- [ ] **Step 5: Final commit**

```bash
git add .
git commit -m "chore: verify RBAC menu build and smoke tests passing"
```

---

## Self-Review

**Spec coverage:**
- ✅ 29 menu rows seeded — Task 5 `SeedMenusAsync`
- ✅ RoleMenu rows for all 4 roles — Task 5 `SeedRoleMenusAsync`
- ✅ `MenuItemDto`, `RoleDto`, `RoleMenuAssignmentDto`, `UpdateRoleMenusDto` — Task 1
- ✅ `IMenuService` with 5 methods — Task 2
- ✅ `MenuService` implementation — Task 3
- ✅ `MenusController` 5 endpoints — Task 4
- ✅ DI registration — Task 5
- ✅ `menu.model.ts` + `menu.service.ts` — Task 6
- ✅ `ComingSoonComponent` with route data title — Task 7
- ✅ `NoAccessComponent` with logout — Task 8
- ✅ `app.routes.ts` restructure + 5 legacy redirects — Task 9
- ✅ 5 new feature route files (insights, lead-center, inventory, data, agencies) — Task 9
- ✅ `admin.routes.ts` rewrite (staff, rbac, audit, config) + legacy redirects — Task 10
- ✅ `RoleScreensComponent` (ts + html + scss) — Task 10
- ✅ Layout dynamic menu with empty → `/no-access` redirect — Task 11
- ✅ Two-level sidebar nav with group toggle + skeleton — Task 12
- ✅ Group header + nav-child styles — Task 13

**Placeholder scan:** All steps have complete code. No TBDs.

**Type consistency:**
- `MenuItemDto.menuId` (number) used consistently in `isSelected(menuId)`, `toggleMenu(menu)`, `childrenOf(parentId)`, `openGroups Set<number>`
- `RoleDto.roleId` matches `selectedRoleId: number | null` and `getRoleMenus(roleId: number)`
- `MenuService.updateRoleMenus(roleId, menuIds)` sends `{ menuIds }` body matching `UpdateRoleMenusDto.MenuIds` (camelCase via ASP.NET JSON policy)
- `ApiResponse<T>.data` accessed with `?? []` fallback consistently
