# Role-Based Menu (RBAC) Design — EliteLeads

**Date:** 2026-04-03  
**Status:** Approved  
**Scope:** Full-stack — `EliteLeads.Core`, `EliteLeads.Application`, `EliteLeads.API`, `frontend/eliteleads-ui`

---

## Goal

Seed a 29-item hierarchical menu into the database, implement a backend API for dynamic menu loading and role-screen assignment, restructure all Angular routes to match the new navigation structure, and deliver an admin screen for assigning screens to roles. The sidebar is fully driven by the API based on the logged-in user's role.

---

## Decisions

| Question | Decision |
|----------|----------|
| Menu storage | DB-driven via `Menu` + `RoleMenu` entities (already in schema) |
| Sidebar source | `GET /api/menus/my-menus` — fully dynamic, no hardcoded items |
| Admin UI pattern | Role-focused: select role → checklist of screens |
| Menu hierarchy | 6 parent groups, 21 leaf screens |
| Placeholder screens | 1 shared `ComingSoonComponent` reused for all 15 non-built screens |
| Route style | All routes reorganized under feature group paths |
| Old routes | Redirect entries added so existing bookmarks don't break |
| Admin access | Seeded via RoleMenu rows at startup (not enforced in code) |
| No menus assigned | Redirect to `/no-access` page |
| Architecture | Option A: dedicated `MenuService` + `MenusController` |

---

## Menu Seed Data

### Menu Rows (29 total — 6 parents + 23 leaves)

| MenuId | MenuName | MenuPath | ParentMenuId | DisplayOrder | Icon |
|--------|----------|----------|--------------|--------------|------|
| 1 | Insights | null | null | 1 | pi pi-chart-bar |
| 2 | Global Dashboard | /insights/dashboard | 1 | 1 | pi pi-chart-line |
| 3 | Agency Performance | /insights/agency-performance | 1 | 2 | pi pi-building |
| 4 | Lead Velocity | /insights/lead-velocity | 1 | 3 | pi pi-bolt |
| 5 | Conversion Reports | /insights/conversion-reports | 1 | 4 | pi pi-chart-bar |
| 6 | Lead Center | null | null | 2 | pi pi-users |
| 7 | Search | /leads/search | 6 | 1 | pi pi-search |
| 8 | My Active Pipeline | /leads/pipeline | 6 | 2 | pi pi-filter |
| 9 | Unassigned Pool | /leads/unassigned | 6 | 3 | pi pi-inbox |
| 10 | Task Scheduler | /leads/tasks | 6 | 4 | pi pi-calendar |
| 11 | Lost & Archived | /leads/archived | 6 | 5 | pi pi-archive |
| 12 | Inventory | null | null | 3 | pi pi-box |
| 13 | Live Listings | /inventory/listings | 12 | 1 | pi pi-list |
| 14 | Interactive Map | /inventory/map | 12 | 2 | pi pi-map |
| 15 | Inventory Logs | /inventory/logs | 12 | 3 | pi pi-history |
| 16 | Data | null | null | 4 | pi pi-database |
| 17 | API Configuration | /data/api-config | 16 | 1 | pi pi-cog |
| 18 | Webhook Monitor | /data/webhooks | 16 | 2 | pi pi-share-alt |
| 19 | Bulk Import Hub | /data/import | 16 | 3 | pi pi-upload |
| 20 | Source Mapping | /data/source-mapping | 16 | 4 | pi pi-sitemap |
| 21 | Agencies | null | null | 5 | pi pi-building |
| 22 | Agency Directory | /agencies/directory | 21 | 1 | pi pi-list |
| 23 | Commission Manager | /agencies/commissions | 21 | 2 | pi pi-percentage |
| 24 | Payout Records | /agencies/payouts | 21 | 3 | pi pi-wallet |
| 25 | Settings/Admin | null | null | 6 | pi pi-cog |
| 26 | Staff Accounts | /admin/staff | 25 | 1 | pi pi-user |
| 27 | Roles & RBAC | /admin/rbac | 25 | 2 | pi pi-lock |
| 28 | System Audit Trail | /admin/audit | 25 | 3 | pi pi-shield |
| 29 | Global Config | /admin/config | 25 | 4 | pi pi-sliders-h |

> Note: IDs are logical references for seeding — actual DB IDs assigned by identity column.

### RoleMenu Seed Assignments

| Role | Assigned Screens (leaf MenuIds) | Parent groups auto-included |
|------|--------------------------------|----------------------------|
| Admin | All 21 leaf screens | All 6 parent groups |
| Sales Manager | Global Dashboard, Agency Performance, Lead Velocity, Conversion Reports, Search, Pipeline, Unassigned Pool, Task Scheduler, Lost & Archived, Agency Directory | Insights, Lead Center, Agencies |
| Sales Rep | Global Dashboard, Search, My Active Pipeline, Task Scheduler | Insights, Lead Center |
| Viewer | Global Dashboard, Conversion Reports | Insights |

---

## Route Reorganization

### Existing Routes → New Routes

| Old | New | Component |
|-----|-----|-----------|
| `/dashboard` | `/insights/dashboard` | Existing `DashboardComponent` |
| `/leads` | `/leads/search` | Existing `LeadListComponent` |
| `/companies` | `/agencies/directory` | Existing `CompanyListComponent` |
| `/admin/users` | `/admin/staff` | Existing `UserListComponent` |
| `/admin/lookups` | `/admin/config` | Existing `LookupListComponent` |

### Redirects (for backward compatibility)

```typescript
{ path: 'dashboard', redirectTo: '/insights/dashboard', pathMatch: 'full' },
{ path: 'leads', redirectTo: '/leads/search', pathMatch: 'full' },
{ path: 'companies', redirectTo: '/agencies/directory', pathMatch: 'full' },
{ path: 'admin/users', redirectTo: '/admin/staff', pathMatch: 'full' },
{ path: 'admin/lookups', redirectTo: '/admin/config', pathMatch: 'full' },
```

### Full New Route Structure

```
/insights/dashboard                → DashboardComponent
/insights/agency-performance       → ComingSoonComponent (title: 'Agency Performance')
/insights/lead-velocity            → ComingSoonComponent (title: 'Lead Velocity')
/insights/conversion-reports       → ComingSoonComponent (title: 'Conversion Reports')

/leads/search                      → LeadListComponent
/leads/pipeline                    → ComingSoonComponent (title: 'My Active Pipeline')
/leads/unassigned                  → ComingSoonComponent (title: 'Unassigned Pool')
/leads/tasks                       → ComingSoonComponent (title: 'Task Scheduler')
/leads/archived                    → ComingSoonComponent (title: 'Lost & Archived')

/inventory/listings                → ComingSoonComponent (title: 'Live Listings')
/inventory/map                     → ComingSoonComponent (title: 'Interactive Map')
/inventory/logs                    → ComingSoonComponent (title: 'Inventory Logs')

/data/api-config                   → ComingSoonComponent (title: 'API Configuration')
/data/webhooks                     → ComingSoonComponent (title: 'Webhook Monitor')
/data/import                       → ComingSoonComponent (title: 'Bulk Import Hub')
/data/source-mapping               → ComingSoonComponent (title: 'Source Mapping')

/agencies/directory                → CompanyListComponent
/agencies/commissions              → ComingSoonComponent (title: 'Commission Manager')
/agencies/payouts                  → ComingSoonComponent (title: 'Payout Records')

/admin/staff                       → UserListComponent
/admin/rbac                        → RoleScreensComponent
/admin/audit                       → ComingSoonComponent (title: 'System Audit Trail')
/admin/config                      → LookupListComponent

/no-access                         → NoAccessComponent (outside layout shell)
```

---

## Backend Design

### DTOs (`EliteLeads.Application/DTOs/MenuDto.cs`)

```csharp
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

### IMenuService (`EliteLeads.Application/Services/IMenuService.cs`)

```csharp
public interface IMenuService
{
    Task<List<MenuItemDto>> GetMenusForUserAsync(long userId);
    Task<List<MenuItemDto>> GetAllMenusAsync();
    Task<RoleMenuAssignmentDto> GetRoleMenuAssignmentAsync(long roleId);
    Task UpdateRoleMenusAsync(long roleId, List<long> menuIds);
}
```

### MenuService Implementation

**`GetMenusForUserAsync(userId)`:**
1. Load user's role IDs from `UserRoles` where `UserId = userId`
2. Query `RoleMenus` where `RoleId IN (roleIds)` → distinct `MenuId` set
3. Load all `Menu` rows where `MenuId IN (assignedIds OR ParentMenuId IN assignedIds)` and `IsDeleted = false`
4. Build tree: group by `ParentMenuId`, order by `DisplayOrder`
5. Return list of parent nodes with `Children` populated

**`GetAllMenusAsync()`:**
- Return all non-deleted menus flat (no tree building) ordered by `ParentMenuId, DisplayOrder`

**`UpdateRoleMenusAsync(roleId, menuIds)`:**
- Delete all existing `RoleMenu` rows where `RoleId = roleId`
- Insert new `RoleMenu` rows for each `menuId` in `menuIds`
- Wrap in a transaction

### MenusController (`EliteLeads.API/Controllers/MenusController.cs`)

```
GET  /api/menus/my-menus          [Authorize]              → GetMenusForUserAsync(currentUserId)
GET  /api/menus                   [Authorize(Roles=Admin)]  → GetAllMenusAsync()
GET  /api/menus/roles/{roleId}    [Authorize(Roles=Admin)]  → GetRoleMenuAssignmentAsync(roleId)
PUT  /api/menus/roles/{roleId}    [Authorize(Roles=Admin)]  → UpdateRoleMenusAsync(roleId, dto.MenuIds)
```

Current user ID extracted from JWT claims (`User.FindFirstValue(ClaimTypes.NameIdentifier)`).

---

## Frontend Design

### Model (`src/app/core/models/menu.model.ts`)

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

export interface RoleMenuAssignmentDto {
  roleId: number;
  roleName: string;
  assignedMenuIds: number[];
}
```

### MenuService (`src/app/core/services/menu.service.ts`)

```typescript
@Injectable({ providedIn: 'root' })
export class MenuService {
  getMyMenus(): Observable<MenuItemDto[]>
  getAllMenus(): Observable<MenuItemDto[]>
  getRoleMenus(roleId: number): Observable<RoleMenuAssignmentDto>
  updateRoleMenus(roleId: number, menuIds: number[]): Observable<void>
}
```

### Layout Changes

**`layout.component.ts`:**
- Remove hardcoded `menuItems` array and `isAdmin` check
- Inject `MenuService`; call `getMyMenus()` in `ngOnInit`
- `menuItems: MenuItemDto[] = []` — populated from API
- `loading = true` until API responds
- If response is empty → `router.navigate(['/no-access'])`
- `openGroups = new Set<number>()` — tracks expanded group state
- Auto-open group on init if any child route matches current URL
- `toggleGroup(menuId: number)` / `isGroupOpen(menuId: number): boolean`

**`layout.component.html` sidebar nav:**
- Flat items: `<a routerLink routerLinkActive="active" class="nav-item">`
- Group items: non-navigable `<div class="nav-group-header">` + collapsible children with indent

**`layout.component.scss`:**
- `.nav-group-header` — same padding as nav-item, cursor pointer, chevron icon
- `.nav-child` — left indent (`padding-left: 2rem`) to show hierarchy
- `.group-chevron.rotated` — 180° rotation when group is open

### Shared Component: `ComingSoonComponent`

**Location:** `src/app/shared/components/coming-soon/coming-soon.component.ts`

- Standalone component
- Reads `title` from `ActivatedRoute.snapshot.data['title']`
- Renders: centered card, `pi pi-wrench` icon, title, "This screen is coming soon." message
- Used by all 15 placeholder routes via `data: { title: '...' }`

### Admin Page: `RoleScreensComponent`

**Location:** `src/app/features/admin/components/role-screens/`

**Behavior:**
1. On init: parallel load of all roles (`GET /api/users/roles`) + all menus (`GET /api/menus`)
2. `p-select` dropdown — select a role
3. On role change: load current assignments (`GET /api/menus/roles/{roleId}`)
4. Checklist: parent groups as non-checkable section dividers; leaf items as checkboxes
5. Auto-include parent `menuId` when any child is checked; auto-remove parent when all children unchecked
6. Save button: `PUT /api/menus/roles/{roleId}` with full `selectedMenuIds` array → success toast

### No-Access Page: `NoAccessComponent`

**Location:** `src/app/features/auth/components/no-access/`

- Standalone, rendered outside the `app-layout` shell
- Centered: lock icon, title "No Access", message "You don't have access to any screens. Please contact your administrator."
- Logout button → `AuthService.logout()` + navigate to `/auth/login`

---

## Files Changed

### Backend

| File | Change |
|------|--------|
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Add 27 menu rows + RoleMenu rows for 4 roles |
| `EliteLeads.Application/DTOs/MenuDto.cs` | New — 3 DTOs |
| `EliteLeads.Application/Services/IMenuService.cs` | Implement stub — 4 method signatures |
| `EliteLeads.Application/Services/MenuService.cs` | New — 4 method implementations |
| `EliteLeads.API/Controllers/MenusController.cs` | New — 4 endpoints |
| `EliteLeads.API/Program.cs` | Register `MenuService` in DI |

### Frontend

| File | Change |
|------|--------|
| `src/app/core/models/menu.model.ts` | New — `MenuItemDto`, `RoleMenuAssignmentDto` |
| `src/app/core/services/menu.service.ts` | New — 4 HTTP methods |
| `src/app/app.routes.ts` | Full restructure + 5 redirect entries |
| `src/app/shared/components/coming-soon/coming-soon.component.ts` | New — shared placeholder |
| `src/app/layout/layout.component.ts` | Dynamic menu, group toggle, loading state |
| `src/app/layout/layout.component.html` | Two-level sidebar nav |
| `src/app/layout/layout.component.scss` | Group header, nav-child indent, chevron styles |
| `src/app/features/admin/components/role-screens/role-screens.component.*` | New — 3 files |
| `src/app/features/auth/components/no-access/no-access.component.ts` | New |
| `src/app/features/admin/admin.routes.ts` | Add rbac, audit, staff, config routes |

---

## Out of Scope

- Building real implementations of placeholder screens
- Per-user menu overrides (role-only)
- Menu CRUD (create/edit/delete menus via UI)
- Audit trail implementation
