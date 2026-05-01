# EliteLeads — Knowledge Base

> **Purpose:** Single living reference for the state of the platform — what's built, how it works, patterns to follow, and what's still pending. Read this before starting any new feature.

---

## 1. Project at a Glance

EliteLeads is a **multi-tenant Lead Management SaaS** for sales agencies.

| Layer | Technology |
|---|---|
| Backend API | ASP.NET Core 10, Entity Framework Core (Code First), SQL Server |
| Auth | ASP.NET Identity + JWT (access + refresh tokens) |
| Frontend | Angular 18+ (standalone components), PrimeNG v20, Sakai template |
| Background jobs | Hangfire (SQL Server storage) |
| Tests | xUnit (EliteLeads.Tests, 93 tests passing) |

---

## 2. Solution Structure

```
EliteLeads.API           → Controllers (thin — no business logic)
EliteLeads.Application   → Services, DTOs, Interfaces, business logic
EliteLeads.Core          → Domain entities, enums (no EF / framework refs)
EliteLeads.Infrastructure→ EF DbContext, Identity, Repository implementations
EliteLeads.Common        → Shared utilities, ApiResponse<T>, JwtSettings
EliteLeads.Tests         → xUnit integration tests
EliteLeads.Web           → Legacy MVC project (not the active API)

frontend/eliteleads-ui/  → Angular application
  src/app/
    core/               → auth, guards, interceptors, services, models
    shared/             → reusable components (breadcrumb, theme-toggle, coming-soon)
    layout/             → LayoutComponent, PublicLayoutComponent, SuperAdminLayoutComponent
    features/           → one folder per feature area
```

---

## 3. Domain Model (Key Entities)

### Tenancy
- **Agency** — the tenant. Has `AgencyId`, `OwnerUserId`, `SubscriptionPlanId`, `MaxUsers`, `IsActive`.
- **ApplicationUser** — extends `IdentityUser<long>`. Has `AgencyId` (nullable FK), `SubscriptionPlanId`, `IsActive`, `LastLogin`.
- **SubscriptionPlan** — defines feature flags (`CanUsePipeline`, `CanUseRbac`, `CanAccessMarketplace`, etc.), `MaxLeads`, `MaxUsers`, `PriceMonthly`.

### Leads
- **Lead** — core entity. `AgencyId`, `OwnerId`, `StatusId`, `SourceId`, `CompanyId`.
- **LeadAcquisition** — marketplace-acquired leads. Has `PipelineStageId`, `CampaignId`.
- **LeadHistory** / **LeadActivity** — audit trail.
- **LeadTask** — tasks attached to acquired leads.

### Pipeline & Sales
- **PipelineStage** — agency-specific stages (`IsWon`, `IsLost`).
- **Campaign** / **CampaignLead** — email/outreach campaigns tied to acquired leads.

### Access Control
- **Menu** — application screens/features with `menuPath`, hierarchical (`ParentMenuId`).
- **RoleMenu** — which menus a role can see.
- **UserMenu** — per-user overrides: `IsGranted=true` (explicit grant) or `IsGranted=false` (explicit revoke).
- **RolePermission** / **UserPermission** — granular permission strings (currently unused in UI).

### Data Integration (Phase F/G)
- **ApiKey** / **ApiKeyAudit** — inbound API authentication.
- **OutboundCredential** — encrypted third-party service credentials.
- **WebhookConfig** / **WebhookLog** / **WebhookEventQueue** — outbound webhook delivery with retry.
- **SourceMapping** / **SourceDetectionRule** — maps inbound data to lead fields.
- **ImportLog** / **ImportJob** — CSV import history and async job tracking.

### Platform Config
- **MarketplaceConfig** — global marketplace economy settings.
- **FieldMaskingConfig** — per-field data masking rules by plan.
- **Lookup** — generic key-value metadata (statuses, industries, sources, etc.).
- **ContactSubmission** — public contact form submissions.

---

## 4. API Endpoints (Complete)

| Controller | Base Route | Key Endpoints |
|---|---|---|
| AuthController | `/api/auth` | POST login, register, refresh; GET permissions |
| UsersController | `/api/users` | CRUD users (agency-scoped for Admin, all for SuperAdmin); GET/POST roles |
| MenusController | `/api/menus` | Role-menu assignments; user menu overrides |
| LeadsController | `/api/leads` | CRUD leads, search/filter |
| CompaniesController | `/api/companies` | CRUD companies |
| DashboardController | `/api/dashboard` | Summary stats |
| AgencyDashboardController | `/api/agency-dashboard` | Agency-level stats |
| CampaignsController | `/api/campaigns` | CRUD campaigns, add/remove leads |
| WorkflowController | `/api/workflow` | Lead workflow transitions |
| InsightsController | `/api/insights` | Lead velocity, conversion reports, agency performance |
| InventoryController | `/api/inventory` | Live lead listings (marketplace browsing) |
| MarketplaceController | `/api/marketplace` | Publish/acquire leads |
| DataIntegrationController | `/api/data-integration` | API keys, credentials, webhooks, source mappings |
| ImportController | `/api/import` | CSV upload/preview, async jobs, retry |
| InboundLeadsController | `/api/inbound` | Receive leads via API key auth |
| SourceDetectionRulesController | `/api/source-detection` | Manage + test source detection rules |
| ContactController | `/api/contact` | Public contact form submission |
| SuperAdminController | `/api/super-admin` | Platform overview, agency management |
| SubscriptionPlansController | `/api/subscription-plans` | CRUD plans |
| MaskingConfigController | `/api/masking-config` | CRUD field masking rules |
| LookupsController | `/api/lookups` | CRUD lookup values |

### Standard Response Envelope
```json
{ "success": true, "data": {}, "message": "" }
```
All endpoints return `ApiResponse<T>` or `ApiResponse` from `EliteLeads.Common.Models`.

---

## 5. Authentication & Authorization

### JWT Claims
```
ClaimTypes.NameIdentifier  → userId (long)
ClaimTypes.Email           → email
ClaimTypes.Name            → fullName
ClaimTypes.Role            → role (one per claim, can be multiple)
AgencyId                   → agencyId (long, "0" or "" if none)
Jti                        → unique token ID
```

### Roles (seeded)
- `SuperAdmin` — full platform access, manages all agencies
- `Admin` — manages own agency (users, config, permissions)
- `Sales Manager` — manages leads, pipeline, campaigns for their agency
- `Sales Rep` — works leads assigned to them
- `Viewer` — read-only access

### Access Control Flow
1. JWT → `ClaimTypes.Role` → ASP.NET `[Authorize(Roles="...")]`
2. `role.guard.ts` (Angular) — checks route `data.roles`; **SuperAdmin bypasses all role checks**
3. Menu access → `RoleMenu` + `UserMenu` override table; resolved by `MenuService.GetMenusForUserAsync`

### Key Rule
**SuperAdmin** is redirected to `/super-admin` on login. They can also navigate anywhere in the authenticated shell. Regular roles are blocked from `/super-admin`.

---

## 6. Frontend Architecture

### Layout Shells
| Shell | Routes | Description |
|---|---|---|
| `PublicLayoutComponent` | `/`, `/pricing`, `/contact` | Header + footer, no auth required |
| `LayoutComponent` | All `/insights`, `/leads`, `/admin`, etc. | Dark sidebar, topbar, breadcrumb |
| `SuperAdminLayoutComponent` | `/super-admin/**` | Dark sidebar (same style), "Super Admin" badge |

### Feature Areas
| Route | Feature |
|---|---|
| `/insights/dashboard` | KPI dashboard, charts |
| `/insights/lead-velocity` | Lead acquisition trends |
| `/insights/conversion` | Conversion funnel reports |
| `/insights/agency-performance` | Agency ranking and performance |
| `/leads` | Lead list with multi-filter search |
| `/leads/:id` | Lead detail, tasks, activity log |
| `/leads/pipeline` | Kanban pipeline view |
| `/leads/campaigns` | Campaign list and management |
| `/leads/task-scheduler` | Scheduled tasks view |
| `/leads/unassigned` | Unassigned lead pool |
| `/inventory/listings` | Marketplace live listings |
| `/inventory/logs` | Inventory/acquisition logs |
| `/data/api-config` | API keys and outbound credentials |
| `/data/webhooks` | Webhook monitor and logs |
| `/data/import` | Bulk CSV import with async progress |
| `/data/source-mapping` | Source mapping and detection rules |
| `/agencies/dashboard` | Agency dashboard (owner view) |
| `/agencies/directory` | Company/agency directory |
| `/admin` | Admin dashboard (stats, quick links) |
| `/admin/staff` | User management (agency-scoped) |
| `/admin/rbac` | Role → Menu permission assignment |
| `/admin/user-permissions` | Per-user menu overrides |
| `/admin/config` | Lookup configuration |
| `/super-admin/overview` | Platform-wide KPI stats |
| `/super-admin/agencies` | All agencies list |
| `/super-admin/agencies/:id` | Agency detail (plan, quota, credits, members) |
| `/super-admin/plans` | Subscription plan management |
| `/super-admin/masking` | Field masking rules |
| `/super-admin/marketplace` | Marketplace economy config |

### Theme System
- **ThemeService** — two themes: `light` / `dark`, stored in `localStorage`, applied via `[data-theme]` attribute on `<html>`.
- **CSS variables** — defined in `src/app/core/styles/variables.css` under `:root[data-theme="light"]` and `:root[data-theme="dark"]`.
- **Rule:** All component styles use ONLY `var(--*)` custom properties. Never hardcode colors.
- **Key tokens:** `--primary-color`, `--secondary-color`, `--bg-primary/secondary/tertiary`, `--text-primary/secondary/tertiary`, `--border-color`, `--card-bg`, `--success/warning/error/info-color`, `--success/error-light/dark`, `--shadow-sm/md/lg`.

### Branding Token (Logo Mark)
The same gradient logo mark appears in three places:
- `PublicHeaderComponent` — gradient bolt icon + "EliteLeads" wordmark
- `LayoutComponent` sidebar — same icon, collapses to icon-only
- `SuperAdminLayoutComponent` sidebar — same icon + "SUPER ADMIN" label
- Auth pages (Login/Register) — logo on the brand panel

```html
<!-- Standard logo mark -->
<span class="logo-icon"><i class="pi pi-bolt"></i></span>  <!-- bg: linear-gradient(135deg, #3b82f6, #8b5cf6) -->
<span class="logo-text">EliteLeads</span>
```

### Angular Patterns
- All components are **standalone** (`standalone: true`, no NgModule)
- Lazy loading via `loadComponent()` and `loadChildren()` in routes
- Services injected via constructor; no NgRx — state via `BehaviorSubject` + `Observable`
- PrimeNG component imports per-component (not global)
- `takeUntil(destroy$)` pattern for subscriptions in long-lived components

---

## 7. User Management — Agency Scoping

**How it works:**
- `AgencyId` is embedded in the JWT as a custom claim.
- `UsersController.GetAll` reads this claim:
  - `Admin` role → always passes `agencyId` from JWT to `UserService` (sees only own agency users)
  - `SuperAdmin` role → passes optional `?agencyId=` query param (can see all or filter)
- `CreateUserAsync` sets `user.AgencyId = dto.AgencyId` (Admin's is forced server-side; SuperAdmin specifies it).
- Frontend `UserListComponent` detects `isSuperAdmin` via `AuthService.getCurrentUser()`, shows Agency column + filter dropdown when true.

---

## 8. Data Integration Architecture (Phase F + G)

### Inbound (Phase G)
- External systems POST leads to `/api/inbound/leads` with `X-Api-Key` header.
- `ApiKeyRateLimitingMiddleware` enforces per-key rate limits.
- `SourceDetectionService` applies `SourceDetectionRule` patterns to classify the lead source.
- `DuplicateDetectionService` checks email/phone against existing leads in the agency.
- `LeadTaggingService` auto-tags based on source and rules.
- `WebhookEventService` fires `LeadAcquired` webhook events and queues retries in `WebhookEventQueue`.
- Hangfire recurring job processes pending webhook queue every 30 seconds.

### CSV Import (Phase F)
- Sync path: files < 1,000 rows → `ImportService.ImportCsvFromStreamAsync` → immediate result.
- Async path: files ≥ 1,000 rows → written to temp file → Hangfire job queued → `ImportJobService` polls status at `/api/import/jobs/:id`.
- Dedup runs via `DuplicateDetectionService` during preview and import.

### Source Mapping
- `SourceMapping` + `SourceDetectionRule` entities define field mapping and auto-detection rules.
- Rules support: contains, starts-with, ends-with, regex, equals operators on any lead field.
- Frontend: `SourceMappingComponent` at `/data/source-mapping`.

---

## 9. Patterns & Conventions

### Backend
```csharp
// Always return ApiResponse<T> from services
return ApiResponse<MyDto>.Ok(data, "Optional message");
return ApiResponse<MyDto>.Fail("Error description");

// Controllers are thin — delegate immediately
var result = await _service.DoThingAsync(dto);
if (!result.Success) return BadRequest(result);
return Ok(result);

// EF read queries — always AsNoTracking
var items = await _context.Things.AsNoTracking().Where(...).ToListAsync();

// Never expose entities — always map to DTOs
private static ThingDto MapToDto(Thing entity) { ... }
```

### Frontend
```typescript
// Always use CSS variables
color: var(--text-primary);         // ✅
color: #1f2937;                     // ❌

// Status badges pattern
<span class="status-badge" [class.active]="isActive" [class.inactive]="!isActive">
// .active { background: var(--success-light); color: var(--success-dark); }
// .inactive { background: var(--error-light); color: var(--error-dark); }

// Page header pattern (admin/super-admin sections)
<div class="page-header">
  <h2>Page Title</h2>
  <p-button ... />
</div>

// Unsubscribe pattern
private destroy$ = new Subject<void>();
ngOnDestroy() { this.destroy$.next(); this.destroy$.complete(); }
obs$.pipe(takeUntil(this.destroy$)).subscribe(...);
```

### Routing Data
```typescript
data: { roles: ['Admin', 'Sales Manager'], breadcrumbs: [{ label: 'Section' }] }
```
- `roles` — enforced by `roleGuard` (SuperAdmin bypasses)
- `breadcrumbs` — consumed by `BreadcrumbComponent`

---

## 10. Known Issues & Tech Debt

| Area | Issue |
|---|---|
| `EliteLeads.Web` | Legacy MVC project still in solution — not the active API, not maintained |
| `ApplicationRole.Permissions` | String field, never populated. Menu-based access control is the actual system. |
| `Menu.Permissions` | Same — exists in schema, not used. |
| `UserPermission` / `RolePermission` | Tables exist, not surfaced in UI. Potential future granular permission layer. |
| `UserRole` (custom entity) | Duplicates Identity `IdentityUserRole<long>`. `AssignedBy` field is tracking noise. |
| `ImportLog` vs `ImportJob` | Two separate audit tables for imports. `ImportLog` for sync, `ImportJob` for async. Some overlap. |
| `ApiConnector` / `FetchLog` / `FetchRateLimitConfig` | Entities in domain, not fully wired into application layer. |

---

## 11. Pending Features (Coming Soon screens)

| Route | Screen | Notes |
|---|---|---|
| `/admin/audit` | System Audit Trail | Frontend only; needs backend audit log service |
| `/agencies/commissions` | Commission Manager | New feature — no backend entities yet |
| `/agencies/payouts` | Payout Records | New feature — no backend entities yet |
| `/inventory/map` | Interactive Map | Frontend visualization of geo-tagged leads |

---

## 12. Testing

**Location:** `EliteLeads.Tests/` (xUnit, 93 tests)

| Test file | Covers |
|---|---|
| `ApiKeyAuditServiceTests` | API key audit logging |
| `DuplicateDetectionServiceTests` | Email/phone duplicate matching |
| `ImportJobServiceTests` | Async import job lifecycle |
| `SourceDetectionServiceTests` | Rule-based source detection |
| `WebhookEventServiceTests` | Webhook delivery and retry logic |
| `WebhookSignatureServiceTests` | HMAC signature generation/verification |

**Run:** `dotnet test EliteLeads.Tests/EliteLeads.Tests.csproj`

---

## 13. Build & Run

```bash
# Backend
dotnet run --project EliteLeads.API

# Add EF migration
dotnet ef migrations add <Name> --project EliteLeads.Infrastructure --startup-project EliteLeads.API

# Apply migrations
dotnet ef database update --project EliteLeads.Infrastructure --startup-project EliteLeads.API

# Frontend
cd frontend/eliteleads-ui
npm install
ng serve                          # dev server at localhost:4200
npm run build -- --configuration=development  # dev build check
```

---

## 14. Environment Config

- Backend config: `EliteLeads.API/appsettings.json` → `JwtSettings`, `ConnectionStrings:DefaultConnection`, `Encryption:CredentialEncryptionKey`
- Frontend environment: `src/environments/environment.ts` → `apiUrl`
- CORS: `AllowAngularDev` policy allows `http://localhost:4200`
- Hangfire dashboard at `/hangfire` (localhost-only in dev)

---

## 15. What to Do Before Adding a New Feature

1. **Check this doc** — is there an existing entity, endpoint, or service that covers it?
2. **Check Pending** (Section 11) — is it already known Coming Soon?
3. **Follow layer rules:** Domain entity → Application service + DTO + Interface → API controller → Angular service → Angular component
4. **Use existing patterns:** `ApiResponse<T>`, `AsNoTracking()`, `var(--*)` CSS tokens, standalone components
5. **Add the route** with `roles` and `breadcrumbs` data
6. **Test locally** with `ng build` + `dotnet build` before committing
