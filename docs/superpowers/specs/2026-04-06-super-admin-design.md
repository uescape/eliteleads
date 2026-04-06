# Super Admin — Sub-project 5 Design

**Date:** 2026-04-06
**Status:** Approved
**Scope:** Full-stack — `EliteLeads.Application`, `EliteLeads.API`, `frontend/eliteleads-ui`

---

## Goal

Add a dedicated Super Admin area that gives platform operators full visibility across all agencies and the ability to manage subscription plans, data masking rules, and marketplace configuration — without being constrained by any tenant's plan or masking rules.

---

## Access Control

- **Role:** `SuperAdmin` — seeded alongside existing roles. Bypasses all plan enforcement and masking (already implemented in `PlanEnforcementService.IsSuperAdminAsync`).
- **Backend:** All `/api/super-admin/*` endpoints use `[Authorize(Roles = "SuperAdmin")]`. New config endpoints on existing controllers also gated to `SuperAdmin`.
- **Frontend:** `SuperAdminGuard` reads `roles` from the decoded JWT; redirects to `/insights/dashboard` if `SuperAdmin` is absent.
- **Layout:** `/super-admin/**` routes use a dedicated `SuperAdminLayoutComponent` — completely separate from the Sakai sidebar layout. Regular app layout is untouched.

---

## Seed Data

### New role
Add `"SuperAdmin"` to the seeded roles list in `SeedData.EnsureSeedDataAsync`.

### New user
Seed one default Super Admin user if none with the SuperAdmin role exists:

```
Email:    superadmin@eliteleads.com
Password: SuperAdmin@2025
FullName: Super Admin
Role:     SuperAdmin
```

---

## Backend

### New Files

#### `EliteLeads.Application/DTOs/SuperAdminDto.cs`

```csharp
namespace EliteLeads.Application.DTOs;

public class PlatformOverviewDto
{
    public int TotalAgencies { get; set; }
    public int ActiveAgencies { get; set; }
    public int TotalUsers { get; set; }
    public int MonthlyActiveUsers { get; set; }   // LastLogin >= 30 days ago
    public int PublicLeadPoolSize { get; set; }   // Lead.IsPublic == true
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
    public int QuotaLimit { get; set; }   // from plan.MaxLeads (-1 = unlimited)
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
    public int NewQuotaUsed { get; set; }   // set all agency members' LeadQuotaUsed to this value
}

public class AdjustAgencyCreditDto
{
    public long Amount { get; set; }   // positive = add, negative = deduct
    public string Reason { get; set; } = string.Empty;
}
```

#### `EliteLeads.Application/Interfaces/ISuperAdminService.cs`

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ISuperAdminService
{
    Task<ApiResponse<PlatformOverviewDto>> GetPlatformOverviewAsync();
    Task<ApiResponse<List<AgencySummaryDto>>> GetAgenciesAsync();
    Task<ApiResponse<AgencyDetailDto>> GetAgencyDetailAsync(long agencyId);
    Task<ApiResponse<bool>> UpdateAgencyPlanAsync(long agencyId, UpdateAgencyPlanDto dto, long adminUserId);
    Task<ApiResponse<bool>> OverrideAgencyQuotaAsync(long agencyId, OverrideAgencyQuotaDto dto, long adminUserId);
    Task<ApiResponse<bool>> AdjustAgencyCreditAsync(long agencyId, AdjustAgencyCreditDto dto, long adminUserId);
}
```

#### `EliteLeads.Application/Services/SuperAdminService.cs`

One method per interface method. Key implementation notes:

- `GetPlatformOverviewAsync`: MAU = `Users.Count(u => u.LastLogin >= DateTime.UtcNow.AddDays(-30))`. Credits = `SumAsync(t => (long?)t.Credits) ?? 0L` across all transactions. Public pool = `Leads.Count(l => l.IsPublic == true)`.
- `GetAgenciesAsync`: joins `Agencies` → `SubscriptionPlan` → counts members + acquired leads + credit sum. All bulk, no N+1.
- `GetAgencyDetailAsync`: loads agency + owner + plan + members (with `LeadQuotaUsed`) + credit sum. Returns `QuotaLimit` = plan.MaxLeads.
- `UpdateAgencyPlanAsync`: updates `Agency.SubscriptionPlanId`. Verifies plan exists.
- `OverrideAgencyQuotaAsync`: `ExecuteUpdateAsync` on all `Users` where `AgencyId == agencyId`, sets `LeadQuotaUsed = dto.NewQuotaUsed`.
- `AdjustAgencyCreditAsync`: inserts `LeadCreditTransaction { AgencyId = agencyId, Type = "AdminAdjustment", Credits = dto.Amount, Reason = dto.Reason, CreatedBy = adminUserId, CreatedAt = UtcNow }`.

#### `EliteLeads.Application/Interfaces/ISubscriptionPlanService.cs`

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ISubscriptionPlanService
{
    Task<ApiResponse<List<SubscriptionPlanDto>>> GetAllAsync();
    Task<ApiResponse<SubscriptionPlanDto>> UpdateAsync(long planId, UpdateSubscriptionPlanDto dto, long adminUserId);
}
```

#### `EliteLeads.Application/Services/SubscriptionPlanService.cs`

- `GetAllAsync`: returns all plans ordered by `PlanId`, `AsNoTracking`.
- `UpdateAsync`: finds plan by `PlanId`, maps all dto fields, sets `UpdatedBy = adminUserId`, `UpdatedAt = UtcNow`, saves.

#### `EliteLeads.API/Controllers/SuperAdminController.cs`

```
[ApiController]
[Route("api/super-admin")]
[Authorize(Roles = "SuperAdmin")]

GET  /api/super-admin/overview                    → GetPlatformOverviewAsync()
GET  /api/super-admin/agencies                    → GetAgenciesAsync()
GET  /api/super-admin/agencies/{id}               → GetAgencyDetailAsync(id)
PUT  /api/super-admin/agencies/{id}/plan          → UpdateAgencyPlanAsync(id, dto, userId)
PUT  /api/super-admin/agencies/{id}/quota         → OverrideAgencyQuotaAsync(id, dto, userId)
POST /api/super-admin/agencies/{id}/credit        → AdjustAgencyCreditAsync(id, dto, userId)
```

All return `Ok(result)` on success, `BadRequest(result)` on failure.

#### `EliteLeads.API/Controllers/SubscriptionPlansController.cs`

```
[ApiController]
[Route("api/subscription-plans")]
[Authorize(Roles = "SuperAdmin")]

GET /api/subscription-plans        → GetAllAsync()
PUT /api/subscription-plans/{id}   → UpdateAsync(id, dto, userId)
```

### Modified Files

#### `EliteLeads.Application/Interfaces/IDataMaskingService.cs`

Add:
```csharp
Task<ApiResponse<List<FieldMaskingConfigDto>>> GetAllConfigsAsync();
Task<ApiResponse<FieldMaskingConfigDto>> CreateConfigAsync(UpsertFieldMaskingConfigDto dto, long adminUserId);
Task<ApiResponse<FieldMaskingConfigDto>> UpdateConfigAsync(long configId, UpsertFieldMaskingConfigDto dto, long adminUserId);
Task<ApiResponse<bool>> DeleteConfigAsync(long configId);
```

#### `EliteLeads.Application/Services/DataMaskingService.cs`

Implement the 4 new methods. `CreateConfigAsync` and `UpdateConfigAsync` set `UpdatedBy = adminUserId`, `UpdatedAt = UtcNow`. `DeleteConfigAsync` hard-deletes the row (no soft-delete on this entity).

#### `EliteLeads.API/Controllers/MaskingConfigController.cs` (new)

```
[ApiController]
[Route("api/masking-config")]
[Authorize(Roles = "SuperAdmin")]

GET    /api/masking-config        → GetAllConfigsAsync()
POST   /api/masking-config        → CreateConfigAsync(dto, userId)
PUT    /api/masking-config/{id}   → UpdateConfigAsync(id, dto, userId)
DELETE /api/masking-config/{id}   → DeleteConfigAsync(id)
```

#### `EliteLeads.Application/Interfaces/IMarketplaceService.cs`

Add:
```csharp
Task<ApiResponse<MarketplaceConfigDto>> GetConfigAsync();
Task<ApiResponse<MarketplaceConfigDto>> UpdateConfigAsync(UpdateMarketplaceConfigDto dto, long adminUserId);
```

#### `EliteLeads.Application/Services/MarketplaceService.cs`

Implement both methods. `UpdateConfigAsync`: loads the single `MarketplaceConfig` row (there is always exactly one), maps all fields, sets `UpdatedBy`/`UpdatedAt`, saves.

#### `EliteLeads.API/Controllers/MarketplaceController.cs`

Add 2 new endpoints (also `[Authorize(Roles = "SuperAdmin")]` on these actions only):
```
GET /api/marketplace/config   → GetConfigAsync()
PUT /api/marketplace/config   → UpdateConfigAsync(dto, userId)
```

#### `EliteLeads.API/Program.cs`

Add:
```csharp
builder.Services.AddScoped<ISuperAdminService, SuperAdminService>();
builder.Services.AddScoped<ISubscriptionPlanService, SubscriptionPlanService>();
```

#### `EliteLeads.Infrastructure/Data/SeedData.cs`

- Add `"SuperAdmin"` to the `requiredRoles` array.
- Add a seeded super admin user in the same block as the existing seed users:
  ```csharp
  new { Username = "superadmin", Email = "superadmin@eliteleads.com", Password = "SuperAdmin@2025", FullName = "Super Admin", Role = "SuperAdmin" }
  ```

---

## Frontend (Angular)

### New Files

All under `frontend/eliteleads-ui/src/app/`:

| File | Responsibility |
|------|----------------|
| `core/guards/super-admin.guard.ts` | Reads JWT roles; redirects non-SuperAdmin |
| `layout/super-admin-layout/super-admin-layout.component.ts` | Minimal shell: left nav + router-outlet |
| `layout/super-admin-layout/super-admin-layout.component.html` | Left nav links to 6 screens + top bar |
| `layout/super-admin-layout/super-admin-layout.component.scss` | Scoped styles |
| `features/super-admin/super-admin.routes.ts` | 6 routes under SuperAdminLayoutComponent |
| `features/super-admin/models/super-admin.model.ts` | All TypeScript interfaces |
| `features/super-admin/services/super-admin.service.ts` | Calls `/api/super-admin/*` |
| `features/super-admin/services/subscription-plan.service.ts` | Calls `/api/subscription-plans` |
| `features/super-admin/services/masking-config.service.ts` | Calls `/api/masking-config` |
| `features/super-admin/services/marketplace-config.service.ts` | Calls `/api/marketplace/config` |
| `features/super-admin/components/platform-overview/` | 5 stat cards (read-only) |
| `features/super-admin/components/agency-list/` | p-table of agencies; row click → detail |
| `features/super-admin/components/agency-detail/` | Inline editable plan/quota/credit + member table |
| `features/super-admin/components/subscription-plans/` | Inline editable plan table |
| `features/super-admin/components/masking-config/` | Inline editable table with Add row |
| `features/super-admin/components/marketplace-config/` | Inline form with Save button |

### Modified Files

| File | Change |
|------|--------|
| `app/app.routes.ts` | Add `{ path: 'super-admin', loadChildren: () => import('./features/super-admin/super-admin.routes'), canActivate: [SuperAdminGuard] }` |

### TypeScript Models (`super-admin.model.ts`)

```typescript
export interface PlatformOverviewDto {
  totalAgencies: number;
  activeAgencies: number;
  totalUsers: number;
  monthlyActiveUsers: number;
  publicLeadPoolSize: number;
  totalCreditsInCirculation: number;
}

export interface AgencySummaryDto {
  agencyId: number;
  agencyName: string;
  planName: string | null;
  subscriptionStatus: string | null;
  memberCount: number;
  acquiredLeads: number;
  creditBalance: number;
}

export interface AgencyDetailDto {
  agencyId: number;
  agencyName: string;
  ownerName: string;
  subscriptionPlanId: number | null;
  planName: string | null;
  subscriptionStatus: string | null;
  subscriptionStart: string | null;
  subscriptionEnd: string | null;
  maxUsers: number;
  isActive: boolean;
  totalAcquiredLeads: number;
  creditBalance: number;
  members: MemberQuotaDto[];
}

export interface MemberQuotaDto {
  userId: number;
  fullName: string;
  email: string;
  leadQuotaUsed: number;
  quotaLimit: number;
}

export interface SubscriptionPlanDto {
  planId: number;
  planName: string;
  priceMonthly: number;
  maxLeads: number;
  maxUsers: number;
  quotaResetType: string;
  canUsePipeline: boolean;
  canUseActivityLog: boolean;
  canExportData: boolean;
  canManageCampaigns: boolean;
  canUseRbac: boolean;
  canBypassMasking: boolean;
  canAccessMarketplace: boolean;
  isActive: boolean;
}

export interface FieldMaskingConfigDto {
  configId: number;
  entityName: string;
  fieldName: string;
  maskingFormat: string;
  maskPattern: string | null;
  appliesToPlans: string;
  isActive: boolean;
}

export interface MarketplaceConfigDto {
  configId: number;
  creditsEarnedPerPublish: number;
  quotaBoostPerPublish: number;
  costToAcquireLead: number;
  minContributionRatio: number;
  isMarketplaceEnabled: boolean;
}
```

### `SuperAdminGuard`

Injects `AuthService` and calls `authService.getCurrentUser()?.roles.includes('SuperAdmin')`. `UserInfo` already exposes `roles: string[]` — no JWT decoding needed. If the check returns false/null, calls `router.navigate(['/insights/dashboard'])` and returns `false`.

### `super-admin.routes.ts`

```typescript
export const SUPER_ADMIN_ROUTES: Routes = [
  {
    path: '',
    component: SuperAdminLayoutComponent,
    children: [
      { path: '', redirectTo: 'overview', pathMatch: 'full' },
      { path: 'overview', loadComponent: () => import('./components/platform-overview/...') },
      { path: 'agencies', loadComponent: () => import('./components/agency-list/...') },
      { path: 'agencies/:id', loadComponent: () => import('./components/agency-detail/...') },
      { path: 'plans', loadComponent: () => import('./components/subscription-plans/...') },
      { path: 'masking', loadComponent: () => import('./components/masking-config/...') },
      { path: 'marketplace', loadComponent: () => import('./components/marketplace-config/...') }
    ]
  }
];
```

### Inline Edit Pattern (Agency Detail + Masking Config)

- Each editable field binds to a local copy of the data (`editForm` object).
- On page load, `editForm` is populated from the API response.
- Saving calls the appropriate API method and refreshes the display on success.
- For masking config: a `newRule` object is bound to the "Add row" inputs; clicking Save calls `createConfig()` and pushes the result into the list.
- Errors shown via `p-message` below the affected section.

---

## Error States

| Condition | Backend | Frontend |
|-----------|---------|----------|
| Non-SuperAdmin hits endpoint | 403 Forbidden | Guard prevents navigation; shows redirect |
| Agency not found | `Fail("Agency not found.")` → 400 | `p-message` error |
| Plan not found during plan change | `Fail("Plan not found.")` → 400 | `p-message` error |
| Credit adjustment with amount = 0 | `Fail("Amount must be non-zero.")` → 400 | `p-message` error |
| MarketplaceConfig row missing | `Fail("Marketplace config not initialised.")` → 400 | `p-message` error |

---

## Out of Scope

- Per-user (non-agency) quota overrides — only agency-level in this sub-project
- Audit log of admin actions (tracked via `UpdatedBy`/`CreatedBy` fields only)
- Creating or deleting subscription plans (edit only)
- Impersonation / login-as-user
