# Campaigns & Task Scheduler — Design Spec

**Date:** 2026-04-11
**Status:** Approved
**Scope:** Phase B — Campaigns Management + Task Scheduler under Lead Center

---

## Goal

Add Campaigns Management and implement the Task Scheduler inside the Lead Center feature area. The `CampaignsController` backend is already complete. The only backend addition needed is one new endpoint for cross-lead task aggregation.

---

## Screens

| Route | Component | Replaces |
|-------|-----------|----------|
| `/leads/campaigns` | `CampaignListComponent` | New route |
| `/leads/campaigns/:id` | `CampaignDetailComponent` | New route |
| `/leads/tasks` | `TaskSchedulerComponent` | ComingSoon |

---

## Architecture

### Backend change — 1 new endpoint

The Task Scheduler requires a cross-lead task query that does not exist yet.

| File | Change |
|------|--------|
| `EliteLeads.Application/Interfaces/ILeadWorkflowService.cs` | Add `GetAllTasksAsync(long userId, int page, int pageSize, string? status, string? priority)` |
| `EliteLeads.Application/Services/LeadWorkflowService.cs` | Implement: query tasks by agencyId with optional status/priority filters, return `PagedResult<TaskResponseDto>` |
| `EliteLeads.API/Controllers/WorkflowController.cs` | Add `GET /api/workflow/tasks?page&pageSize&status&priority` |

Returns `PagedResult<TaskResponseDto>` — same DTO already defined, no schema changes.

### New frontend files

| File | Responsibility |
|------|----------------|
| `core/models/campaign.model.ts` | TypeScript interfaces mirroring `CampaignDto.cs` |
| `core/services/campaign.service.ts` | All CampaignsController API calls (8 methods) |
| `features/lead-center/components/campaign-list/campaign-list.component.ts/html/scss` | Campaign table + create/edit/delete |
| `features/lead-center/components/campaign-detail/campaign-detail.component.ts/html/scss` | Tabbed: Overview + Leads |
| `features/lead-center/components/task-scheduler/task-scheduler.component.ts/html/scss` | Cross-lead task table with filters |

### Modified files

| File | Change |
|------|--------|
| `features/lead-center/lead-center.routes.ts` | Add `/campaigns`, `/campaigns/:id`; replace `/tasks` ComingSoon |
| `core/services/workflow.service.ts` | Add `getAllTasks(page, pageSize, status?, priority?)` method |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Add 3 menu items under Lead Center for Campaigns, Campaign Detail nav |

---

## TypeScript Models (`campaign.model.ts`)

```typescript
export interface CampaignResponseDto {
  campaignId: number;
  agencyId: number;
  name: string;
  description?: string;
  startDate?: string;
  endDate?: string;
  status: 'Draft' | 'Active' | 'Paused' | 'Completed';
  createdAt?: string;
  updatedAt?: string;
}

export interface CreateCampaignDto {
  name: string;
  description?: string;
  startDate?: string;
  endDate?: string;
}

export interface UpdateCampaignDto {
  name?: string;
  description?: string;
  startDate?: string;
  endDate?: string;
  status?: 'Draft' | 'Active' | 'Paused' | 'Completed';
}

export interface CampaignProgressDto {
  campaignId: number;
  campaignName: string;
  totalLeads: number;
  wonLeads: number;
  lostLeads: number;
  activeTasks: number;
  completedTasks: number;
}
```

---

## Service Methods

### `campaign.service.ts` — 8 methods

| Method | Endpoint |
|--------|----------|
| `getCampaigns(page, pageSize)` | `GET /api/campaigns` |
| `getCampaign(id)` | `GET /api/campaigns/:id` |
| `createCampaign(dto)` | `POST /api/campaigns` |
| `updateCampaign(id, dto)` | `PUT /api/campaigns/:id` |
| `deleteCampaign(id)` | `DELETE /api/campaigns/:id` |
| `addLead(campaignId, acquisitionId)` | `POST /api/campaigns/:id/leads/:acquisitionId` |
| `removeLead(campaignId, acquisitionId)` | `DELETE /api/campaigns/:id/leads/:acquisitionId` |
| `getProgress(id)` | `GET /api/campaigns/:id/progress` |

### Addition to `workflow.service.ts`

| Method | Endpoint |
|--------|----------|
| `getAllTasks(page, pageSize, status?, priority?)` | `GET /api/workflow/tasks` |

---

## Screen Specifications

### Screen 1 — Campaign List (`/leads/campaigns`)

**Layout:** `p-table` with toolbar above.

**Toolbar:** "New Campaign" button (top-right) → opens `p-dialog` create form.

**Columns:** Name, Status (`p-tag`), Start Date, End Date, Actions.

**Status tag severity:**
- Draft → `secondary`
- Active → `success`
- Paused → `warn`
- Completed → `info`

**Actions per row:**
- Edit ✏ → opens `p-dialog` pre-populated with campaign data, calls `updateCampaign()`
- Delete 🗑 → `p-confirmDialog`, calls `deleteCampaign()`, removes row on success

**Row click:** navigates to `/leads/campaigns/:id`.

**Create/Edit form fields:**
- Name (required, `p-inputtext`)
- Description (`p-textarea`)
- Start Date (`p-datepicker`)
- End Date (`p-datepicker`)
- Status (`p-select` — edit dialog only, not shown on create)

**Data:** `getCampaigns(page, 20)` on `ngOnInit`. Server-side pagination via `p-paginator`.

---

### Screen 2 — Campaign Detail (`/leads/campaigns/:id`)

**Layout:** Page header (campaign name + status `p-tag` + back button) + `p-tabs` with 2 tabs.

**Tab 1 — Overview:**
- 5 metric cards in a row (`p-card`): Total Leads, Won, Lost, Active Tasks, Completed Tasks — from `getProgress(id)`
- Info section below: description, start/end date (read-only), Status selector (`p-select`) — on change calls `updateCampaign({ status })`

**Tab 2 — Leads:**
- `p-table` of acquired leads where `lead.campaignId === campaign.campaignId`
- Data: `workflow.service.getAcquiredLeads(1, 500)` filtered client-side by `campaignId`
- Columns: Full Name, Pipeline Stage, Acquired Date, Actions
- Actions:
  - View → `router.navigate(['/leads/leads', lead.acquisitionId])`
  - Remove → calls `removeLead(campaignId, acquisitionId)`, removes row from list on success
- "Add Lead" button (toolbar) → `p-dialog` showing unassigned leads (`campaignId == null`), single select, calls `addLead()` on confirm

**Navigation:** Back button uses `Location.back()`.

---

### Screen 3 — Task Scheduler (`/leads/tasks`)

**Layout:** Filter toolbar + `p-table`.

**Filter toolbar (left side):**
- Status `p-select`: options — All, Pending, InProgress, Done
- Priority `p-select`: options — All, Low, Medium, High, Critical
- "Clear Filters" button

**Columns:** Title, Lead Name (clickable → `/leads/leads/:acquisitionId`), Priority (`p-tag`), Due Date, Status (`p-tag`), Assigned To, Actions.

**Priority tag severity:** Low=secondary, Medium=info, High=warn, Critical=danger

**Status tag severity:** Pending=secondary, InProgress=warn, Done=success

**Actions per row:**
- Complete ✓ → calls `PUT /api/workflow/tasks/:id/complete`, updates row status to Done (button hidden when status=Done)
- Edit ✏ → opens `p-dialog` with fields: title, description, due date, priority (`p-select`), status (`p-select`), assigned to (`p-select` from UserService)

**Pagination:** server-side — filter changes reset to page 1, call `getAllTasks(page, 20, status, priority)`.

**Data loading:** `ngOnInit` calls `getAllTasks(1, 20)` with no filters. Filter changes trigger reload.

---

## Backend — New Endpoint Detail

### `ILeadWorkflowService.cs`

```csharp
Task<ApiResponse<PagedResult<TaskResponseDto>>> GetAllTasksAsync(
    long userId, int page, int pageSize, string? status, string? priority);
```

### `LeadWorkflowService.cs` — implementation sketch

```csharp
public async Task<ApiResponse<PagedResult<TaskResponseDto>>> GetAllTasksAsync(
    long userId, int page, int pageSize, string? status, string? priority)
{
    var agencyId = await ResolveAgencyIdAsync(userId);
    var query = _db.LeadTasks
        .Include(t => t.AssignedTo)
        .Include(t => t.AcquiredLead).ThenInclude(al => al.Lead)
        .Where(t => t.AcquiredLead.AgencyId == agencyId && !t.IsDeleted);

    if (!string.IsNullOrEmpty(status))
        query = query.Where(t => t.Status == status);
    if (!string.IsNullOrEmpty(priority))
        query = query.Where(t => t.Priority == priority);

    var total = await query.CountAsync();
    var items = await query
        .OrderBy(t => t.DueDate)
        .Skip((page - 1) * pageSize).Take(pageSize)
        .Select(t => new TaskResponseDto { /* map fields */ })
        .ToListAsync();

    return ApiResponse<PagedResult<TaskResponseDto>>.Ok(new PagedResult<TaskResponseDto>(items, total, page, pageSize));
}
```

### `WorkflowController.cs`

```csharp
[HttpGet("tasks")]
public async Task<IActionResult> GetAllTasks(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] string? status = null,
    [FromQuery] string? priority = null)
{
    var result = await _workflow.GetAllTasksAsync(GetCurrentUserId(), page, pageSize, status, priority);
    return Ok(result);
}
```

---

## Menu Seed Data Changes

Add under Lead Center (after Task Scheduler, before Lost & Archived):

```csharp
new() { MenuName = "Campaigns",  MenuPath = "/leads/campaigns", ParentMenuId = Id("Lead Center"), DisplayOrder = 4, Icon = "pi pi-megaphone" },
```

Existing Task Scheduler entry stays at DisplayOrder=5 (or renumber to keep logical order).

Final Lead Center menu order:
1. Search
2. My Active Pipeline
3. Unassigned Pool
4. Campaigns ← new
5. Task Scheduler
6. Lost & Archived

---

## Error Handling

- All HTTP errors → `MessageService` toast (severity `error`)
- Loading states → `loading` boolean + `p-skeleton` on initial load
- Delete campaign → `p-confirmDialog` before call
- Add/remove lead → remove from list on success, toast on error
- Task complete → update row in-place, toast on error
- Campaign status change → revert on error

---

## PrimeNG Modules Used

| Module | Used in |
|--------|---------|
| `TableModule` | All three screens |
| `TagModule` | Status/priority badges |
| `DialogModule` | Create/edit campaign, add lead, edit task |
| `ConfirmDialogModule` | Delete campaign |
| `DatePickerModule` | Campaign start/end date |
| `SelectModule` | Status, priority, assigned-to dropdowns |
| `TabsModule` | Campaign Detail tabs |
| `CardModule` | Progress metric cards |
| `SkeletonModule` | Loading states |
| `ButtonModule` | Actions throughout |
| `ToastModule` | Error/success notifications |
| `TextareaModule` | Campaign description |
| `PaginatorModule` | Server-side pagination |

---

## Implementation Order

1. Backend — `GetAllTasksAsync` interface + implementation + controller endpoint
2. `campaign.model.ts` + `campaign.service.ts`
3. `workflow.service.ts` — add `getAllTasks()` method
4. Campaign List component
5. Campaign Detail component
6. Task Scheduler component
7. Route wiring + seed data menu items
