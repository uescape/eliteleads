# Lead Center Workflow — Design Spec

**Date:** 2026-04-10
**Status:** Approved
**Scope:** Frontend only — Angular `features/lead-center/`, `core/services/`, `core/models/`

---

## Goal

Complete the Lead Center feature area by building four missing screens that connect to the already-complete backend (WorkflowController). These are the highest-value user-facing screens in the SaaS platform — without them, the pipeline, task, and activity log backend built in Sub-project 3 has no UI.

---

## Screens

| Route | Component | Replaces |
|-------|-----------|----------|
| `/lead-center/leads/:id` | `LeadDetailComponent` | Not in routes yet |
| `/lead-center/pipeline` | `PipelineKanbanComponent` | ComingSoon |
| `/lead-center/unassigned` | `UnassignedPoolComponent` | ComingSoon |
| `/lead-center/archived` | `LostArchivedComponent` | ComingSoon |

The existing `/lead-center/tasks` (Task Scheduler) remains ComingSoon — deferred to a future phase.

---

## Architecture

### Approach

Feature-first vertical slices. Build one complete screen at a time:
1. Shared service + models (foundation for all screens)
2. Lead Detail (most complex — three tabs)
3. Pipeline Kanban (drag-and-drop)
4. Unassigned Pool (simple filtered list)
5. Lost & Archived (simple filtered list)

### No backend changes needed

All endpoints are implemented in `WorkflowController`:

| Endpoint | Used by |
|----------|---------|
| `GET /api/workflow/acquired-leads` | Pipeline Kanban, Unassigned Pool, Lost & Archived |
| `GET /api/workflow/acquired-leads/:id` | Lead Detail |
| `GET /api/workflow/pipeline-stages` | Pipeline Kanban, Lead Detail (stage selector) |
| `PUT /api/workflow/acquired-leads/:id/stage` | Pipeline Kanban (drop), Lead Detail (stage selector) |
| `GET /api/workflow/acquired-leads/:id/tasks` | Lead Detail — Tasks tab |
| `POST /api/workflow/acquired-leads/:id/tasks` | Lead Detail — create task |
| `PUT /api/workflow/tasks/:taskId` | Lead Detail — edit task |
| `PUT /api/workflow/tasks/:taskId/complete` | Lead Detail — complete task |
| `DELETE /api/workflow/tasks/:taskId` | Lead Detail — delete task |
| `GET /api/workflow/acquired-leads/:id/activities` | Lead Detail — Activity Log tab |

---

## New Files

### Shared layer (created once, used by all screens)

| File | Responsibility |
|------|----------------|
| `core/models/workflow.model.ts` | TypeScript interfaces mirroring `WorkflowDto.cs` |
| `core/services/workflow.service.ts` | All WorkflowController API calls |

### Components

| File | Responsibility |
|------|----------------|
| `features/lead-center/components/lead-detail/lead-detail.component.ts/html/scss` | Tabbed lead detail |
| `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.ts/html/scss` | Kanban board |
| `features/lead-center/components/unassigned-pool/unassigned-pool.component.ts/html/scss` | Filtered list — no stage |
| `features/lead-center/components/lost-archived/lost-archived.component.ts/html/scss` | Filtered list — won/lost |

### Modified files

| File | Change |
|------|--------|
| `core/models/workflow.model.ts` | New file |
| `core/services/workflow.service.ts` | New file |
| `features/lead-center/lead-center.routes.ts` | Replace ComingSoon for pipeline, unassigned, archived; add `leads/:id` route |
| `features/leads/components/lead-list/lead-list.component.html` | Add `[routerLink]` on lead rows to `/lead-center/leads/:acquisitionId` |

---

## TypeScript Models (`workflow.model.ts`)

```typescript
export interface AcquiredLeadResponseDto {
  acquisitionId: number;
  leadId?: number;
  firstName?: string;
  lastName?: string;
  email?: string;
  phone?: string;
  title?: string;
  ownerId: number;
  ownerName?: string;
  agencyId?: number;
  pipelineStageId?: number;
  pipelineStageName?: string;
  campaignId?: number;
  acquiredAt?: string;
}

export interface PipelineStageResponseDto {
  stageId: number;
  agencyId?: number;
  stageName: string;
  displayOrder: number;
  color?: string;
  isWon: boolean;
  isLost: boolean;
}

export interface TaskResponseDto {
  taskId: number;
  acquiredLeadId: number;
  agencyId?: number;
  campaignId?: number;
  assignedToUserId: number;
  assignedToName?: string;
  title: string;
  description?: string;
  dueDate?: string;
  priority: string;   // Low / Medium / High / Critical
  status: string;     // Pending / InProgress / Done
  completedAt?: string;
  createdAt?: string;
  updatedAt?: string;
}

export interface CreateTaskDto {
  title: string;
  description?: string;
  dueDate?: string;
  priority: string;
  assignedToUserId: number;
  campaignId?: number;
}

export interface UpdateTaskDto {
  title?: string;
  description?: string;
  dueDate?: string;
  priority?: string;
  status?: string;
  assignedToUserId?: number;
}

export interface ActivityResponseDto {
  activityId: number;
  acquiredLeadId: number;
  userId: number;
  userName?: string;
  activityType: string;
  oldValue?: string;
  newValue?: string;
  notes?: string;
  createdAt: string;
}

export interface MoveStageDto {
  stageId: number;
}
```

---

## Screen Specifications

### Screen 1 — Lead Detail (`/lead-center/leads/:id`)

**Layout:** Single page with `p-tabView` containing three tabs.

**Tab 1 — Overview**
- Lead info card: full name, email, phone, title
- Current pipeline stage: `p-tag` with stage color
- Acquired date, owner name
- Read-only display

**Tab 2 — Pipeline & Tasks**
- Stage selector: `p-select` populated from `getPipelineStages()`. On change calls `moveToStage()`.
- Task list: `p-table` with columns: Title, Priority (`p-tag`), Due Date, Status (`p-tag`), Assigned To, Actions (complete ✓, delete 🗑)
- "Add Task" button opens `p-dialog` with form: title (required), description (`p-textarea`), due date (`p-datepicker`), priority (`p-select`), assigned-to (`p-select` from `UserService`)
- Complete action calls `completeTask()` — refreshes list
- Delete uses `p-confirmDialog`

**Tab 3 — Activity Log**
- `p-table` or `p-timeline` listing `ActivityResponseDto` entries in reverse chronological order
- Columns/fields: Activity Type, Change (old → new), Notes, User, Timestamp
- Read-only — no mutations

**Navigation:**
- Reached via `[routerLink]` on lead rows in `LeadListComponent`
- Back button uses `Location.back()`

---

### Screen 2 — Pipeline Kanban (`/lead-center/pipeline`)

**Layout:** Horizontal scrollable strip of columns — one per pipeline stage.

**Column header:** Stage name + color accent chip + card count badge.

**Lead card content:** Full name, company (if available), task count badge, acquired date, stage color left-border accent.

**Drag-and-drop:** Angular CDK `DragDropModule`.
- `cdkDropListGroup` wraps all columns
- Each column is a `cdkDropList`
- Each card is `cdkDrag`
- `(cdkDropListDropped)` handler: optimistic UI update → call `moveToStage()` → revert on error + error toast

**Card click:** Navigates to `/lead-center/leads/:acquisitionId`.

**Data loading:** `getPipelineStages()` + `getAcquiredLeads()` called in `ngOnInit()`. Leads grouped by `pipelineStageId` client-side. Leads with `pipelineStageId === null` shown in an "Unassigned" column at the start.

---

### Screen 3 — Unassigned Pool (`/lead-center/unassigned`)

**Layout:** `p-table` of acquired leads where `pipelineStageId === null`.

**Columns:** Full name, Email, Acquired Date, Owner, Actions.

**Actions per row:**
- "View" → navigates to `/lead-center/leads/:acquisitionId`
- "Move to Stage" → inline `p-select` dropdown + confirm button

**Data:** Loaded via `getAcquiredLeads()`, filtered client-side for `pipelineStageId === null`.

---

### Screen 4 — Lost & Archived (`/lead-center/archived`)

**Layout:** `p-table` of acquired leads in Won or Lost stages.

**Columns:** Full name, Stage (Won/Lost `p-tag`), Acquired Date, Owner, Actions.

**Actions per row:**
- "View" → navigates to `/lead-center/leads/:acquisitionId`

**Data:** Loaded via `getAcquiredLeads()`, filtered client-side for leads whose `pipelineStageName` matches stages where `isWon === true` or `isLost === true`. Stages loaded from `getPipelineStages()` to identify won/lost stage IDs.

---

## Error Handling

- All HTTP errors → `MessageService` toast (severity: `error`) — matches existing pattern in `LeadListComponent`
- Loading states → `p-skeleton` or `loading` flag — matches `AgencyDashboardComponent` pattern
- Drag-and-drop failure → revert optimistic update + error toast
- Task create/update failure → inline form error message (matches `createError` pattern in `LeadListComponent`)

---

## PrimeNG Modules Used

| Module | Used in |
|--------|---------|
| `TabViewModule` | Lead Detail tabs |
| `TableModule` | Tasks tab, Unassigned Pool, Lost & Archived, Activity Log |
| `TagModule` | Priority, Status, Stage badges |
| `DialogModule` | Create/Edit task form |
| `ConfirmDialogModule` | Delete task confirmation |
| `DatePickerModule` | Task due date |
| `SelectModule` | Stage selector, priority, assigned-to |
| `TimelineModule` | Activity Log (optional alternative to table) |
| `SkeletonModule` | Loading states |
| `CardModule` | Lead info card in Overview tab |
| `ButtonModule` | Actions throughout |
| `ToastModule` | Error/success notifications |
| Angular CDK `DragDropModule` | Pipeline Kanban |

---

## Implementation Order (Approach 1 — feature-first)

1. **Shared layer** — `workflow.model.ts` + `workflow.service.ts`
2. **Lead Detail** — most complex, validates service layer end-to-end
3. **Pipeline Kanban** — drag-and-drop, groups data from service
4. **Unassigned Pool** — simple filtered list
5. **Lost & Archived** — simple filtered list
6. **Route wiring** — update `lead-center.routes.ts`, add `routerLink` to `LeadListComponent`

---

## Out of Scope (deferred)

- Task Scheduler (`/lead-center/tasks`) — cross-lead task aggregation, deferred
- Campaigns management screens — separate future phase
- Marketplace browsing — separate future phase
- Insights reporting screens — separate future phase
- Data integration screens — separate future phase
