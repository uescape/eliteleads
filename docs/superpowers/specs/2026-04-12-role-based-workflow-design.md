# Role-Based Workflow & Permission System — Design Spec

**Date:** 2026-04-12
**Status:** Approved
**Scope:** Sub-project A — Role-Menu Matrix, Permission System, Route Guards, User Permission UI, Multi-Tenant Lookups

---

## Goal

Replace the current loosely-defined role-menu assignments with a complete, production-grade role-based access control system covering: menu visibility, feature-level permissions, Angular route guards, and a multi-tenant lookup hierarchy. Every permission is defined as a typed constant — adding a new permission requires one line on each side of the stack.

---

## Roles

| Role | Scope | Description |
|------|-------|-------------|
| **SuperAdmin** | Platform | Isolated to `/super-admin`. Manages agencies, subscriptions, master lookups, platform leads. No access to regular app. |
| **Admin** | Agency | Full access to all regular app menus within their agency. Manages team, permissions, config, imports. |
| **Sales Manager** | Agency | Full Lead Center + basic reporting. Can assign leads and tasks. No admin/config access. |
| **Sales Rep** | Agency | Operational core only — Search, Pipeline, Tasks, Dashboard. |
| **Viewer** | Agency | Read-only reporting. Dashboard + Conversion Reports only. |

---

## Architecture

Six components, each with a clear boundary:

1. **Role-Menu Matrix** — updated `RoleMenu` seed data + live DB migration script
2. **UserMenu Override Layer** — new `UserMenu` table; `MenuService` merges role + user overrides
3. **RolePermission + UserPermission system** — new tables replacing freeform JSON; `PermissionService` resolves effective permissions
4. **Permission Constants** — `Permissions.cs` (backend) + `permissions.ts` (frontend); single source of truth
5. **Angular Route Guards** — `RoleGuard` + `SuperAdminGuard` + `/unauthorized` page
6. **Multi-Tenant Lookup Hierarchy** — master (SuperAdmin) → agency → user tiers with seed-on-registration

---

## Section 1 — Role-Menu Matrix

### Assignments

| Menu Item | Admin | Sales Manager | Sales Rep | Viewer |
|-----------|-------|---------------|-----------|--------|
| **INSIGHTS** |
| Global Dashboard | ✅ | ✅ | ✅ | ✅ |
| Agency Performance | ✅ | — | — | — |
| Lead Velocity | ✅ | — | — | — |
| Conversion Reports | ✅ | ✅ | — | ✅ |
| **LEAD CENTER** |
| Search | ✅ | ✅ | ✅ | — |
| My Active Pipeline | ✅ | ✅ | ✅ | — |
| Unassigned Pool | ✅ | ✅ | — | — |
| Campaigns | ✅ | ✅ | — | — |
| Task Scheduler | ✅ | ✅ | ✅ | — |
| Lost & Archived | ✅ | ✅ | — | — |
| **AGENCIES** |
| Agency Directory | ✅ | — | — | — |
| Commission Manager | ✅ | — | — | — |
| Payout Records | ✅ | — | — | — |
| Agency Dashboard | ✅ | — | — | — |
| **DATA** |
| API Configuration | ✅ | — | — | — |
| Webhook Monitor | ✅ | — | — | — |
| Bulk Import Hub | ✅ | — | — | — |
| Source Mapping | ✅ | — | — | — |
| **INVENTORY** |
| Live Listings | ✅ | — | — | — |
| Interactive Map | ✅ | — | — | — |
| Inventory Logs | ✅ | — | — | — |
| **ADMIN** |
| Staff Accounts | ✅ | — | — | — |
| Roles & RBAC | ✅ | — | — | — |
| User Permissions | ✅ | — | — | — |
| System Audit Trail | ✅ | — | — | — |
| Global Config | ✅ | — | — | — |

SuperAdmin has **no** regular app menus — isolated to `/super-admin` entirely.

### Implementation

- Update `SeedData.cs` `SeedRoleMenusAsync()` to match this matrix exactly
- Add a SQL migration helper method `MigrateRoleMenusAsync()` that runs on startup when `RoleMenu` rows exist (replaces outdated live assignments)

---

## Section 2 — UserMenu Override Layer

### New Entity: `UserMenu`

```csharp
public class UserMenu
{
    public long UserMenuId { get; set; }
    public long UserId { get; set; }
    public long MenuId { get; set; }
    public bool IsGranted { get; set; }   // true = grant, false = revoke
    public DateTime? GrantedAt { get; set; }
    public long? GrantedBy { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Menu Menu { get; set; } = null!;
    public ApplicationUser? GrantedByNavigation { get; set; }
}
```

**Unique constraint:** `(UserId, MenuId)`

### Updated `MenuService.GetMenusForUserAsync(userId)`

```
1. Fetch user's roles → collect all RoleMenu entries → role menu set
2. Fetch user's UserMenu overrides
3. For each override:
   - IsGranted = true  → add MenuId to set (even if role doesn't have it)
   - IsGranted = false → remove MenuId from set (even if role has it)
4. Auto-include parent group if any child is in set
5. Return ordered menu tree
```

### New API Endpoints (`MenusController`)

| Method | Route | Auth | Purpose |
|--------|-------|------|---------|
| `GET` | `/api/menus/users/{userId}` | Admin | All menus with override state per item |
| `PUT` | `/api/menus/users/{userId}` | Admin | Save override list |
| `DELETE` | `/api/menus/users/{userId}` | Admin | Clear all overrides for user |

**PUT body:** `[{ menuId: number, isGranted: boolean \| null }]` — `null` clears override

### New DTO: `UserMenuAssignmentDto`

```csharp
public class UserMenuAssignmentDto
{
    public long MenuId { get; set; }
    public string MenuName { get; set; } = "";
    public string? MenuPath { get; set; }
    public long? ParentMenuId { get; set; }
    public bool RoleGranted { get; set; }      // from role(s)
    public bool? UserOverride { get; set; }    // null = no override, true = granted, false = revoked
    public bool EffectiveAccess { get; set; }  // final resolved value
}
```

---

## Section 3 — Permission Constants & Permission Tables

### `Permissions.cs` (Backend — `EliteLeads.Common`)

```csharp
public static class Permissions
{
    // Lead Center
    public const string ViewLeads          = "leads.view";
    public const string ManageLeads        = "leads.manage";
    public const string AssignLeads        = "leads.assign";
    public const string ImportLeads        = "leads.import";

    // Campaigns
    public const string ViewCampaigns      = "campaigns.view";
    public const string ManageCampaigns    = "campaigns.manage";

    // Tasks
    public const string ViewTasks          = "tasks.view";
    public const string ManageTasks        = "tasks.manage";
    public const string AssignTasks        = "tasks.assign";

    // Reports
    public const string ViewReports        = "reports.view";
    public const string ViewAgencyReport   = "reports.agency";

    // Admin
    public const string ManageUsers        = "admin.users";
    public const string ManageRoles        = "admin.roles";
    public const string ManageConfig       = "admin.config";
    public const string ViewAuditTrail     = "admin.audit";

    // Data
    public const string ManageIntegrations = "data.integrations";

    // Platform (SuperAdmin only)
    public const string ManagePlatform     = "platform.manage";
    public const string ManageAgencies     = "platform.agencies";
    public const string UploadPlatformLeads = "platform.leads.upload";
    public const string ManageSubscriptions = "platform.subscriptions";
}
```

**Adding a new permission:** add one `const string` here, assign it in seed data, optionally gate a controller or UI element. No other registration needed.

### `permissions.ts` (Frontend — `core/models`)

```typescript
export const Permissions = {
  ViewLeads:           'leads.view',
  ManageLeads:         'leads.manage',
  AssignLeads:         'leads.assign',
  ImportLeads:         'leads.import',
  ViewCampaigns:       'campaigns.view',
  ManageCampaigns:     'campaigns.manage',
  ViewTasks:           'tasks.view',
  ManageTasks:         'tasks.manage',
  AssignTasks:         'tasks.assign',
  ViewReports:         'reports.view',
  ViewAgencyReport:    'reports.agency',
  ManageUsers:         'admin.users',
  ManageRoles:         'admin.roles',
  ManageConfig:        'admin.config',
  ViewAuditTrail:      'admin.audit',
  ManageIntegrations:  'data.integrations',
  ManagePlatform:      'platform.manage',
  ManageAgencies:      'platform.agencies',
  UploadPlatformLeads: 'platform.leads.upload',
  ManageSubscriptions: 'platform.subscriptions',
} as const;

export type Permission = typeof Permissions[keyof typeof Permissions];
```

### New Entity: `RolePermission`

```csharp
public class RolePermission
{
    public long RolePermissionId { get; set; }
    public long RoleId { get; set; }
    public string Permission { get; set; } = "";   // matches Permissions.* constant
    public DateTime? GrantedAt { get; set; }

    public ApplicationRole Role { get; set; } = null!;
}
```

### New Entity: `UserPermission`

```csharp
public class UserPermission
{
    public long UserPermissionId { get; set; }
    public long UserId { get; set; }
    public string Permission { get; set; } = "";
    public bool IsGranted { get; set; }
    public DateTime? GrantedAt { get; set; }
    public long? GrantedBy { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? GrantedByNavigation { get; set; }
}
```

### Role-Permission Seed Assignments

| Permission | Admin | Sales Manager | Sales Rep | Viewer | SuperAdmin |
|------------|-------|---------------|-----------|--------|------------|
| leads.view | ✅ | ✅ | ✅ | — | — |
| leads.manage | ✅ | ✅ | ✅ | — | — |
| leads.assign | ✅ | ✅ | — | — | — |
| leads.import | ✅ | — | — | — | — |
| campaigns.view | ✅ | ✅ | — | — | — |
| campaigns.manage | ✅ | ✅ | — | — | — |
| tasks.view | ✅ | ✅ | ✅ | — | — |
| tasks.manage | ✅ | ✅ | ✅ | — | — |
| tasks.assign | ✅ | ✅ | — | — | — |
| reports.view | ✅ | ✅ | ✅ | ✅ | — |
| reports.agency | ✅ | — | — | — | — |
| admin.users | ✅ | — | — | — | — |
| admin.roles | ✅ | — | — | — | — |
| admin.config | ✅ | — | — | — | — |
| admin.audit | ✅ | — | — | — | — |
| data.integrations | ✅ | — | — | — | — |
| platform.manage | — | — | — | — | ✅ |
| platform.agencies | — | — | — | — | ✅ |
| platform.leads.upload | — | — | — | — | ✅ |
| platform.subscriptions | — | — | — | — | ✅ |

### `IPermissionService` + `PermissionService`

```csharp
public interface IPermissionService
{
    Task<IReadOnlySet<string>> GetUserPermissionsAsync(long userId);
    Task<bool> HasPermissionAsync(long userId, string permission);
}
```

Merge logic mirrors `MenuService`: role permissions union → apply user overrides.

### ASP.NET Core Policy Registration (Program.cs)

```csharp
// Auto-register all Permissions.* values as named policies
var allPermissions = typeof(Permissions)
    .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
    .Where(f => f.IsLiteral && f.FieldType == typeof(string))
    .Select(f => (string)f.GetRawConstantValue()!);

foreach (var permission in allPermissions)
{
    builder.Services.AddAuthorization(options =>
        options.AddPolicy(permission, policy =>
            policy.Requirements.Add(new PermissionRequirement(permission))));
}
```

Usage in controllers:
```csharp
[Authorize(Policy = Permissions.ManageCampaigns)]
public async Task<IActionResult> CreateCampaign(...)
```

### Frontend `PermissionService`

```typescript
@Injectable({ providedIn: 'root' })
export class PermissionService {
  private permissions = new Set<string>();

  load(permissions: string[]): void {
    this.permissions = new Set(permissions);
  }

  has(permission: Permission): boolean {
    return this.permissions.has(permission);
  }
}
```

Loaded once after login from `GET /api/auth/permissions` — returns `string[]` of permission constant values for the current user.

### `HasPermissionDirective`

```typescript
@Directive({ selector: '[appHasPermission]', standalone: true })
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

Usage:
```html
<p-button *appHasPermission="Permissions.AssignLeads" label="Assign Lead" />
<p-button *appHasPermission="Permissions.ManageCampaigns" label="New Campaign" />
```

---

## Section 4 — Angular Route Guards

### Files

| File | Purpose |
|------|---------|
| `core/guards/role.guard.ts` | Checks user role against route `data.roles` |
| `core/guards/super-admin.guard.ts` | Isolates SuperAdmin to `/super-admin` |
| `features/auth/components/unauthorized/unauthorized.component.ts` | Simple 403 page |

### `RoleGuard`

```typescript
@Injectable({ providedIn: 'root' })
export class RoleGuard implements CanActivate {
  constructor(private authService: AuthService, private router: Router) {}

  canActivate(route: ActivatedRouteSnapshot): boolean {
    const allowedRoles: string[] = route.data['roles'] ?? [];
    const userRole = this.authService.getUserRole();
    if (allowedRoles.includes(userRole)) return true;
    this.router.navigate(['/unauthorized']);
    return false;
  }
}
```

### `SuperAdminGuard`

```typescript
@Injectable({ providedIn: 'root' })
export class SuperAdminGuard implements CanActivate {
  constructor(private authService: AuthService, private router: Router) {}

  canActivate(): boolean {
    const role = this.authService.getUserRole();
    if (role === 'SuperAdmin') {
      this.router.navigate(['/super-admin']);
      return false;
    }
    return true;
  }
}
```

### Route Protection Map (`app.routes.ts`)

```typescript
{ path: 'super-admin', canActivate: [SuperAdminGuard], loadChildren: ... },
{ path: 'leads',    canActivate: [RoleGuard], data: { roles: ['Admin','Sales Manager','Sales Rep'] }, loadChildren: ... },
{ path: 'insights', canActivate: [RoleGuard], data: { roles: ['Admin','Sales Manager','Sales Rep','Viewer'] }, loadChildren: ... },
{ path: 'agencies', canActivate: [RoleGuard], data: { roles: ['Admin'] }, loadChildren: ... },
{ path: 'admin',    canActivate: [RoleGuard], data: { roles: ['Admin'] }, loadChildren: ... },
{ path: 'data',     canActivate: [RoleGuard], data: { roles: ['Admin'] }, loadChildren: ... },
{ path: 'inventory',canActivate: [RoleGuard], data: { roles: ['Admin'] }, loadChildren: ... },
{ path: 'unauthorized', loadComponent: () => import('./features/auth/components/unauthorized/unauthorized.component').then(m => m.UnauthorizedComponent) },
```

### `/unauthorized` Component

Simple standalone page: "You don't have permission to view this page." + Back button using `Location.back()`. No sidebar chrome (uses a blank layout or no layout).

---

## Section 5 — Admin Permission Management UI

### Screen 1 — Role Permissions (enhance `/admin/rbac`)

**Changes to `role-screens.component`:**
- Group menu checkboxes by section (Insights, Lead Center, etc.)
- Section header with "select all" toggle and `X / Y selected` badge
- Greyed parent label when no children checked
- Confirmation diff before saving: "Removing 2, adding 1 for Sales Manager"

### Screen 2 — User Permissions (new `/admin/user-permissions`)

**Route:** `admin/user-permissions` (add to `admin.routes.ts`)
**Menu item:** "User Permissions" under Admin section (DisplayOrder = 3, between Roles & RBAC and System Audit Trail), icon `pi pi-user-edit`

**Layout:** Two-panel

**Left panel:**
- Searchable user list (`p-table`, lazy loaded)
- Each row: Full Name, Role badge, Agency
- Click row → loads right panel

**Right panel:**
- Summary banner: "5 inherited from Sales Rep · 2 granted · 1 revoked"
- Grouped by section (same grouping as Role screen)
- Per menu item: 3-state toggle — `Default` (grey) | `Granted` (green `+`) | `Revoked` (red `−`)
  - `Default` with role access → shows faint inherited checkmark
  - `Default` without role access → shows nothing
- "Reset All Overrides" button — clears all UserMenu rows for this user
- "Save" button — calls `PUT /api/menus/users/{userId}`

**Component file:** `features/admin/components/user-permissions/user-permissions.component.ts/html/scss`

---

## Section 6 — Multi-Tenant Lookup Hierarchy

### Three Tiers

| Tier | AgencyId | UserId | Description |
|------|----------|--------|-------------|
| Master | `null` | `null` | SuperAdmin-owned defaults |
| Agency | `agencyId` | `null` | Seeded from master on agency registration; agency-editable |
| User | `agencyId` | `userId` | Personal values; user-editable |

### Entity Changes: `Lookup`

Add fields to existing Lookup entity:

```csharp
public long? AgencyId { get; set; }           // null = master
public long? UserId { get; set; }             // null = agency-level
public long? MasterLookupId { get; set; }     // FK back to master record (for traceability)
public bool IsCustom { get; set; }            // true = added by agency/user, not from master
```

**Unique constraint:** `(Category, Value, AgencyId, UserId)` — prevents duplicates per scope.

### Seed on Registration

**Agency registration flow** (`AgencyService` or wherever agency is created):
```
1. Find all master lookups (AgencyId = null, UserId = null)
2. Copy each to agency scope: new Lookup { ...master fields, AgencyId = newAgencyId, MasterLookupId = master.LookupId }
3. Save all in one transaction
```

**User registration:** No action needed — users inherit agency lookups automatically via query.

### Query Resolution

`LookupService.GetLookupsAsync(category, agencyId, userId?)`:
```
1. If userId provided: return user-scope lookups for that category
2. Else: return agency-scope lookups for that category
3. (Master lookups are never directly exposed to agency users — only SuperAdmin sees them)
```

### SuperAdmin Lookup Management

SuperAdmin's `/admin/config` screen manages master lookups (`AgencyId = null`). When SuperAdmin adds a new master lookup:
- It is saved as master
- It is **not** auto-seeded to existing agencies (to avoid overwriting customizations)
- A "Sync to all agencies" button (optional, for future) could push new items to agencies that don't already have them

### Agency Admin Lookup Management

Agency Admin's `/admin/config` screen shows only their agency's lookups (`AgencyId = currentAgencyId`). They can:
- Add new values (saved as `IsCustom = true`)
- Edit label/display order
- Delete (soft-delete via `IsDeleted`)
- Cannot see or touch master or other agencies' lookups

### User Lookup Management

Individual users manage personal lookups from a settings page (future scope — noted but not implemented in this sub-project).

### API Changes

`LookupController` needs to scope all queries by the calling user's `AgencyId`. SuperAdmin calls use `AgencyId = null` to access master records.

---

## Modified Files Summary

### Backend

| File | Change |
|------|--------|
| `EliteLeads.Domain/Entities/UserMenu.cs` | New entity |
| `EliteLeads.Domain/Entities/RolePermission.cs` | New entity |
| `EliteLeads.Domain/Entities/UserPermission.cs` | New entity |
| `EliteLeads.Domain/Entities/Lookup.cs` | Add AgencyId, UserId, MasterLookupId, IsCustom fields |
| `EliteLeads.Common/Permissions.cs` | New constants class |
| `EliteLeads.Application/Interfaces/IPermissionService.cs` | New interface |
| `EliteLeads.Application/Services/PermissionService.cs` | New service |
| `EliteLeads.Application/Interfaces/IMenuService.cs` | Add UserMenu methods |
| `EliteLeads.Application/Services/MenuService.cs` | Merge logic + UserMenu methods |
| `EliteLeads.Application/Services/LookupService.cs` | Scope queries by AgencyId |
| `EliteLeads.Application/DTOs/MenuDto.cs` | Add UserMenuAssignmentDto |
| `EliteLeads.Application/DTOs/PermissionDto.cs` | New: UserPermissionDto |
| `EliteLeads.API/Controllers/MenusController.cs` | Add UserMenu endpoints |
| `EliteLeads.API/Controllers/AuthController.cs` | Add GET /api/auth/permissions |
| `EliteLeads.API/Controllers/LookupController.cs` | Scope by AgencyId |
| `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs` | Add UserMenu, RolePermission, UserPermission DbSets |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Update RoleMenu + add RolePermission seeds |
| `EliteLeads.API/Program.cs` | Register permission policies |
| `EliteLeads.API/Migrations/` | New migration for schema changes |

### Frontend

| File | Change |
|------|--------|
| `core/models/permissions.ts` | New constants file |
| `core/services/permission.service.ts` | New service |
| `core/directives/has-permission.directive.ts` | New structural directive |
| `core/guards/role.guard.ts` | New route guard |
| `core/guards/super-admin.guard.ts` | New isolation guard |
| `app.routes.ts` | Add canActivate guards to all top-level routes |
| `features/admin/components/role-screens/role-screens.component.ts/html/scss` | Enhance with grouping + diff summary |
| `features/admin/components/user-permissions/user-permissions.component.ts/html/scss` | New component |
| `features/admin/admin.routes.ts` | Add user-permissions route |
| `features/auth/components/unauthorized/unauthorized.component.ts/html/scss` | New 403 page |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Add User Permissions menu item |

---

## Implementation Order

1. DB schema — new entities + Lookup fields + migration
2. `Permissions.cs` constants + `RolePermission`/`UserPermission` seed data
3. `PermissionService` + policy registration in `Program.cs`
4. `AuthController` — `GET /api/auth/permissions` endpoint
5. Update `MenuService` — UserMenu merge logic + new endpoints
6. Update `LookupService` + `LookupController` — agency scoping
7. Update `SeedData.cs` — RoleMenu matrix + RolePermission matrix
8. `permissions.ts` + `PermissionService` (Angular) + `HasPermissionDirective`
9. `RoleGuard` + `SuperAdminGuard` + `/unauthorized` page
10. Wire guards into `app.routes.ts`
11. Enhance `role-screens.component` (grouping + diff)
12. New `user-permissions.component` (two-panel UI)
