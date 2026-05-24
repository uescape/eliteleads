# Phase G — Bug Fix & Polish Design

**Date:** 2026-05-24  
**Status:** Approved  
**Scope:** Fix 6 confirmed bugs across frontend and backend, upgrade admin agency seed plan, add campaign seed data.

---

## Overview

The comprehensive audit of all role screens (Phases A–F) revealed 6 bugs and one data gap that prevent key workflows from functioning. Phase G resolves all of them in a single branch before any new feature work begins.

### Bug inventory

| # | Screen | Symptom | Root Cause |
|---|--------|---------|-----------|
| 1 | Task Scheduler (`/leads/tasks`) | 8+ stacked "Failed to load tasks" error toasts, infinite loop | PrimeNG lazy table mounts/unmounts on `loading` toggle, firing `onLazyLoad` each cycle |
| 2 | Lead Detail (`/leads/leads/:id`) | "Failed to load activities" toast on every page load | `loadActivities()` called eagerly in `ngOnInit`; backend gates on `PlanFeature.ActivityLog` (disabled on Free plan) |
| 3 | Live Listings (`/inventory/listings`) | "Failed to load listings" toast | Backend `GetListingsAsync` gates on `PlanFeature.Marketplace`; admin agency is on Free plan |
| 4 | API Configuration (`/data/api-config`) | "Failed to load credentials" + "Failed to load API keys" toasts | Admin agency Free plan blocks Data Integration endpoints |
| 5 | Webhook Monitor (`/data/webhooks`) | "Failed to load webhooks" + "Failed to load logs" toasts | Same plan enforcement as Bug 4 |
| 6 | Lead Inbox sidebar item | Menu item never appears for any role | `EnsureLeadInboxMenuAsync` creates the menu record but `SeedRoleMenusAsync` never assigns it to a role |

### Data gap

- No campaigns exist in the database, making `/leads/campaigns/:id` always error and the campaign workflow untestable.

---

## Design

### Fix 1 — Task Scheduler infinite toast loop

**File:** `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.html`

**Root cause:** The template wraps the `p-table` in `@if (loading)` / `@else`. PrimeNG's `[lazy]="true"` table fires `(onLazyLoad)` every time the element mounts. When the API fails, `loading` flips `false` → table mounts → `onLazyLoad` fires → `loadTasks()` → `loading` flips `true` → table unmounts → API fails → table remounts → infinite loop, one toast per cycle.

**Fix:** Keep the table permanently in the DOM using `[hidden]` instead of `@if/@else`. Show skeletons only when `loading && tasks.length === 0`. Remove the manual `this.loadTasks(1)` call from `ngOnInit` — let `onLazyLoad` handle the initial load.

```html
<!-- Skeleton: only on first load before any data -->
@if (loading && tasks.length === 0) {
  @for (_ of [1, 2, 3, 4, 5]; track _) {
    <p-skeleton height="2.5rem" styleClass="mb-2" />
  }
}

<!-- Table always in DOM to prevent onLazyLoad re-fire loop -->
<div [hidden]="loading && tasks.length === 0">
  <p-table
    [value]="tasks"
    [paginator]="true"
    [rows]="pageSize"
    [totalRecords]="totalRecords"
    [lazy]="true"
    (onLazyLoad)="onPageChange($event)"
    ...
  >
```

**TypeScript change:** Remove `this.loadTasks(1)` from `ngOnInit`. The table's `onLazyLoad` fires on first mount and handles the initial fetch.

---

### Fix 2 — Lead Detail eager activity load + plan gate

**Files:**
- `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts`
- `EliteLeads.Application/Services/LeadWorkflowService.cs`

**Root cause (frontend):** `loadActivities()` is called in `ngOnInit`, firing a backend request immediately on page load. Activities are already lazy-loaded correctly in `onTabChange` (tab index 2), making the `ngOnInit` call redundant and the source of the error toast.

**Root cause (backend):** `GetActivitiesAsync` calls `await _enforcement.CheckFeatureAsync(userId, PlanFeature.ActivityLog)`. The admin agency is on the Free plan (`CanUseActivityLog = false`), so this check rejects the call and the API returns a failure response.

**Frontend fix:** Remove `this.loadActivities()` from `ngOnInit`. The existing `onTabChange` logic handles lazy loading when the user navigates to the Activity tab.

```typescript
ngOnInit(): void {
  this.acquisitionId = Number(this.route.snapshot.paramMap.get('id'));
  this.loadLead();
  this.loadStages();
  this.loadUsers();
  // loadActivities removed — lazy-loaded via onTabChange (tab index 2)
}
```

**Backend fix:** Remove the plan feature check from `GetActivitiesAsync`. Activity log access is core CRM functionality and should not be plan-gated. Viewing a lead's interaction history is as fundamental as viewing the lead itself.

```csharp
// Remove this line from GetActivitiesAsync:
await _enforcement.CheckFeatureAsync(userId, PlanFeature.ActivityLog);
```

---

### Fix 3–5 — Plan enforcement: assign Pro plan to seed users

**File:** `EliteLeads.Infrastructure/Data/SeedData.cs`

**Root cause:** Bugs 3, 4, and 5 all stem from the same source. `PlanEnforcementService.CheckFeatureAsync` calls `PlanResolverService.ResolveAsync` which returns `null` when neither the user nor their agency has a `SubscriptionPlanId` set. When the plan is `null`, `CheckFeatureAsync` throws `FeatureNotAvailableException("None")`, which the global middleware converts to an error response. No `SubscriptionPlanId` is currently assigned to any seed user in `SeedData.cs`.

**Fix:** Add a `SeedUserPlansAsync` method (called after `SeedSubscriptionPlansAsync` and user creation). It queries the Pro plan's ID then sets `SubscriptionPlanId` on all four seed users (admin, manager1, rep1, rep2) using a direct `context.SaveChangesAsync`. Guarded by checking if the admin user already has a plan assigned.

```csharp
// pseudocode — implementer fills in real EF calls
var proPlan = await context.SubscriptionPlans.FirstAsync(p => p.PlanName == "Pro");
var seedEmails = new[] { "admin@example.com", "manager1@example.com",
                          "rep1@example.com", "rep2@example.com" };
var users = await context.Users
    .Where(u => seedEmails.Contains(u.Email) && u.SubscriptionPlanId == null)
    .ToListAsync();
foreach (var user in users) user.SubscriptionPlanId = proPlan.PlanId;
await context.SaveChangesAsync();
```

This single change resolves:
- Live Listings (Marketplace plan gate)
- API Configuration — API Keys and Credentials (Data Integration plan gate)
- Webhook Monitor — Webhooks and Logs (Data Integration plan gate)

---

### Fix 6 — Lead Inbox menu assignment

**File:** `EliteLeads.Infrastructure/Data/SeedData.cs` — `SeedRoleMenusAsync`

**Root cause:** `EnsureLeadInboxMenuAsync` creates the `Lead Inbox` menu record at `/leads/inbox` but the role-menu assignment step in `SeedRoleMenusAsync` never references it. No role can see the item in the sidebar.

**Fix:** Add `"Lead Inbox"` to the Admin role's menu list in `SeedRoleMenusAsync`. Sales Manager does not need it — they already have `Unassigned Pool` which serves the same workflow for managers.

---

### Data gap — Campaign seed data

**File:** `EliteLeads.Infrastructure/Data/SeedData.cs` — new `SeedCampaignsAsync` method

Add a `SeedCampaignsAsync` method that inserts 3 campaigns owned by the admin agency, guarded by `AnyAsync` for idempotency. Call it from the main `SeedAsync` entry point.

| Name | Status | Start Date | End Date |
|------|--------|-----------|---------|
| Q2 Enterprise Outreach | Active | 2026-04-01 | 2026-06-30 |
| SMB Re-engagement | Active | 2026-05-01 | 2026-07-31 |
| Tech Sector Push | Draft | 2026-06-01 | 2026-08-31 |

No leads are pre-attached to campaigns. The campaign detail's Leads tab will show the add-leads flow, which is more useful for testing than a pre-populated list.

---

## Files changed

| File | Change |
|------|--------|
| `task-scheduler.component.html` | Replace `@if/@else` with `[hidden]`; keep table in DOM |
| `task-scheduler.component.ts` | Remove `loadTasks(1)` from `ngOnInit` |
| `lead-detail.component.ts` | Remove `loadActivities()` from `ngOnInit` |
| `LeadWorkflowService.cs` | Remove `CheckFeatureAsync(ActivityLog)` from `GetActivitiesAsync` |
| `SeedData.cs` | Upgrade admin agency to Pro plan; add `"Lead Inbox"` to Admin menus; add `SeedCampaignsAsync` |

---

## Verification

After implementation, run the full-audit Playwright script (`scripts/full-audit.js`) and confirm:

- `admin--leads-tasks.png` — single load, no toast flood, table renders or shows empty state
- `admin--leads-detail.png` — no "Failed to load activities" toast on page load; Activity tab loads on click
- `admin--inventory-listings.png` — listings load (or show empty state without error toast)
- `admin--data-api-config.png` — no error toasts
- `admin--data-webhooks.png` — no error toasts
- Lead Inbox appears in Admin sidebar
- `admin--leads-campaigns.png` — 3 campaigns listed; campaign detail loads without error
