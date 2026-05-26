# Phase G — Bug Fix & Polish Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix 6 confirmed bugs (toast loops, plan-gated screens, missing menu item, eager activity load) and add campaign + agency seed data so every admin screen loads cleanly.

**Architecture:** Three layers touched — Angular template/TS (bugs 1–2 frontend), .NET service layer (bug 2 backend), and `SeedData.cs` (bugs 3–6 data). Each task is isolated and independently committable. No DB migrations are needed — only data seeding changes.

**Tech Stack:** Angular 19 (PrimeNG p-table), .NET 10 ASP.NET Core, Entity Framework Core, C# 12, SQL Server

---

## File Map

| File | Change |
|------|--------|
| `frontend/.../task-scheduler/task-scheduler.component.html` | Replace `@if/@else` with `[hidden]`; skeleton stays as `@if` |
| `frontend/.../task-scheduler/task-scheduler.component.ts` | Remove `this.loadTasks(1)` from `ngOnInit` |
| `frontend/.../lead-detail/lead-detail.component.ts` | Remove `this.loadActivities()` from `ngOnInit` |
| `EliteLeads.Application/Services/LeadWorkflowService.cs` | Remove `CheckFeatureAsync(ActivityLog)` from `GetActivitiesAsync` |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Add `SeedDefaultAgencyAsync`, fix `EnsureLeadInboxMenuAsync`, add `SeedCampaignsAsync`, update `EnsureSeedDataAsync` call order |

---

### Task 1: Fix Task Scheduler — keep table in DOM with `[hidden]`

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.html:43-128`

**Root cause:** PrimeNG's `[lazy]="true"` table fires `(onLazyLoad)` every time the element is mounted. The `@if (loading) { skeleton } @else { <p-table> }` pattern unmounts the table when `loading` is `true`. On API failure, `loading` flips `false` → table mounts → `onLazyLoad` fires → request → failure → `loading` flips `true` → table unmounts → repeat. Result: infinite toast loop.

- [ ] **Step 1: Replace `@if/@else` with `[hidden]` in task-scheduler template**

Replace lines 43–128 (the `@if (loading)` / `@else` block containing the skeletons and table):

```html
    <div class="app-card-body--flush">
      @if (loading && tasks.length === 0) {
        @for (_ of [1, 2, 3, 4, 5]; track _) {
          <p-skeleton height="2.5rem" styleClass="mb-2" />
        }
      }

      <div [hidden]="loading && tasks.length === 0">
        <div class="table-responsive">
          <p-table
            [value]="tasks"
            [paginator]="true"
            [rows]="pageSize"
            [totalRecords]="totalRecords"
            [lazy]="true"
            (onLazyLoad)="onPageChange($event)"
            [rowHover]="true"
            styleClass="p-datatable-sm p-datatable-striped"
          >
            <ng-template #header>
              <tr>
                <th>Title</th>
                <th>Lead</th>
                <th style="width:9rem">Priority</th>
                <th style="width:11rem">Due Date</th>
                <th style="width:9rem">Status</th>
                <th>Assigned To</th>
                <th style="width:8rem">Actions</th>
              </tr>
            </ng-template>
            <ng-template #body let-task>
              <tr>
                <td class="font-medium">{{ task.title }}</td>
                <td>
                  <span
                    class="text-primary cursor-pointer hover:underline"
                    (click)="viewLead(task.acquiredLeadId)"
                  >
                    {{ getLeadName(task) }}
                  </span>
                </td>
                <td>
                  <p-tag
                    [value]="task.priority"
                    [severity]="getPrioritySeverity(task.priority)"
                  />
                </td>
                <td>{{ task.dueDate | date:'mediumDate' }}</td>
                <td>
                  <p-tag
                    [value]="task.status"
                    [severity]="getStatusSeverity(task.status)"
                  />
                </td>
                <td>{{ task.assignedToName || '—' }}</td>
                <td>
                  @if (task.status !== 'Done') {
                    <p-button
                      icon="pi pi-check"
                      [rounded]="true"
                      [text]="true"
                      severity="success"
                      pTooltip="Mark Complete"
                      (onClick)="completeTask(task)"
                    />
                  }
                  <p-button
                    icon="pi pi-pencil"
                    [rounded]="true"
                    [text]="true"
                    severity="info"
                    pTooltip="Edit"
                    (onClick)="openEdit(task)"
                  />
                </td>
              </tr>
            </ng-template>
            <ng-template #emptymessage>
              <tr>
                <td colspan="7" class="text-center py-8 text-color-secondary">
                  No tasks found.
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>
      </div>
    </div>
```

- [ ] **Step 2: Commit the template fix**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.html
git commit -m "fix: keep task-scheduler table in DOM to stop onLazyLoad infinite loop"
```

---

### Task 2: Fix Task Scheduler — remove `loadTasks(1)` from `ngOnInit`

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.ts:97-100`

**Root cause:** `ngOnInit` calls `this.loadTasks(1)` manually AND the table's `(onLazyLoad)` fires on first mount (now that the table is always in the DOM). This causes a double API call on startup.

- [ ] **Step 1: Remove `this.loadTasks(1)` from `ngOnInit`**

Change lines 97–100 from:

```typescript
  ngOnInit(): void {
    this.loadTasks(1);
    this.loadUsers();
  }
```

To:

```typescript
  ngOnInit(): void {
    this.loadUsers();
  }
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.ts
git commit -m "fix: remove manual loadTasks from ngOnInit — onLazyLoad handles initial fetch"
```

---

### Task 3: Fix Lead Detail — remove `loadActivities()` from `ngOnInit`

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts:116-122`

**Root cause:** `ngOnInit` calls `this.loadActivities()` immediately on page load. The `onTabChange` handler at tab index 2 already lazy-loads activities when the user clicks the Activity tab. The eager call in `ngOnInit` fires before the user requests it, hits the backend's plan gate (or returns empty for unrelated reasons), and shows a "Failed to load activities" toast on every page load.

- [ ] **Step 1: Remove `this.loadActivities()` from `ngOnInit`**

Change lines 116–122 from:

```typescript
  ngOnInit(): void {
    this.acquisitionId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadLead();
    this.loadStages();
    this.loadUsers();
    this.loadActivities();
  }
```

To:

```typescript
  ngOnInit(): void {
    this.acquisitionId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadLead();
    this.loadStages();
    this.loadUsers();
  }
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts
git commit -m "fix: remove eager loadActivities from ngOnInit — lazy-loaded via tab click"
```

---

### Task 4: Remove ActivityLog plan gate from `GetActivitiesAsync`

**Files:**
- Modify: `EliteLeads.Application/Services/LeadWorkflowService.cs:212-216`

**Root cause:** `GetActivitiesAsync` begins with `await _enforcement.CheckFeatureAsync(userId, PlanFeature.ActivityLog)`. The Free plan has `CanUseActivityLog = false`, so any user without a Pro/Team plan receives a `FeatureNotAvailableException`, which the global exception middleware converts to an API error response. Activity log is core CRM functionality (viewing interaction history is as basic as viewing the lead itself) and should not be plan-gated.

- [ ] **Step 1: Remove the plan check**

In `LeadWorkflowService.cs`, change lines 212–216 from:

```csharp
    public async Task<ApiResponse<List<ActivityResponseDto>>> GetActivitiesAsync(
        long acquisitionId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.ActivityLog);

        var acquisition = await _context.LeadAcquisitions
```

To:

```csharp
    public async Task<ApiResponse<List<ActivityResponseDto>>> GetActivitiesAsync(
        long acquisitionId, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
```

- [ ] **Step 2: Build the backend to verify no compile errors**

```bash
dotnet build EliteLeads.API
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.Application/Services/LeadWorkflowService.cs
git commit -m "fix: remove ActivityLog plan gate — activity history is core CRM, not premium"
```

---

### Task 5: Seed default agency and assign Pro plan to seed users

**Files:**
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs`

**Root cause:** `PlanResolverService.ResolveAsync` returns `null` when neither the user nor their agency has a `SubscriptionPlanId`. When the plan is `null`, `PlanEnforcementService.CheckFeatureAsync` throws `FeatureNotAvailableException("None")`, which the middleware maps to an API error. All seed users have `AgencyId = null` and `SubscriptionPlanId = null`. In addition, `CampaignService.GetCampaignsAsync` returns a hard failure — `"Campaigns require an agency account."` — whenever `user.AgencyId == null`.

**Fix:** Add `SeedDefaultAgencyAsync` after user seeding. It creates a "EliteLeads Demo Agency" with the Pro plan, sets `OwnerUserId` to the admin user's ID, and assigns all four seed users' `AgencyId` to the new agency. The Pro plan (`CanAccessMarketplace = true`, `CanUsePipeline = true`, `CanUseActivityLog = true`) resolves bugs 3–5.

- [ ] **Step 1: Add `SeedDefaultAgencyAsync` to `SeedData.cs`**

Add this method before the closing `}` of the `SeedData` class (after `EnsureLeadInboxMenuAsync`):

```csharp
    private static async Task SeedDefaultAgencyAsync(EliteLeadsDbContext context)
    {
        // Already seeded if admin user has an AgencyId
        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin == null || admin.AgencyId != null) return;

        var proPlan = await context.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.PlanName == "Pro");
        if (proPlan == null) return;

        var agency = new Agency
        {
            AgencyName        = "EliteLeads Demo Agency",
            OwnerUserId       = admin.Id,
            SubscriptionPlanId = proPlan.PlanId,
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
```

- [ ] **Step 2: Call `SeedDefaultAgencyAsync` from `EnsureSeedDataAsync`**

At the bottom of `EnsureSeedDataAsync`, after `await EnsureSuperAdminAsync(userManager, roleManager);`, add:

```csharp
        await SeedDefaultAgencyAsync(context);
```

The bottom of `EnsureSeedDataAsync` should look like:

```csharp
        // Seed role-permission assignments
        await SeedRolePermissionsAsync(context, roleManager);

        // Ensure SuperAdmin role and user exist independently (idempotent, never wipes existing data)
        await EnsureSuperAdminAsync(userManager, roleManager);

        await SeedDefaultAgencyAsync(context);
    }
```

- [ ] **Step 3: Build to verify no compile errors**

```bash
dotnet build EliteLeads.Infrastructure
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "fix: seed default agency with Pro plan and assign all seed users to it"
```

---

### Task 6: Fix `EnsureLeadInboxMenuAsync` — assign menu to Admin role

**Files:**
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs`

**Root cause:** `EnsureLeadInboxMenuAsync` creates the `Lead Inbox` menu record (`/leads/inbox`) but never inserts a `RoleMenu` entry. `SeedRoleMenusAsync` uses an idempotency guard (`if (await context.RoleMenus.AnyAsync()) return;`) that prevents it from running a second time, so the Lead Inbox menu record is never included in any role's sidebar. The method must be updated to also add the Admin RoleMenu entry idempotently. The pattern is identical to `EnsureAgencyDashboardMenuAsync`.

- [ ] **Step 1: Update `EnsureLeadInboxMenuAsync` signature and body**

Replace the entire `EnsureLeadInboxMenuAsync` method:

```csharp
    private static async Task EnsureLeadInboxMenuAsync(EliteLeadsDbContext context)
    {
        if (await context.Menus.AnyAsync(m => m.MenuPath == "/leads/inbox"))
            return;

        var parent = await context.Menus.FirstOrDefaultAsync(m => m.MenuName == "Lead Center");
        if (parent == null) return;

        context.Menus.Add(new Menu
        {
            MenuName     = "Lead Inbox",
            MenuPath     = "/leads/inbox",
            ParentMenuId = parent.MenuId,
            DisplayOrder = 0,
            Icon         = "pi pi-inbox"
        });
        await context.SaveChangesAsync();
    }
```

With this idempotent version that also handles the RoleMenu assignment:

```csharp
    private static async Task EnsureLeadInboxMenuAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        // Step 1: ensure the menu record exists
        var menu = await context.Menus.FirstOrDefaultAsync(m => m.MenuPath == "/leads/inbox");
        if (menu == null)
        {
            var parent = await context.Menus
                .FirstOrDefaultAsync(m => m.MenuName == "Lead Center");
            if (parent == null) return;

            menu = new Menu
            {
                MenuName     = "Lead Inbox",
                MenuPath     = "/leads/inbox",
                ParentMenuId = parent.MenuId,
                DisplayOrder = 0,
                Icon         = "pi pi-inbox"
            };
            context.Menus.Add(menu);
            await context.SaveChangesAsync();
        }

        // Step 2: ensure Admin role has this menu (idempotent)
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
```

- [ ] **Step 2: Update the call site in `EnsureSeedDataAsync`**

Change line 23 from:

```csharp
        await EnsureLeadInboxMenuAsync(context);
```

To:

```csharp
        await EnsureLeadInboxMenuAsync(context, roleManager);
```

> **Note:** `roleManager` is already in scope at the top of `EnsureSeedDataAsync` — no additional resolution needed.

- [ ] **Step 3: Build to verify no compile errors**

```bash
dotnet build EliteLeads.Infrastructure
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "fix: EnsureLeadInboxMenuAsync now assigns Lead Inbox menu to Admin role"
```

---

### Task 7: Add campaign seed data

**Files:**
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs`

**Root cause:** No campaigns exist in the database. `/leads/campaigns/:id` always errors, and the campaign workflow is untestable. Campaigns require `AgencyId` (resolved by Task 5 — `SeedDefaultAgencyAsync` must run before this task).

- [ ] **Step 1: Add `SeedCampaignsAsync` method**

Add this method after `SeedDefaultAgencyAsync` in `SeedData.cs`:

```csharp
    private static async Task SeedCampaignsAsync(EliteLeadsDbContext context)
    {
        if (await context.Campaigns.AnyAsync()) return;

        var admin = await context.Users
            .FirstOrDefaultAsync(u => u.Email == "admin@example.com");
        if (admin?.AgencyId == null) return;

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
```

- [ ] **Step 2: Call `SeedCampaignsAsync` from `EnsureSeedDataAsync`**

After `await SeedDefaultAgencyAsync(context);`, add:

```csharp
        await SeedCampaignsAsync(context);
```

The bottom of `EnsureSeedDataAsync` should now look like:

```csharp
        await SeedRolePermissionsAsync(context, roleManager);
        await EnsureSuperAdminAsync(userManager, roleManager);
        await SeedDefaultAgencyAsync(context);
        await SeedCampaignsAsync(context);
    }
```

- [ ] **Step 3: Build to verify no compile errors**

```bash
dotnet build EliteLeads.Infrastructure
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "feat: seed 3 campaigns (Q2 Enterprise, SMB Re-engagement, Tech Sector Push)"
```

---

### Task 8: Verify — run full audit and check all 7 criteria

**Prerequisites:** Backend running (`dotnet run --project EliteLeads.API`), Angular dev server running (`ng serve`), DB seed executed (backend re-runs `EnsureSeedDataAsync` on startup automatically).

- [ ] **Step 1: Restart the backend so new seed methods run**

```bash
# Stop existing backend process, then:
dotnet run --project EliteLeads.API
```

Watch the startup logs — seed methods run at app start. No errors should appear.

- [ ] **Step 2: Run the full audit script**

```bash
cd scripts
node full-audit.js
```

Expected console output: all screenshots captured with `✓`, no `✗`.

- [ ] **Step 3: Inspect the 7 verification screenshots**

Open `scripts/screenshots/audit/` and confirm:

| Screenshot | Pass criteria |
|---|---|
| `admin--leads-tasks.png` | Table renders (or empty state). Zero error toasts visible. |
| `admin--leads-detail.png` | Lead detail loads. No "Failed to load activities" toast. |
| `admin--inventory-listings.png` | Listings load or show empty state. No error toast. |
| `admin--data-api-config.png` | Page loads. No error toasts. |
| `admin--data-webhooks.png` | Page loads. No error toasts. |
| `admin--leads-campaigns.png` | 3 campaigns listed (Q2 Enterprise Outreach, SMB Re-engagement, Tech Sector Push). |
| `admin--leads-campaign-detail.png` (`workflow--02-campaign-detail-overview.png`) | Campaign detail loads without error. |

- [ ] **Step 4: Confirm Lead Inbox appears in Admin sidebar**

In any admin screenshot, the left sidebar should show "Lead Inbox" under the Lead Center group.

- [ ] **Step 5: Commit verification notes (optional)**

```bash
git commit --allow-empty -m "chore: Phase G verification passed — all 7 audit criteria confirmed"
```

---

## Quick Reference: changed lines per file

| File | Lines changed |
|------|--------------|
| `task-scheduler.component.html` | 43–128 (replace `@if/@else` block) |
| `task-scheduler.component.ts` | 98 (remove `this.loadTasks(1)`) |
| `lead-detail.component.ts` | 121 (remove `this.loadActivities()`) |
| `LeadWorkflowService.cs` | 215 (remove `await _enforcement.CheckFeatureAsync(userId, PlanFeature.ActivityLog);`) |
| `SeedData.cs` | Line 23 (fix call site), lines 677–694 (replace method body + signature), append `SeedDefaultAgencyAsync` + `SeedCampaignsAsync` methods, update `EnsureSeedDataAsync` footer |
