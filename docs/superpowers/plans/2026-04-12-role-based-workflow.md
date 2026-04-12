# Role-Based Workflow & Permission System — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement a complete role-based access control system: updated role-menu matrix, UserMenu/RolePermission/UserPermission tables, `Permissions.cs` constants, Angular route guards, enhanced Role screen, new User Permissions screen, and multi-tenant Lookup scoping.

**Architecture:** Backend-first — DB entities → PermissionService → MenuService merge logic → seed data → then Angular permissions service, route guards, and admin UI. All permission constants live in one file on each stack side; adding a new permission is a one-line change in each.

**Tech Stack:** ASP.NET Core / EF Core / SQL Server (backend), Angular 20 standalone components, PrimeNG 20.4 (frontend).

---

## Critical Context

- Entity files live in `EliteLeads.Core/Entities/` (namespace `EliteLeads.Domain.Entities`)
- `EliteLeadsDbContext` is in `EliteLeads.Infrastructure/Data/`
- All new migrations go in `EliteLeads.API/` (MigrationsAssembly = "EliteLeads.API")
- `RoleMenu` entity: `RoleId`, `MenuId`, `GrantedAt`, `GrantedBy` (no composite PK — just FKs)
- `Menu.IsDeleted` is nullable bool → use `m.IsDeleted != true`
- `UserInfo` (frontend auth model): has `roles: string[]` — add `permissions: string[]`
- Angular: standalone components only, `@if`/`@for` control flow, no `*ngIf`/`*ngFor`
- `superAdminGuard` already exists at `core/guards/super-admin.guard.ts` — guards `/super-admin`
- `authGuard` already exists at `core/guards/auth.guard.ts`
- No-access page already exists at `features/auth/components/no-access/` — reuse for unauthorized
- `ApiResponse<T>` from `EliteLeads.Common.Models` — use `ApiResponse<T>.Ok(data)` / `.Fail(msg)`
- Frontend `environment.apiUrl` import: `'../../../environments/environment'` from `core/services/`
- `SeedRoleMenusAsync` currently only runs when `context.RoleMenus` is empty — need a migration path for live DBs

---

## File Map

### New Backend Files
| File | Responsibility |
|------|----------------|
| `EliteLeads.Core/Entities/UserMenu.cs` | User-level menu override entity |
| `EliteLeads.Core/Entities/RolePermission.cs` | Role→permission assignment entity |
| `EliteLeads.Core/Entities/UserPermission.cs` | User-level permission override entity |
| `EliteLeads.Common/Permissions.cs` | All permission string constants |
| `EliteLeads.Application/Interfaces/IPermissionService.cs` | Permission service interface |
| `EliteLeads.Application/Services/PermissionService.cs` | Resolves effective user permissions |
| `EliteLeads.Application/DTOs/PermissionDto.cs` | DTOs for permission endpoints |
| `EliteLeads.API/Authorization/PermissionRequirement.cs` | ASP.NET Core authorization requirement |
| `EliteLeads.API/Authorization/PermissionAuthorizationHandler.cs` | Handler that checks PermissionService |

### Modified Backend Files
| File | Change |
|------|--------|
| `EliteLeads.Core/Entities/Lookup.cs` | Add `AgencyId`, `UserId`, `MasterLookupId`, `IsCustom` |
| `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs` | Add DbSets + configure new entities |
| `EliteLeads.Application/Interfaces/IMenuService.cs` | Add UserMenu methods |
| `EliteLeads.Application/DTOs/MenuDto.cs` | Add `UserMenuAssignmentDto`, `UpdateUserMenuOverridesDto` |
| `EliteLeads.Application/Services/MenuService.cs` | UserMenu merge in `GetMenusForUserAsync` + new methods |
| `EliteLeads.Application/Interfaces/IAuthService.cs` | Add permissions to `AuthResponse` return |
| `EliteLeads.Application/DTOs/AuthDto.cs` | Add `Permissions` list to `AuthResponseDto` |
| `EliteLeads.Application/Services/AuthService.cs` | Include permissions in login response |
| `EliteLeads.Application/Interfaces/ILookupService.cs` | Add `agencyId` parameter |
| `EliteLeads.Application/Services/LookupService.cs` | Scope queries by AgencyId |
| `EliteLeads.API/Controllers/MenusController.cs` | Add UserMenu endpoints |
| `EliteLeads.API/Controllers/AuthController.cs` | Add `GET /api/auth/permissions` |
| `EliteLeads.API/Controllers/LookupController.cs` | Pass AgencyId to service |
| `EliteLeads.API/Program.cs` | Register PermissionService + auto-register permission policies |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Updated role-menu matrix, role-permissions, User Permissions menu |
| `EliteLeads.API/Migrations/` | New migration for schema changes |

### New Frontend Files
| File | Responsibility |
|------|----------------|
| `core/models/permissions.ts` | Permission string constants |
| `core/services/permission.service.ts` | Caches and checks user permissions |
| `core/directives/has-permission.directive.ts` | Structural directive `*appHasPermission` |
| `core/guards/role.guard.ts` | Checks allowed roles per route |
| `features/admin/components/user-permissions/user-permissions.component.ts/html/scss` | Two-panel user permission editor |

### Modified Frontend Files
| File | Change |
|------|--------|
| `core/models/auth.model.ts` | Add `permissions: string[]` to `UserInfo` |
| `core/services/auth.service.ts` | Load permissions into `PermissionService` on login |
| `core/services/menu.service.ts` | Add `getUserMenuAssignment`, `updateUserMenus` methods |
| `core/models/menu.model.ts` | Add `UserMenuAssignmentDto`, `UpdateUserMenuOverridesRequest` |
| `app.routes.ts` | Add `roleGuard` to all feature routes |
| `features/admin/admin.routes.ts` | Add `user-permissions` route |
| `features/admin/components/role-screens/role-screens.component.ts/html` | Grouped sections + diff confirm |

---

## Task 1: DB Schema — New Entities + Lookup Changes + Migration

**Files:**
- Create: `EliteLeads.Core/Entities/UserMenu.cs`
- Create: `EliteLeads.Core/Entities/RolePermission.cs`
- Create: `EliteLeads.Core/Entities/UserPermission.cs`
- Modify: `EliteLeads.Core/Entities/Lookup.cs`
- Modify: `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs`
- Create: `EliteLeads.API/Migrations/<timestamp>_AddPermissionsAndUserMenus.cs` (via dotnet ef)

- [ ] **Step 1: Create `UserMenu.cs`**

```csharp
// EliteLeads.Core/Entities/UserMenu.cs
namespace EliteLeads.Domain.Entities;

public class UserMenu
{
    public long UserMenuId { get; set; }
    public long UserId { get; set; }
    public long MenuId { get; set; }
    public bool IsGranted { get; set; }
    public DateTime? GrantedAt { get; set; }
    public long? GrantedBy { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;
    public virtual Menu Menu { get; set; } = null!;
    public virtual ApplicationUser? GrantedByNavigation { get; set; }
}
```

- [ ] **Step 2: Create `RolePermission.cs`**

```csharp
// EliteLeads.Core/Entities/RolePermission.cs
namespace EliteLeads.Domain.Entities;

public class RolePermission
{
    public long RolePermissionId { get; set; }
    public long RoleId { get; set; }
    public string Permission { get; set; } = "";
    public DateTime? GrantedAt { get; set; }

    public virtual ApplicationRole Role { get; set; } = null!;
}
```

- [ ] **Step 3: Create `UserPermission.cs`**

```csharp
// EliteLeads.Core/Entities/UserPermission.cs
namespace EliteLeads.Domain.Entities;

public class UserPermission
{
    public long UserPermissionId { get; set; }
    public long UserId { get; set; }
    public string Permission { get; set; } = "";
    public bool IsGranted { get; set; }
    public DateTime? GrantedAt { get; set; }
    public long? GrantedBy { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;
    public virtual ApplicationUser? GrantedByNavigation { get; set; }
}
```

- [ ] **Step 4: Update `Lookup.cs` — add multi-tenant fields**

Add these four properties to the existing `Lookup` class after the `ModifiedOn` field:

```csharp
public long? AgencyId { get; set; }
public long? UserId { get; set; }
public long? MasterLookupId { get; set; }
public bool IsCustom { get; set; } = false;

public virtual Agency? Agency { get; set; }
public virtual ApplicationUser? UserNavigation { get; set; }
public virtual Lookup? MasterLookup { get; set; }
```

- [ ] **Step 5: Register in `EliteLeadsDbContext.cs`**

Add these DbSet declarations after the existing `RoleMenus` line:

```csharp
public virtual DbSet<UserMenu> UserMenus { get; set; }
public virtual DbSet<RolePermission> RolePermissions { get; set; }
public virtual DbSet<UserPermission> UserPermissions { get; set; }
```

In `OnModelCreating`, add after the existing entity configurations:

```csharp
// UserMenu
builder.Entity<UserMenu>(entity =>
{
    entity.HasKey(e => e.UserMenuId);
    entity.HasIndex(e => new { e.UserId, e.MenuId }).IsUnique();
    entity.HasOne(e => e.User)
          .WithMany()
          .HasForeignKey(e => e.UserId)
          .OnDelete(DeleteBehavior.Cascade);
    entity.HasOne(e => e.Menu)
          .WithMany()
          .HasForeignKey(e => e.MenuId)
          .OnDelete(DeleteBehavior.Cascade);
    entity.HasOne(e => e.GrantedByNavigation)
          .WithMany()
          .HasForeignKey(e => e.GrantedBy)
          .OnDelete(DeleteBehavior.Restrict);
});

// RolePermission
builder.Entity<RolePermission>(entity =>
{
    entity.HasKey(e => e.RolePermissionId);
    entity.HasIndex(e => new { e.RoleId, e.Permission }).IsUnique();
    entity.HasOne(e => e.Role)
          .WithMany()
          .HasForeignKey(e => e.RoleId)
          .OnDelete(DeleteBehavior.Cascade);
});

// UserPermission
builder.Entity<UserPermission>(entity =>
{
    entity.HasKey(e => e.UserPermissionId);
    entity.HasIndex(e => new { e.UserId, e.Permission }).IsUnique();
    entity.HasOne(e => e.User)
          .WithMany()
          .HasForeignKey(e => e.UserId)
          .OnDelete(DeleteBehavior.Restrict);
    entity.HasOne(e => e.GrantedByNavigation)
          .WithMany()
          .HasForeignKey(e => e.GrantedBy)
          .OnDelete(DeleteBehavior.Restrict);
});

// Lookup multi-tenant
builder.Entity<Lookup>(entity =>
{
    entity.HasOne(e => e.Agency)
          .WithMany()
          .HasForeignKey(e => e.AgencyId)
          .OnDelete(DeleteBehavior.Restrict);
    entity.HasOne(e => e.MasterLookup)
          .WithMany()
          .HasForeignKey(e => e.MasterLookupId)
          .OnDelete(DeleteBehavior.Restrict);
    entity.HasOne(e => e.UserNavigation)
          .WithMany()
          .HasForeignKey(e => e.UserId)
          .OnDelete(DeleteBehavior.Restrict);
});
```

- [ ] **Step 6: Add EF migration**

```bash
cd D:/Projects/EliteLeads
dotnet ef migrations add AddPermissionsAndUserMenus --project EliteLeads.Infrastructure --startup-project EliteLeads.API
dotnet ef database update --project EliteLeads.Infrastructure --startup-project EliteLeads.API
```

Expected: migration file created, database updated with 3 new tables and Lookup columns.

- [ ] **Step 7: Verify backend builds**

```bash
dotnet build EliteLeads.API
```

Expected: 0 errors.

- [ ] **Step 8: Commit**

```bash
git add EliteLeads.Core/Entities/UserMenu.cs EliteLeads.Core/Entities/RolePermission.cs EliteLeads.Core/Entities/UserPermission.cs EliteLeads.Core/Entities/Lookup.cs EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs EliteLeads.API/Migrations/
git commit -m "feat: add UserMenu, RolePermission, UserPermission entities and multi-tenant Lookup fields"
```

---

## Task 2: Permissions.cs Constants + PermissionService + Policy Registration

**Files:**
- Create: `EliteLeads.Common/Permissions.cs`
- Create: `EliteLeads.Application/Interfaces/IPermissionService.cs`
- Create: `EliteLeads.Application/Services/PermissionService.cs`
- Create: `EliteLeads.Application/DTOs/PermissionDto.cs`
- Create: `EliteLeads.API/Authorization/PermissionRequirement.cs`
- Create: `EliteLeads.API/Authorization/PermissionAuthorizationHandler.cs`
- Modify: `EliteLeads.API/Program.cs`

- [ ] **Step 1: Create `Permissions.cs`**

```csharp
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
```

- [ ] **Step 2: Create `IPermissionService.cs`**

```csharp
// EliteLeads.Application/Interfaces/IPermissionService.cs
namespace EliteLeads.Application.Interfaces;

public interface IPermissionService
{
    Task<IReadOnlySet<string>> GetUserPermissionsAsync(long userId);
    Task<bool> HasPermissionAsync(long userId, string permission);
}
```

- [ ] **Step 3: Create `PermissionService.cs`**

```csharp
// EliteLeads.Application/Services/PermissionService.cs
using EliteLeads.Application.Interfaces;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Services;

public class PermissionService : IPermissionService
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PermissionService(EliteLeadsDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IReadOnlySet<string>> GetUserPermissionsAsync(long userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return new HashSet<string>();

        var roleNames = await _userManager.GetRolesAsync(user);
        var roleIds = await _context.Roles
            .Where(r => roleNames.Contains(r.Name!))
            .Select(r => r.Id)
            .ToListAsync();

        // Collect role permissions
        var rolePerms = await _context.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.Permission)
            .Distinct()
            .ToListAsync();

        var permSet = new HashSet<string>(rolePerms);

        // Apply user overrides
        var userOverrides = await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .ToListAsync();

        foreach (var o in userOverrides)
        {
            if (o.IsGranted) permSet.Add(o.Permission);
            else permSet.Remove(o.Permission);
        }

        return permSet;
    }

    public async Task<bool> HasPermissionAsync(long userId, string permission)
    {
        var perms = await GetUserPermissionsAsync(userId);
        return perms.Contains(permission);
    }
}
```

- [ ] **Step 4: Create `PermissionDto.cs`**

```csharp
// EliteLeads.Application/DTOs/PermissionDto.cs
namespace EliteLeads.Application.DTOs;

public class UserPermissionOverrideDto
{
    public string Permission { get; set; } = "";
    public bool IsGranted { get; set; }
}

public class UserEffectivePermissionsDto
{
    public long UserId { get; set; }
    public string UserName { get; set; } = "";
    public List<string> RolePermissions { get; set; } = new();
    public List<UserPermissionOverrideDto> Overrides { get; set; } = new();
    public List<string> EffectivePermissions { get; set; } = new();
}
```

- [ ] **Step 5: Create `PermissionRequirement.cs`**

```csharp
// EliteLeads.API/Authorization/PermissionRequirement.cs
using Microsoft.AspNetCore.Authorization;

namespace EliteLeads.API.Authorization;

public class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }
    public PermissionRequirement(string permission) => Permission = permission;
}
```

- [ ] **Step 6: Create `PermissionAuthorizationHandler.cs`**

```csharp
// EliteLeads.API/Authorization/PermissionAuthorizationHandler.cs
using System.Security.Claims;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace EliteLeads.API.Authorization;

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public PermissionAuthorizationHandler(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userIdStr = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdStr, out var userId))
        {
            context.Fail();
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();

        if (await permissionService.HasPermissionAsync(userId, requirement.Permission))
            context.Succeed(requirement);
    }
}
```

- [ ] **Step 7: Update `Program.cs` — register services + auto-register policies**

Find the line `builder.Services.AddAuthorization();` and replace it with:

```csharp
// Authorization with auto-registered permission policies
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in EliteLeads.Common.Permissions.All())
    {
        options.AddPolicy(permission, policy =>
            policy.Requirements.Add(new EliteLeads.API.Authorization.PermissionRequirement(permission)));
    }
});
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
    EliteLeads.API.Authorization.PermissionAuthorizationHandler>();
```

Then add `PermissionService` registration after the existing service registrations:

```csharp
builder.Services.AddScoped<IPermissionService, PermissionService>();
```

- [ ] **Step 8: Verify build**

```bash
dotnet build EliteLeads.API
```

Expected: 0 errors.

- [ ] **Step 9: Commit**

```bash
git add EliteLeads.Common/Permissions.cs EliteLeads.Application/Interfaces/IPermissionService.cs EliteLeads.Application/Services/PermissionService.cs EliteLeads.Application/DTOs/PermissionDto.cs EliteLeads.API/Authorization/ EliteLeads.API/Program.cs
git commit -m "feat: add Permissions constants, PermissionService, and auto-registered authorization policies"
```

---

## Task 3: MenuService UserMenu Merge + MenusController UserMenu Endpoints

**Files:**
- Modify: `EliteLeads.Application/Interfaces/IMenuService.cs`
- Modify: `EliteLeads.Application/DTOs/MenuDto.cs`
- Modify: `EliteLeads.Application/Services/MenuService.cs`
- Modify: `EliteLeads.API/Controllers/MenusController.cs`

- [ ] **Step 1: Add UserMenu DTOs to `MenuDto.cs`**

Append to the existing `MenuDto.cs` file:

```csharp
public class UserMenuAssignmentDto
{
    public long MenuId { get; set; }
    public string MenuName { get; set; } = "";
    public string? MenuPath { get; set; }
    public long? ParentMenuId { get; set; }
    public int DisplayOrder { get; set; }
    public bool RoleGranted { get; set; }
    public bool? UserOverride { get; set; }   // null = no override, true = granted, false = revoked
    public bool EffectiveAccess { get; set; }
}

public class UpdateUserMenuOverridesDto
{
    // menuId → true (grant) | false (revoke) | null (clear override)
    public Dictionary<long, bool?> Overrides { get; set; } = new();
}
```

- [ ] **Step 2: Add UserMenu methods to `IMenuService.cs`**

Add to the interface:

```csharp
Task<ApiResponse<List<UserMenuAssignmentDto>>> GetUserMenuAssignmentAsync(long userId);
Task<ApiResponse<object>> UpdateUserMenusAsync(long userId, Dictionary<long, bool?> overrides);
Task<ApiResponse<object>> ClearUserMenuOverridesAsync(long userId);
```

- [ ] **Step 3: Update `MenuService.cs` — UserMenu merge in `GetMenusForUserAsync`**

Replace the existing `GetMenusForUserAsync` method:

```csharp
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

    var roleMenuIds = await _context.RoleMenus
        .Where(rm => roleIds.Contains(rm.RoleId))
        .Select(rm => rm.MenuId)
        .Distinct()
        .ToListAsync();

    var effectiveMenuIds = new HashSet<long>(roleMenuIds);

    // Apply UserMenu overrides
    var userOverrides = await _context.UserMenus
        .Where(um => um.UserId == userId)
        .ToListAsync();

    foreach (var o in userOverrides)
    {
        if (o.IsGranted) effectiveMenuIds.Add(o.MenuId);
        else effectiveMenuIds.Remove(o.MenuId);
    }

    var leafMenus = await _context.Menus
        .Where(m => effectiveMenuIds.Contains(m.MenuId) && m.IsDeleted != true)
        .AsNoTracking()
        .ToListAsync();

    // Auto-include parents
    var parentIds = leafMenus
        .Where(m => m.ParentMenuId.HasValue)
        .Select(m => m.ParentMenuId!.Value)
        .Distinct()
        .Where(id => !effectiveMenuIds.Contains(id))
        .ToList();

    if (parentIds.Count > 0)
    {
        var parents = await _context.Menus
            .Where(m => parentIds.Contains(m.MenuId) && m.IsDeleted != true)
            .AsNoTracking()
            .ToListAsync();
        leafMenus.AddRange(parents);
    }

    return ApiResponse<List<MenuItemDto>>.Ok(BuildTree(leafMenus));
}
```

- [ ] **Step 4: Add UserMenu methods to `MenuService.cs`**

Add after the existing `UpdateRoleMenusAsync` method:

```csharp
public async Task<ApiResponse<List<UserMenuAssignmentDto>>> GetUserMenuAssignmentAsync(long userId)
{
    var user = await _userManager.FindByIdAsync(userId.ToString());
    if (user == null)
        return ApiResponse<List<UserMenuAssignmentDto>>.Fail("User not found.");

    var roleNames = await _userManager.GetRolesAsync(user);
    var roleIds = await _context.Roles
        .Where(r => roleNames.Contains(r.Name!))
        .Select(r => r.Id)
        .ToListAsync();

    var roleMenuIds = new HashSet<long>(await _context.RoleMenus
        .Where(rm => roleIds.Contains(rm.RoleId))
        .Select(rm => rm.MenuId)
        .Distinct()
        .ToListAsync());

    var userOverrides = await _context.UserMenus
        .Where(um => um.UserId == userId)
        .ToListAsync();

    var overrideMap = userOverrides.ToDictionary(o => o.MenuId, o => o.IsGranted);

    var allMenus = await _context.Menus
        .Where(m => m.IsDeleted != true && m.MenuPath != null)
        .AsNoTracking()
        .OrderBy(m => m.ParentMenuId)
        .ThenBy(m => m.DisplayOrder)
        .ToListAsync();

    var result = allMenus.Select(m =>
    {
        var roleGranted = roleMenuIds.Contains(m.MenuId);
        bool? userOverride = overrideMap.TryGetValue(m.MenuId, out var val) ? val : null;
        bool effective = userOverride.HasValue ? userOverride.Value : roleGranted;
        return new UserMenuAssignmentDto
        {
            MenuId = m.MenuId,
            MenuName = m.MenuName,
            MenuPath = m.MenuPath,
            ParentMenuId = m.ParentMenuId,
            DisplayOrder = m.DisplayOrder ?? 0,
            RoleGranted = roleGranted,
            UserOverride = userOverride,
            EffectiveAccess = effective
        };
    }).ToList();

    return ApiResponse<List<UserMenuAssignmentDto>>.Ok(result);
}

public async Task<ApiResponse<object>> UpdateUserMenusAsync(long userId, Dictionary<long, bool?> overrides)
{
    await using var tx = await _context.Database.BeginTransactionAsync();

    var existing = await _context.UserMenus.Where(um => um.UserId == userId).ToListAsync();

    // Remove overrides set to null (clear)
    var toRemove = existing.Where(e => overrides.ContainsKey(e.MenuId) && overrides[e.MenuId] == null).ToList();
    _context.UserMenus.RemoveRange(toRemove);

    foreach (var (menuId, isGranted) in overrides)
    {
        if (isGranted == null) continue; // already removed above

        var existing2 = existing.FirstOrDefault(e => e.MenuId == menuId);
        if (existing2 != null)
        {
            existing2.IsGranted = isGranted.Value;
            existing2.GrantedAt = DateTime.UtcNow;
        }
        else
        {
            _context.UserMenus.Add(new Domain.Entities.UserMenu
            {
                UserId = userId,
                MenuId = menuId,
                IsGranted = isGranted.Value,
                GrantedAt = DateTime.UtcNow
            });
        }
    }

    await _context.SaveChangesAsync();
    await tx.CommitAsync();
    return ApiResponse<object>.Ok(new { });
}

public async Task<ApiResponse<object>> ClearUserMenuOverridesAsync(long userId)
{
    var overrides = await _context.UserMenus.Where(um => um.UserId == userId).ToListAsync();
    _context.UserMenus.RemoveRange(overrides);
    await _context.SaveChangesAsync();
    return ApiResponse<object>.Ok(new { });
}
```

- [ ] **Step 5: Add UserMenu endpoints to `MenusController.cs`**

Add after the existing `UpdateRoleMenus` action:

```csharp
/// <summary>Returns all menus with role + override state for a specific user.</summary>
[HttpGet("users/{userId:long}")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> GetUserMenuAssignment(long userId)
{
    var result = await _menuService.GetUserMenuAssignmentAsync(userId);
    if (!result.Success) return NotFound(result);
    return Ok(result);
}

/// <summary>Saves user menu overrides. null value = clear override.</summary>
[HttpPut("users/{userId:long}")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> UpdateUserMenus(long userId, [FromBody] UpdateUserMenuOverridesDto dto)
{
    var result = await _menuService.UpdateUserMenusAsync(userId, dto.Overrides);
    if (!result.Success) return BadRequest(result);
    return Ok(result);
}

/// <summary>Clears all menu overrides for a user, reverting to pure role.</summary>
[HttpDelete("users/{userId:long}")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> ClearUserMenuOverrides(long userId)
{
    var result = await _menuService.ClearUserMenuOverridesAsync(userId);
    return Ok(result);
}
```

- [ ] **Step 6: Verify build**

```bash
dotnet build EliteLeads.API
```

Expected: 0 errors.

- [ ] **Step 7: Commit**

```bash
git add EliteLeads.Application/Interfaces/IMenuService.cs EliteLeads.Application/DTOs/MenuDto.cs EliteLeads.Application/Services/MenuService.cs EliteLeads.API/Controllers/MenusController.cs
git commit -m "feat: add UserMenu merge logic to MenuService and UserMenu endpoints to MenusController"
```

---

## Task 4: AuthController Permissions Endpoint + SeedData Updates

**Files:**
- Modify: `EliteLeads.Application/DTOs/AuthDto.cs` (add permissions to response)
- Modify: `EliteLeads.Application/Interfaces/IAuthService.cs` (check existing signature)
- Modify: `EliteLeads.Application/Services/AuthService.cs` (include permissions in login response)
- Modify: `EliteLeads.API/Controllers/AuthController.cs` (add permissions endpoint)
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs` (updated role-menu matrix, role permissions, User Permissions menu item)

- [ ] **Step 1: Add `Permissions` to `AuthResponseDto`**

Read `EliteLeads.Application/DTOs/AuthDto.cs` and find the `AuthResponseDto` class. Add one field:

```csharp
public List<string> Permissions { get; set; } = new();
```

- [ ] **Step 2: Update `AuthService.LoginAsync` to include permissions**

In `EliteLeads.Application/Services/AuthService.cs`, inject `IPermissionService` in the constructor. In `LoginAsync`, after building the `AuthResponseDto`, populate permissions:

```csharp
var userId = user.Id;
var permissions = await _permissionService.GetUserPermissionsAsync(userId);
response.Permissions = permissions.ToList();
```

Also inject `IPermissionService _permissionService` via constructor. Follow the same DI pattern as other services in the file.

- [ ] **Step 3: Add `GET /api/auth/permissions` to `AuthController.cs`**

Inject `IPermissionService` in `AuthController` constructor and add:

```csharp
[HttpGet("permissions")]
[Authorize]
public async Task<IActionResult> GetMyPermissions()
{
    var userIdStr = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);
    if (!long.TryParse(userIdStr, out var userId))
        return Unauthorized();

    var perms = await _authService.GetCurrentUserPermissionsAsync(userId);
    return Ok(ApiResponse<List<string>>.Ok(perms));
}
```

Add to `IAuthService`:
```csharp
Task<List<string>> GetCurrentUserPermissionsAsync(long userId);
```

Add to `AuthService`:
```csharp
public async Task<List<string>> GetCurrentUserPermissionsAsync(long userId)
{
    var perms = await _permissionService.GetUserPermissionsAsync(userId);
    return perms.ToList();
}
```

- [ ] **Step 4: Update `SeedData.cs` — add User Permissions menu item**

In `SeedMenusAsync`, in the Settings/Admin children list, add this item after "Roles & RBAC" (DisplayOrder=2):

```csharp
new() { MenuName = "User Permissions", MenuPath = "/admin/user-permissions", ParentMenuId = Id("Settings/Admin"), DisplayOrder = 3, Icon = "pi pi-user-edit" },
```

And shift existing items:
- "System Audit Trail" → DisplayOrder = 4
- "Global Config" → DisplayOrder = 5

- [ ] **Step 5: Update `SeedRoleMenusAsync` — match approved matrix**

Replace the `roleAssignments` dictionary in `SeedRoleMenusAsync`:

```csharp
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
```

- [ ] **Step 6: Add `SeedRolePermissionsAsync` to `SeedData.cs`**

Add this method and call it from `EnsureSeedDataAsync` after `SeedRoleMenusAsync`:

```csharp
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
```

Call it in `EnsureSeedDataAsync` after the `SeedRoleMenusAsync` call:
```csharp
await SeedRolePermissionsAsync(context, roleManager);
```

- [ ] **Step 7: Add `MigrateRoleMenusAsync` for live DB updates**

This method wipes and re-seeds `RoleMenus` for the standard roles. Call it conditionally when you need to reset role assignments:

```csharp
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
```

- [ ] **Step 8: Verify build**

```bash
dotnet build EliteLeads.API
```

Expected: 0 errors.

- [ ] **Step 9: Commit**

```bash
git add EliteLeads.Application/DTOs/AuthDto.cs EliteLeads.Application/Interfaces/IAuthService.cs EliteLeads.Application/Services/AuthService.cs EliteLeads.API/Controllers/AuthController.cs EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "feat: include permissions in auth response, add role-permission seed, update role-menu matrix"
```

---

## Task 5: Multi-Tenant Lookup Scoping

**Files:**
- Modify: `EliteLeads.Application/Interfaces/ILookupService.cs`
- Modify: `EliteLeads.Application/Services/LookupService.cs`
- Modify: `EliteLeads.API/Controllers/LookupController.cs`

- [ ] **Step 1: Update `ILookupService.cs`**

Add `agencyId` parameter to `GetByTypeCodeAsync` and add agency-seeding method:

```csharp
Task<ApiResponse<List<LookupResponseDto>>> GetByTypeCodeAsync(string typeCode, long? agencyId = null, bool activeOnly = true);
Task<ApiResponse<List<string>>> GetTypeCodesAsync(long? agencyId = null);
Task SeedAgencyLookupsAsync(long agencyId);
```

- [ ] **Step 2: Update `LookupService.cs` — scope by AgencyId**

Replace `GetByTypeCodeAsync`:

```csharp
public async Task<ApiResponse<List<LookupResponseDto>>> GetByTypeCodeAsync(
    string typeCode, long? agencyId = null, bool activeOnly = true)
{
    // Agency users see their agency lookups (AgencyId matches)
    // SuperAdmin (agencyId = null) sees master lookups (AgencyId = null, UserId = null)
    var query = _context.Lookups
        .Where(l => l.TypeCode == typeCode && l.AgencyId == agencyId && l.UserId == null)
        .AsNoTracking();

    if (activeOnly)
        query = query.Where(l => l.IsActive);

    var items = await query
        .OrderBy(l => l.DisplayText)
        .Select(l => MapToDto(l))
        .ToListAsync();

    return ApiResponse<List<LookupResponseDto>>.Ok(items);
}
```

Replace `GetTypeCodesAsync`:

```csharp
public async Task<ApiResponse<List<string>>> GetTypeCodesAsync(long? agencyId = null)
{
    var codes = await _context.Lookups
        .Where(l => l.AgencyId == agencyId && l.UserId == null)
        .Select(l => l.TypeCode)
        .Distinct()
        .OrderBy(c => c)
        .AsNoTracking()
        .ToListAsync();

    return ApiResponse<List<string>>.Ok(codes);
}
```

Add `SeedAgencyLookupsAsync`:

```csharp
public async Task SeedAgencyLookupsAsync(long agencyId)
{
    var alreadySeeded = await _context.Lookups
        .AnyAsync(l => l.AgencyId == agencyId);
    if (alreadySeeded) return;

    var masterLookups = await _context.Lookups
        .Where(l => l.AgencyId == null && l.UserId == null && l.IsActive)
        .AsNoTracking()
        .ToListAsync();

    var agencyCopies = masterLookups.Select(m => new Lookup
    {
        TypeCode = m.TypeCode,
        SubTypeCode = m.SubTypeCode,
        DisplayText = m.DisplayText,
        ValueText = m.ValueText,
        Description = m.Description,
        CustomParam = m.CustomParam,
        IsActive = true,
        AgencyId = agencyId,
        UserId = null,
        MasterLookupId = m.Id,
        IsCustom = false,
        CreatedOn = DateTime.UtcNow
    }).ToList();

    _context.Lookups.AddRange(agencyCopies);
    await _context.SaveChangesAsync();
}
```

- [ ] **Step 3: Update `LookupController.cs` — pass AgencyId from claims**

Read the existing controller. Add a helper to get current user's AgencyId and pass it to service calls:

```csharp
private long? GetCurrentAgencyId()
{
    // SuperAdmin has no AgencyId → returns null (sees master lookups)
    var agencyIdStr = User.FindFirstValue("AgencyId");
    return long.TryParse(agencyIdStr, out var id) ? id : null;
}
```

Update the `GetByTypeCode` action to pass agencyId:
```csharp
var result = await _lookupService.GetByTypeCodeAsync(typeCode, GetCurrentAgencyId());
```

Update the `GetTypeCodes` action similarly:
```csharp
var result = await _lookupService.GetTypeCodesAsync(GetCurrentAgencyId());
```

**Note:** The `AgencyId` claim must be included in the JWT. Check `AuthService` where the JWT is built — add `new Claim("AgencyId", user.AgencyId?.ToString() ?? "")` to the claims list if not already present.

- [ ] **Step 4: Update `SeedLookupsAsync` — mark master lookups**

In `SeedData.cs` `SeedLookupsAsync`, the existing code adds lookups without `AgencyId`. These are master lookups. Add to each lookup creation:
```csharp
l.AgencyId = null;
l.UserId = null;
l.IsCustom = false;
```

These lines are already null by default but it makes intent explicit. The migration sets the new nullable columns to null for all existing rows automatically.

- [ ] **Step 5: Verify build**

```bash
dotnet build EliteLeads.API
```

Expected: 0 errors.

- [ ] **Step 6: Commit**

```bash
git add EliteLeads.Application/Interfaces/ILookupService.cs EliteLeads.Application/Services/LookupService.cs EliteLeads.API/Controllers/LookupController.cs EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "feat: scope lookup queries by AgencyId for multi-tenant lookup hierarchy"
```

---

## Task 6: Frontend — permissions.ts + PermissionService + HasPermissionDirective

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/models/permissions.ts`
- Create: `frontend/eliteleads-ui/src/app/core/services/permission.service.ts`
- Create: `frontend/eliteleads-ui/src/app/core/directives/has-permission.directive.ts`
- Modify: `frontend/eliteleads-ui/src/app/core/models/auth.model.ts`
- Modify: `frontend/eliteleads-ui/src/app/core/services/auth.service.ts`

- [ ] **Step 1: Create `permissions.ts`**

```typescript
// frontend/eliteleads-ui/src/app/core/models/permissions.ts

export const Permissions = {
  // Lead Center
  ViewLeads:           'leads.view',
  ManageLeads:         'leads.manage',
  AssignLeads:         'leads.assign',
  ImportLeads:         'leads.import',
  // Campaigns
  ViewCampaigns:       'campaigns.view',
  ManageCampaigns:     'campaigns.manage',
  // Tasks
  ViewTasks:           'tasks.view',
  ManageTasks:         'tasks.manage',
  AssignTasks:         'tasks.assign',
  // Reports
  ViewReports:         'reports.view',
  ViewAgencyReport:    'reports.agency',
  // Admin
  ManageUsers:         'admin.users',
  ManageRoles:         'admin.roles',
  ManageConfig:        'admin.config',
  ViewAuditTrail:      'admin.audit',
  // Data
  ManageIntegrations:  'data.integrations',
  // Platform (SuperAdmin only)
  ManagePlatform:      'platform.manage',
  ManageAgencies:      'platform.agencies',
  UploadPlatformLeads: 'platform.leads.upload',
  ManageSubscriptions: 'platform.subscriptions',
} as const;

export type Permission = typeof Permissions[keyof typeof Permissions];
```

- [ ] **Step 2: Create `permission.service.ts`**

```typescript
// frontend/eliteleads-ui/src/app/core/services/permission.service.ts

import { Injectable } from '@angular/core';
import { Permission } from '../models/permissions';

@Injectable({ providedIn: 'root' })
export class PermissionService {
  private permissions = new Set<string>();

  load(permissions: string[]): void {
    this.permissions = new Set(permissions);
  }

  has(permission: Permission): boolean {
    return this.permissions.has(permission);
  }

  hasAny(permissions: Permission[]): boolean {
    return permissions.some(p => this.permissions.has(p));
  }

  clear(): void {
    this.permissions = new Set();
  }
}
```

- [ ] **Step 3: Create `has-permission.directive.ts`**

```typescript
// frontend/eliteleads-ui/src/app/core/directives/has-permission.directive.ts

import { Directive, Input, OnInit, TemplateRef, ViewContainerRef } from '@angular/core';
import { Permission } from '../models/permissions';
import { PermissionService } from '../services/permission.service';

@Directive({
  selector: '[appHasPermission]',
  standalone: true
})
export class HasPermissionDirective implements OnInit {
  @Input('appHasPermission') permission!: Permission;

  constructor(
    private tpl: TemplateRef<unknown>,
    private vcr: ViewContainerRef,
    private permissionService: PermissionService
  ) {}

  ngOnInit(): void {
    if (this.permissionService.has(this.permission)) {
      this.vcr.createEmbeddedView(this.tpl);
    }
  }
}
```

- [ ] **Step 4: Add `permissions` to `UserInfo` in `auth.model.ts`**

In `frontend/eliteleads-ui/src/app/core/models/auth.model.ts`, update `UserInfo`:

```typescript
export interface UserInfo {
  id: number;
  email: string;
  fullName: string;
  roles: string[];
  permissions: string[];   // ← add this
}
```

- [ ] **Step 5: Update `auth.service.ts` — load permissions on login/store**

In `frontend/eliteleads-ui/src/app/core/services/auth.service.ts`:

1. Inject `PermissionService` in the constructor:
```typescript
constructor(private http: HttpClient, private permissionService: PermissionService) {}
```

2. Update `storeAuth` to also load permissions:
```typescript
private storeAuth(auth: AuthResponse): void {
  localStorage.setItem('token', auth.token);
  localStorage.setItem('refreshToken', auth.refreshToken);
  localStorage.setItem('user', JSON.stringify(auth.user));
  this.currentUserSubject.next(auth.user);
  this.permissionService.load(auth.user.permissions ?? []);
}
```

3. Update `getStoredUser` to also restore permissions on page refresh:
```typescript
private restoreSession(): void {
  const user = localStorage.getItem('user');
  if (user) {
    const parsed: UserInfo = JSON.parse(user);
    this.currentUserSubject.next(parsed);
    this.permissionService.load(parsed.permissions ?? []);
  }
}
```

4. Replace the constructor's `this.getStoredUser()` call with `restoreSession()` — update the class body:

```typescript
private currentUserSubject = new BehaviorSubject<UserInfo | null>(null);

constructor(private http: HttpClient, private permissionService: PermissionService) {
  this.restoreSession();
}
```

5. Add `getUserRoles()` helper (used by guards):
```typescript
getUserRoles(): string[] {
  return this.currentUserSubject.value?.roles ?? [];
}
```

6. Update `logout()` to clear permissions:
```typescript
logout(): void {
  localStorage.removeItem('token');
  localStorage.removeItem('refreshToken');
  localStorage.removeItem('user');
  this.currentUserSubject.next(null);
  this.permissionService.clear();
}
```

- [ ] **Step 6: Build frontend to verify 0 errors**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration development 2>&1 | tail -10
```

Expected: 0 errors.

- [ ] **Step 7: Commit**

```bash
cd ../..
git add frontend/eliteleads-ui/src/app/core/models/permissions.ts frontend/eliteleads-ui/src/app/core/services/permission.service.ts frontend/eliteleads-ui/src/app/core/directives/has-permission.directive.ts frontend/eliteleads-ui/src/app/core/models/auth.model.ts frontend/eliteleads-ui/src/app/core/services/auth.service.ts
git commit -m "feat: add permissions.ts constants, PermissionService, HasPermissionDirective, and load permissions on login"
```

---

## Task 7: Angular Route Guards + app.routes.ts Wiring

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/guards/role.guard.ts`
- Modify: `frontend/eliteleads-ui/src/app/app.routes.ts`

Note: `superAdminGuard` already exists and protects `/super-admin`. The existing `no-access` component at `features/auth/components/no-access/` serves as the unauthorized page — no new component needed.

- [ ] **Step 1: Create `role.guard.ts`**

```typescript
// frontend/eliteleads-ui/src/app/core/guards/role.guard.ts

import { inject } from '@angular/core';
import { CanActivateFn, ActivatedRouteSnapshot, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const allowedRoles: string[] = route.data['roles'] ?? [];
  const userRoles = authService.getUserRoles();

  // SuperAdmin must never enter the regular app
  if (userRoles.includes('SuperAdmin')) {
    router.navigate(['/super-admin']);
    return false;
  }

  // Check if user has at least one of the allowed roles
  const hasRole = allowedRoles.some(r => userRoles.includes(r));
  if (!hasRole) {
    router.navigate(['/no-access']);
    return false;
  }

  return true;
};
```

- [ ] **Step 2: Update `app.routes.ts` — add roleGuard to feature routes**

Read the current `app.routes.ts`. Import `roleGuard` and add `canActivate` + `data.roles` to each feature route inside the authenticated layout shell:

```typescript
import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { superAdminGuard } from './core/guards/super-admin.guard';
import { roleGuard } from './core/guards/role.guard';
import { LayoutComponent } from './layout/layout.component';

export const routes: Routes = [
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then(m => m.AUTH_ROUTES)
  },
  {
    path: 'no-access',
    loadComponent: () => import('./features/auth/components/no-access/no-access.component').then(m => m.NoAccessComponent)
  },
  {
    path: 'super-admin',
    canActivate: [authGuard, superAdminGuard],
    loadChildren: () => import('./features/super-admin/super-admin.routes').then(m => m.SUPER_ADMIN_ROUTES)
  },
  {
    path: '',
    component: LayoutComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'insights',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Sales Manager', 'Sales Rep', 'Viewer'] },
        loadChildren: () => import('./features/insights/insights.routes').then(m => m.INSIGHTS_ROUTES)
      },
      {
        path: 'leads',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Sales Manager', 'Sales Rep'] },
        loadChildren: () => import('./features/lead-center/lead-center.routes').then(m => m.LEAD_CENTER_ROUTES)
      },
      {
        path: 'inventory',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadChildren: () => import('./features/inventory/inventory.routes').then(m => m.INVENTORY_ROUTES)
      },
      {
        path: 'data',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadChildren: () => import('./features/data/data.routes').then(m => m.DATA_ROUTES)
      },
      {
        path: 'agencies',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadChildren: () => import('./features/agencies/agencies.routes').then(m => m.AGENCIES_ROUTES)
      },
      {
        path: 'admin',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadChildren: () => import('./features/admin/admin.routes').then(m => m.ADMIN_ROUTES)
      },
      {
        path: 'profile',
        loadComponent: () => import('./features/admin/components/profile/profile.component').then(m => m.ProfileComponent)
      },
      { path: 'dashboard', redirectTo: '/insights/dashboard', pathMatch: 'full' },
      { path: 'companies', redirectTo: '/agencies/directory', pathMatch: 'full' },
      { path: '', redirectTo: '/insights/dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: '/insights/dashboard' }
];
```

- [ ] **Step 3: Build frontend to verify 0 errors**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration development 2>&1 | tail -10
```

Expected: 0 errors.

- [ ] **Step 4: Commit**

```bash
cd ../..
git add frontend/eliteleads-ui/src/app/core/guards/role.guard.ts frontend/eliteleads-ui/src/app/app.routes.ts
git commit -m "feat: add roleGuard for role-based route protection across all feature routes"
```

---

## Task 8: Enhanced Role-Screens Component

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.html`

- [ ] **Step 1: Replace `role-screens.component.ts`**

```typescript
// frontend/eliteleads-ui/src/app/features/admin/components/role-screens/role-screens.component.ts

import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { ButtonModule } from 'primeng/button';
import { ToastModule } from 'primeng/toast';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { MessageService } from 'primeng/api';
import { MenuService } from '../../../../core/services/menu.service';
import { MenuItemDto, RoleDto } from '../../../../core/models/menu.model';

interface MenuSection {
  parentId: number;
  parentName: string;
  children: MenuItemDto[];
}

@Component({
  selector: 'app-role-screens',
  standalone: true,
  imports: [FormsModule, SelectModule, CheckboxModule, ButtonModule, ToastModule, CardModule, DialogModule, TagModule, SkeletonModule],
  providers: [MessageService],
  templateUrl: './role-screens.component.html',
  styleUrl: './role-screens.component.scss'
})
export class RoleScreensComponent implements OnInit {
  roles: { label: string; value: number }[] = [];
  allMenus: MenuItemDto[] = [];
  sections: MenuSection[] = [];
  selectedRoleId: number | null = null;
  selectedMenuIds = new Set<number>();
  originalMenuIds = new Set<number>();
  loading = false;
  saving = false;
  showConfirmDialog = false;
  diffSummary = '';

  constructor(private menuService: MenuService, private messageService: MessageService) {}

  ngOnInit(): void {
    this.loading = true;
    forkJoin({
      roles: this.menuService.getAllRoles(),
      menus: this.menuService.getAllMenus()
    }).subscribe({
      next: ({ roles, menus }) => {
        this.roles = roles.map((r: RoleDto) => ({ label: r.roleName, value: r.roleId }));
        this.allMenus = menus;
        this.buildSections();
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  private buildSections(): void {
    const leafMenus = this.allMenus.filter(m => m.menuPath != null);
    const parentIds = new Set(leafMenus.map(m => m.parentMenuId).filter(id => id != null) as number[]);
    const parents = this.allMenus
      .filter(m => parentIds.has(m.menuId))
      .sort((a, b) => a.displayOrder - b.displayOrder);

    this.sections = parents.map(p => ({
      parentId: p.menuId,
      parentName: p.menuName,
      children: leafMenus
        .filter(m => m.parentMenuId === p.menuId)
        .sort((a, b) => a.displayOrder - b.displayOrder)
    }));
  }

  onRoleChange(): void {
    if (this.selectedRoleId == null) return;
    this.selectedMenuIds.clear();
    this.menuService.getRoleMenus(this.selectedRoleId).subscribe(assignment => {
      assignment.assignedMenuIds.forEach(id => this.selectedMenuIds.add(id));
      this.originalMenuIds = new Set(this.selectedMenuIds);
    });
  }

  isSelected(menuId: number): boolean {
    return this.selectedMenuIds.has(menuId);
  }

  toggleMenu(menu: MenuItemDto): void {
    if (this.selectedMenuIds.has(menu.menuId)) {
      this.selectedMenuIds.delete(menu.menuId);
      if (menu.parentMenuId != null) {
        const siblings = this.allMenus.filter(m => m.parentMenuId === menu.parentMenuId && m.menuPath != null);
        const anyChecked = siblings.some(s => s.menuId !== menu.menuId && this.selectedMenuIds.has(s.menuId));
        if (!anyChecked) this.selectedMenuIds.delete(menu.parentMenuId);
      }
    } else {
      this.selectedMenuIds.add(menu.menuId);
      if (menu.parentMenuId != null) this.selectedMenuIds.add(menu.parentMenuId);
    }
  }

  toggleSection(section: MenuSection): void {
    const allSelected = section.children.every(c => this.selectedMenuIds.has(c.menuId));
    if (allSelected) {
      section.children.forEach(c => this.selectedMenuIds.delete(c.menuId));
      this.selectedMenuIds.delete(section.parentId);
    } else {
      section.children.forEach(c => this.selectedMenuIds.add(c.menuId));
      this.selectedMenuIds.add(section.parentId);
    }
  }

  isSectionFullySelected(section: MenuSection): boolean {
    return section.children.every(c => this.selectedMenuIds.has(c.menuId));
  }

  isSectionPartiallySelected(section: MenuSection): boolean {
    return section.children.some(c => this.selectedMenuIds.has(c.menuId)) && !this.isSectionFullySelected(section);
  }

  selectedCountInSection(section: MenuSection): number {
    return section.children.filter(c => this.selectedMenuIds.has(c.menuId)).length;
  }

  requestSave(): void {
    if (this.selectedRoleId == null) return;
    const added = [...this.selectedMenuIds].filter(id => !this.originalMenuIds.has(id) && this.allMenus.find(m => m.menuId === id)?.menuPath != null);
    const removed = [...this.originalMenuIds].filter(id => !this.selectedMenuIds.has(id) && this.allMenus.find(m => m.menuId === id)?.menuPath != null);
    if (added.length === 0 && removed.length === 0) {
      this.messageService.add({ severity: 'info', summary: 'No changes', detail: 'Nothing to save.' });
      return;
    }
    const parts: string[] = [];
    if (added.length > 0) parts.push(`Adding ${added.length} screen${added.length > 1 ? 's' : ''}`);
    if (removed.length > 0) parts.push(`Removing ${removed.length} screen${removed.length > 1 ? 's' : ''}`);
    const roleName = this.roles.find(r => r.value === this.selectedRoleId)?.label ?? 'this role';
    this.diffSummary = `${parts.join(' and ')} for ${roleName}.`;
    this.showConfirmDialog = true;
  }

  confirmSave(): void {
    this.showConfirmDialog = false;
    this.saving = true;
    const menuIds = Array.from(this.selectedMenuIds);
    this.menuService.updateRoleMenus(this.selectedRoleId!, menuIds).subscribe({
      next: () => {
        this.saving = false;
        this.originalMenuIds = new Set(this.selectedMenuIds);
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Role screens updated.' });
      },
      error: () => {
        this.saving = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save.' });
      }
    });
  }
}
```

- [ ] **Step 2: Replace `role-screens.component.html`**

```html
<p-toast />

<div class="card">
  <h2 class="text-xl font-semibold mb-4">Role Permissions</h2>

  @if (loading) {
    <p-skeleton height="2.5rem" styleClass="mb-4 w-64" />
    @for (_ of [1,2,3]; track _) {
      <p-skeleton height="8rem" styleClass="mb-3" />
    }
  } @else {
    <div class="flex gap-4 items-center mb-6">
      <p-select
        [(ngModel)]="selectedRoleId"
        [options]="roles"
        optionLabel="label"
        optionValue="value"
        placeholder="Select a role..."
        (onChange)="onRoleChange()"
        styleClass="w-64"
      />
      @if (selectedRoleId !== null) {
        <p-button
          label="Save Changes"
          icon="pi pi-save"
          (onClick)="requestSave()"
          [loading]="saving"
        />
      }
    </div>

    @if (selectedRoleId !== null) {
      @for (section of sections; track section.parentId) {
        <div class="mb-4 border border-surface rounded-lg overflow-hidden">
          <!-- Section header -->
          <div
            class="flex justify-between items-center px-4 py-3 bg-surface-50 cursor-pointer"
            (click)="toggleSection(section)"
          >
            <div class="flex items-center gap-3">
              <p-checkbox
                [binary]="true"
                [ngModel]="isSectionFullySelected(section)"
                (onClick)="$event.stopPropagation(); toggleSection(section)"
              />
              <span class="font-semibold">{{ section.parentName }}</span>
              @if (isSectionPartiallySelected(section)) {
                <p-tag value="partial" severity="warn" />
              }
            </div>
            <span class="text-sm text-color-secondary">
              {{ selectedCountInSection(section) }} / {{ section.children.length }}
            </span>
          </div>
          <!-- Children -->
          <div class="px-4 py-3 flex flex-wrap gap-4">
            @for (child of section.children; track child.menuId) {
              <div class="flex items-center gap-2 w-48">
                <p-checkbox
                  [binary]="true"
                  [ngModel]="isSelected(child.menuId)"
                  (onChange)="toggleMenu(child)"
                />
                <span class="text-sm">{{ child.menuName }}</span>
              </div>
            }
          </div>
        </div>
      }
    }
  }
</div>

<!-- Confirm diff dialog -->
<p-dialog
  [(visible)]="showConfirmDialog"
  header="Confirm Changes"
  [modal]="true"
  [style]="{ width: '400px' }"
  [draggable]="false"
>
  <p class="my-2">{{ diffSummary }}</p>
  <p class="text-sm text-color-secondary">This will take effect immediately for all users with this role.</p>
  <ng-template #footer>
    <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showConfirmDialog = false" />
    <p-button label="Confirm" icon="pi pi-check" (onClick)="confirmSave()" />
  </ng-template>
</p-dialog>
```

- [ ] **Step 3: Build frontend to verify 0 errors**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration development 2>&1 | tail -10
```

Expected: 0 errors.

- [ ] **Step 4: Commit**

```bash
cd ../..
git add frontend/eliteleads-ui/src/app/features/admin/components/role-screens/
git commit -m "feat: enhance role-screens with grouped sections, select-all toggles, and save diff confirmation"
```

---

## Task 9: New User Permissions Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/admin/components/user-permissions/user-permissions.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/admin/components/user-permissions/user-permissions.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/admin/components/user-permissions/user-permissions.component.scss`
- Modify: `frontend/eliteleads-ui/src/app/core/models/menu.model.ts`
- Modify: `frontend/eliteleads-ui/src/app/core/services/menu.service.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/admin/admin.routes.ts`

- [ ] **Step 1: Add UserMenu types to `menu.model.ts`**

Append to the existing file:

```typescript
export interface UserMenuAssignmentDto {
  menuId: number;
  menuName: string;
  menuPath: string | null;
  parentMenuId: number | null;
  displayOrder: number;
  roleGranted: boolean;
  userOverride: boolean | null;  // null = no override
  effectiveAccess: boolean;
}

export interface UpdateUserMenuOverridesRequest {
  overrides: Record<number, boolean | null>;  // menuId → true|false|null
}
```

- [ ] **Step 2: Add UserMenu methods to `menu.service.ts`**

Add after `updateRoleMenus`:

```typescript
getUserMenuAssignment(userId: number): Observable<UserMenuAssignmentDto[]> {
  return this.http.get<ApiResponse<UserMenuAssignmentDto[]>>(`${this.apiUrl}/users/${userId}`).pipe(
    map(r => r.data ?? [])
  );
}

updateUserMenus(userId: number, overrides: Record<number, boolean | null>): Observable<void> {
  return this.http.put<void>(`${this.apiUrl}/users/${userId}`, { overrides });
}

clearUserMenuOverrides(userId: number): Observable<void> {
  return this.http.delete<void>(`${this.apiUrl}/users/${userId}`);
}
```

Also add `UserMenuAssignmentDto` and `UpdateUserMenuOverridesRequest` to the import from `menu.model`.

- [ ] **Step 3: Create `user-permissions.component.ts`**

```typescript
// frontend/eliteleads-ui/src/app/features/admin/components/user-permissions/user-permissions.component.ts

import { Component, OnInit, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { InputTextModule } from 'primeng/inputtext';
import { MenuService } from '../../../../core/services/menu.service';
import { UserService } from '../../../../core/services/user.service';
import { UserMenuAssignmentDto } from '../../../../core/models/menu.model';
import { User } from '../../../../core/models/user.model';

interface MenuSection {
  parentId: number | null;
  parentName: string;
  items: UserMenuAssignmentDto[];
}

type OverrideState = 'default' | 'granted' | 'revoked';

@Component({
  selector: 'app-user-permissions',
  standalone: true,
  imports: [FormsModule, TableModule, ButtonModule, TagModule, ToastModule, SkeletonModule, TooltipModule, InputTextModule],
  providers: [MessageService],
  templateUrl: './user-permissions.component.html',
  styleUrl: './user-permissions.component.scss'
})
export class UserPermissionsComponent implements OnInit, OnDestroy {
  users: User[] = [];
  selectedUser: User | null = null;
  assignments: UserMenuAssignmentDto[] = [];
  sections: MenuSection[] = [];
  overrides: Record<number, boolean | null> = {};
  loading = false;
  usersLoading = true;
  saving = false;
  searchText = '';

  private destroy$ = new Subject<void>();

  constructor(
    private menuService: MenuService,
    private userService: UserService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.userService.getAll()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) this.users = res.data;
          this.usersLoading = false;
        },
        error: () => {
          this.usersLoading = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load users' });
        }
      });
  }

  get filteredUsers(): User[] {
    if (!this.searchText) return this.users;
    const q = this.searchText.toLowerCase();
    return this.users.filter(u => u.fullName?.toLowerCase().includes(q) || u.email?.toLowerCase().includes(q));
  }

  selectUser(user: User): void {
    this.selectedUser = user;
    this.overrides = {};
    this.loading = true;
    this.menuService.getUserMenuAssignment(user.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: items => {
          this.assignments = items;
          this.buildSections(items);
          // Restore existing overrides into the local override map
          items.forEach(item => {
            if (item.userOverride !== null) {
              this.overrides[item.menuId] = item.userOverride;
            }
          });
          this.loading = false;
        },
        error: () => {
          this.loading = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load permissions' });
        }
      });
  }

  private buildSections(items: UserMenuAssignmentDto[]): void {
    const leafItems = items.filter(i => i.menuPath != null);
    const parentIds = new Set(leafItems.map(i => i.parentMenuId).filter(id => id != null) as number[]);
    const parentItems = items.filter(i => parentIds.has(i.menuId));

    this.sections = parentItems
      .sort((a, b) => a.displayOrder - b.displayOrder)
      .map(p => ({
        parentId: p.menuId,
        parentName: p.menuName,
        items: leafItems
          .filter(i => i.parentMenuId === p.menuId)
          .sort((a, b) => a.displayOrder - b.displayOrder)
      }));
  }

  getOverrideState(menuId: number): OverrideState {
    const val = this.overrides[menuId];
    if (val === undefined) return 'default';
    return val ? 'granted' : 'revoked';
  }

  cycleOverride(item: UserMenuAssignmentDto): void {
    const current = this.getOverrideState(item.menuId);
    if (current === 'default') {
      this.overrides[item.menuId] = !item.roleGranted ? true : false;
    } else if (current === 'granted') {
      this.overrides[item.menuId] = false;
    } else {
      delete this.overrides[item.menuId]; // revert to default
    }
  }

  get grantedCount(): number {
    return Object.values(this.overrides).filter(v => v === true).length;
  }

  get revokedCount(): number {
    return Object.values(this.overrides).filter(v => v === false).length;
  }

  get inheritedCount(): number {
    return this.assignments.filter(a => a.menuPath != null && a.roleGranted && this.overrides[a.menuId] === undefined).length;
  }

  save(): void {
    if (!this.selectedUser) return;
    this.saving = true;

    // Build the full override map including cleared items (null for items with existing overrides that are now default)
    const fullOverrides: Record<number, boolean | null> = { ...this.overrides };
    this.assignments.forEach(a => {
      if (a.userOverride !== null && !(a.menuId in fullOverrides)) {
        fullOverrides[a.menuId] = null; // clear this override
      }
    });

    this.menuService.updateUserMenus(this.selectedUser.id, fullOverrides)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.saving = false;
          this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'User permissions updated.' });
          this.selectUser(this.selectedUser!); // reload
        },
        error: () => {
          this.saving = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save permissions.' });
        }
      });
  }

  resetAll(): void {
    if (!this.selectedUser) return;
    this.saving = true;
    this.menuService.clearUserMenuOverrides(this.selectedUser.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.saving = false;
          this.messageService.add({ severity: 'success', summary: 'Reset', detail: 'All overrides cleared.' });
          this.selectUser(this.selectedUser!);
        },
        error: () => {
          this.saving = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to reset.' });
        }
      });
  }

  getRoleBadgeSeverity(roles: string[] | undefined): 'success' | 'info' | 'warn' | 'secondary' {
    const r = roles?.[0] ?? '';
    if (r === 'Admin') return 'success';
    if (r === 'Sales Manager') return 'warn';
    if (r === 'Sales Rep') return 'info';
    return 'secondary';
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
```

- [ ] **Step 4: Create `user-permissions.component.html`**

```html
<p-toast />

<div class="flex gap-4 h-full" style="min-height: 600px;">

  <!-- Left panel: user list -->
  <div class="card w-80 flex-shrink-0 flex flex-col gap-3">
    <h3 class="text-lg font-semibold m-0">Users</h3>
    <p-inputtext
      [(ngModel)]="searchText"
      placeholder="Search..."
      class="w-full"
    />

    @if (usersLoading) {
      @for (_ of [1,2,3,4,5]; track _) {
        <p-skeleton height="3rem" styleClass="mb-1" />
      }
    } @else {
      <div class="flex flex-col gap-1 overflow-y-auto" style="max-height: 520px;">
        @for (user of filteredUsers; track user.id) {
          <div
            class="flex items-center gap-3 p-3 rounded-lg cursor-pointer transition-colors"
            [class.bg-primary-50]="selectedUser?.id === user.id"
            [class.hover:bg-surface-50]="selectedUser?.id !== user.id"
            (click)="selectUser(user)"
          >
            <div class="flex-1 min-w-0">
              <div class="font-medium text-sm truncate">{{ user.fullName }}</div>
              <div class="text-xs text-color-secondary truncate">{{ user.email }}</div>
            </div>
            <p-tag
              [value]="user.roles?.[0] ?? 'No role'"
              [severity]="getRoleBadgeSeverity(user.roles)"
            />
          </div>
        }
      </div>
    }
  </div>

  <!-- Right panel: permission editor -->
  <div class="card flex-1 flex flex-col gap-4">
    @if (!selectedUser) {
      <div class="flex items-center justify-center h-full text-color-secondary">
        <span>Select a user to manage their permissions</span>
      </div>
    } @else {
      <!-- Header -->
      <div class="flex justify-between items-start">
        <div>
          <h3 class="text-lg font-semibold m-0">{{ selectedUser.fullName }}</h3>
          <p class="text-sm text-color-secondary mt-1">
            {{ inheritedCount }} inherited from role &middot;
            <span class="text-green-600">{{ grantedCount }} granted</span> &middot;
            <span class="text-red-500">{{ revokedCount }} revoked</span>
          </p>
        </div>
        <div class="flex gap-2">
          <p-button
            label="Reset All"
            icon="pi pi-refresh"
            severity="secondary"
            [outlined]="true"
            size="small"
            (onClick)="resetAll()"
            [loading]="saving"
            pTooltip="Clear all overrides, revert to role defaults"
          />
          <p-button
            label="Save"
            icon="pi pi-save"
            size="small"
            (onClick)="save()"
            [loading]="saving"
          />
        </div>
      </div>

      <!-- Legend -->
      <div class="flex gap-4 text-sm">
        <span class="flex items-center gap-1"><span class="inline-block w-4 h-4 rounded bg-surface-200"></span> Default (role)</span>
        <span class="flex items-center gap-1"><span class="inline-block w-4 h-4 rounded bg-green-100"></span> Granted (+)</span>
        <span class="flex items-center gap-1"><span class="inline-block w-4 h-4 rounded bg-red-100"></span> Revoked (−)</span>
      </div>

      @if (loading) {
        @for (_ of [1,2,3]; track _) {
          <p-skeleton height="6rem" styleClass="mb-2" />
        }
      } @else {
        @for (section of sections; track section.parentId) {
          <div class="border border-surface rounded-lg overflow-hidden mb-2">
            <div class="px-4 py-2 bg-surface-50 font-semibold text-sm">{{ section.parentName }}</div>
            <div class="grid grid-cols-2 gap-0">
              @for (item of section.items; track item.menuId) {
                <div
                  class="flex items-center justify-between px-4 py-2 border-b border-surface-100 cursor-pointer"
                  [class.bg-green-50]="getOverrideState(item.menuId) === 'granted'"
                  [class.bg-red-50]="getOverrideState(item.menuId) === 'revoked'"
                  (click)="cycleOverride(item)"
                  [pTooltip]="item.roleGranted ? 'Role grants this' : 'Role does not grant this'"
                >
                  <div class="flex items-center gap-2">
                    @if (item.roleGranted && getOverrideState(item.menuId) === 'default') {
                      <i class="pi pi-check text-color-secondary text-xs"></i>
                    }
                    <span class="text-sm">{{ item.menuName }}</span>
                  </div>
                  <span class="text-xs font-medium">
                    @if (getOverrideState(item.menuId) === 'granted') {
                      <span class="text-green-600">+ Granted</span>
                    } @else if (getOverrideState(item.menuId) === 'revoked') {
                      <span class="text-red-500">− Revoked</span>
                    } @else {
                      <span class="text-color-secondary">Default</span>
                    }
                  </span>
                </div>
              }
            </div>
          </div>
        }
      }
    }
  </div>
</div>
```

- [ ] **Step 5: Create `user-permissions.component.scss` (empty)**

```scss
// user-permissions styles
```

- [ ] **Step 6: Add route to `admin.routes.ts`**

Read the current `admin.routes.ts`. Add the user-permissions route after the `rbac` route:

```typescript
{
  path: 'user-permissions',
  loadComponent: () => import('./components/user-permissions/user-permissions.component').then(m => m.UserPermissionsComponent)
},
```

- [ ] **Step 7: Build frontend to verify 0 errors**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration development 2>&1 | tail -10
```

Expected: 0 errors.

- [ ] **Step 8: Commit**

```bash
cd ../..
git add frontend/eliteleads-ui/src/app/core/models/menu.model.ts frontend/eliteleads-ui/src/app/core/services/menu.service.ts frontend/eliteleads-ui/src/app/features/admin/components/user-permissions/ frontend/eliteleads-ui/src/app/features/admin/admin.routes.ts
git commit -m "feat: add two-panel UserPermissionsComponent with 3-state toggle and role-override management"
```

---
