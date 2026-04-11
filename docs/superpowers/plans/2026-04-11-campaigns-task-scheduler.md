# Campaigns & Task Scheduler Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add Campaign management screens (list + detail) and implement the Task Scheduler under the Lead Center feature area, with one new backend endpoint for cross-lead task aggregation.

**Architecture:** Backend-first for the one new endpoint (`GET /api/workflow/tasks`), then shared Angular service/model layer, then three standalone components (CampaignList, CampaignDetail, TaskScheduler). All three components are wired into `lead-center.routes.ts` with corresponding menu items added to `SeedData.cs`.

**Tech Stack:** ASP.NET Core / EF Core (backend), Angular 20 standalone components, PrimeNG 20.4, TypeScript. All templates use `@if`/`@for` control flow. No Angular CDK needed.

---

## Critical Context

- All components are **standalone** — declare imports inside the component decorator, not in an NgModule.
- Template control flow: use `@if (x) { }` and `@for (x of xs; track x.id) { }` — never `*ngIf` / `*ngFor`.
- PrimeNG table templates: use `<ng-template #header>`, `<ng-template #body let-row>`, `<ng-template #emptymessage>` — never `pTemplate="header"`.
- PrimeNG dialog footer: use `<ng-template #footer>`.
- `environment.apiUrl` import path from a component at `features/lead-center/components/campaign-list/` depth: `'../../../../environments/environment'`
- `PagedResult<T>` already in `core/models/lead.model.ts` — fields: `items: T[]`, `totalCount: number`, `pageSize: number`, `totalPages: number`.
- `ApiResponse<T>` in `core/models/api-response.model.ts`.
- Backend `PagedResultDto<T>` → Angular `PagedResult<T>` (same shape, camelCase).
- `UserService.getAll()` returns `Observable<ApiResponse<User[]>>` — `User` has `id: number` and `fullName: string`.
- All HTTP errors → `MessageService` toast `{ severity: 'error', summary: 'Error', detail: '...' }`.
- Subscription cleanup: `private destroy$ = new Subject<void>()` + `takeUntil(this.destroy$)` + `ngOnDestroy` calling `this.destroy$.next(); this.destroy$.complete()`.
- `AcquiredLeadResponseDto` field `campaignId` is `number | undefined` (optional). Use `== null` (loose equality) to check unassigned leads — catches both `null` and `undefined`.
- Backend entity: `LeadTask.IsDeleted` is non-nullable `bool` (use `!t.IsDeleted`). `LeadAcquisition.IsDeleted` is nullable `bool?` (use `a.IsDeleted != true`).
- Backend pattern for user access: `var user = await _context.Users.FindAsync(userId)` then check `user.AgencyId`.
- Backend services use `_context` (EF DbContext), `.AsNoTracking()` on read queries.
- Campaigns route in Angular app is `/leads/campaigns` (feature mounted at `'leads'` in `app.routes.ts`).

---

## File Map

### New backend
| File | Change |
|------|--------|
| `EliteLeads.Application/DTOs/WorkflowDto.cs` | Add `LeadFirstName?` + `LeadLastName?` to `TaskResponseDto` |
| `EliteLeads.Application/Interfaces/ILeadWorkflowService.cs` | Add `GetAllTasksAsync` method signature |
| `EliteLeads.Application/Services/LeadWorkflowService.cs` | Implement `GetAllTasksAsync`; update `MapTaskToDto` |
| `EliteLeads.API/Controllers/WorkflowController.cs` | Add `GET /api/workflow/tasks` endpoint |

### New frontend files
| File | Responsibility |
|------|----------------|
| `frontend/eliteleads-ui/src/app/core/models/campaign.model.ts` | TypeScript interfaces for campaign DTOs |
| `frontend/eliteleads-ui/src/app/core/services/campaign.service.ts` | All CampaignsController API calls |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.ts` | Campaign table + create/edit/delete |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.html` | Template |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.scss` | Styles |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.ts` | Overview + Leads tabs |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.html` | Template |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.scss` | Styles |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.ts` | Cross-lead task table |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.html` | Template |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.scss` | Styles |

### Modified files
| File | Change |
|------|--------|
| `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts` | Add `leadFirstName?` + `leadLastName?` to `TaskResponseDto` |
| `frontend/eliteleads-ui/src/app/core/services/workflow.service.ts` | Add `getAllTasks()` method |
| `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts` | Add `/campaigns`, `/campaigns/:id`; replace `/tasks` ComingSoon |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Add Campaigns menu item under Lead Center |

---

## Task 1: Backend — GetAllTasksAsync + TaskResponseDto extension

**Files:**
- Modify: `EliteLeads.Application/DTOs/WorkflowDto.cs`
- Modify: `EliteLeads.Application/Interfaces/ILeadWorkflowService.cs`
- Modify: `EliteLeads.Application/Services/LeadWorkflowService.cs`
- Modify: `EliteLeads.API/Controllers/WorkflowController.cs`

- [ ] **Step 1: Add LeadFirstName and LeadLastName to TaskResponseDto**

In `EliteLeads.Application/DTOs/WorkflowDto.cs`, add two nullable fields to `TaskResponseDto` after `AssignedToName`:

```csharp
public class TaskResponseDto
{
    public long TaskId { get; set; }
    public long AcquiredLeadId { get; set; }
    public long? AgencyId { get; set; }
    public long? CampaignId { get; set; }
    public long AssignedToUserId { get; set; }
    public string? AssignedToName { get; set; }
    public string? LeadFirstName { get; set; }   // ← add this
    public string? LeadLastName { get; set; }    // ← add this
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public string Priority { get; set; } = "Medium";
    public string Status { get; set; } = "Pending";
    public DateTime? CompletedAt { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
```

- [ ] **Step 2: Update MapTaskToDto to map lead name**

In `LeadWorkflowService.cs`, the existing private `MapTaskToDto` method maps `LeadTask t` to `TaskResponseDto`. Add the two new fields (null-safe — existing callers don't include `AcquiredLead`):

```csharp
private static TaskResponseDto MapTaskToDto(LeadTask t) => new()
{
    TaskId = t.TaskId,
    AcquiredLeadId = t.AcquiredLeadId,
    AgencyId = t.AgencyId,
    CampaignId = t.CampaignId,
    AssignedToUserId = t.AssignedToUserId,
    AssignedToName = t.AssignedTo?.FullName,
    LeadFirstName = t.AcquiredLead?.FirstName,   // ← add (null if not included)
    LeadLastName = t.AcquiredLead?.LastName,     // ← add (null if not included)
    Title = t.Title,
    Description = t.Description,
    DueDate = t.DueDate,
    Priority = t.Priority,
    Status = t.Status,
    CompletedAt = t.CompletedAt,
    CreatedAt = t.CreatedAt,
    UpdatedAt = t.UpdatedAt
};
```

- [ ] **Step 3: Add GetAllTasksAsync to ILeadWorkflowService**

In `ILeadWorkflowService.cs`, add to the Tasks section:

```csharp
// ── Tasks ─────────────────────────────────────────────────────────────────
Task<ApiResponse<List<TaskResponseDto>>> GetTasksAsync(long acquisitionId, long userId);
Task<ApiResponse<TaskResponseDto>> CreateTaskAsync(long acquisitionId, CreateTaskDto dto, long userId);
Task<ApiResponse<TaskResponseDto>> UpdateTaskAsync(long taskId, UpdateTaskDto dto, long userId);
Task<ApiResponse> CompleteTaskAsync(long taskId, long userId);
Task<ApiResponse> DeleteTaskAsync(long taskId, long userId);
Task<ApiResponse<PagedResultDto<TaskResponseDto>>> GetAllTasksAsync(   // ← add this
    long userId, int page, int pageSize, string? status, string? priority);
```

- [ ] **Step 4: Implement GetAllTasksAsync in LeadWorkflowService**

Add this method to `LeadWorkflowService.cs` at the end of the Tasks section (before the Helpers section):

```csharp
public async Task<ApiResponse<PagedResultDto<TaskResponseDto>>> GetAllTasksAsync(
    long userId, int page, int pageSize, string? status, string? priority)
{
    var user = await _context.Users.FindAsync(userId);
    if (user == null)
        return ApiResponse<PagedResultDto<TaskResponseDto>>.Fail("User not found.");

    var query = user.AgencyId.HasValue
        ? _context.LeadTasks
            .Include(t => t.AssignedTo)
            .Include(t => t.AcquiredLead)
            .Where(t => t.AgencyId == user.AgencyId && !t.IsDeleted)
            .AsNoTracking()
        : _context.LeadTasks
            .Include(t => t.AssignedTo)
            .Include(t => t.AcquiredLead)
            .Where(t => t.AcquiredLead.OwnerId == userId && !t.IsDeleted)
            .AsNoTracking();

    if (!string.IsNullOrEmpty(status))
        query = query.Where(t => t.Status == status);

    if (!string.IsNullOrEmpty(priority))
        query = query.Where(t => t.Priority == priority);

    var total = await query.CountAsync();
    var items = await query
        .OrderBy(t => t.DueDate == null)
        .ThenBy(t => t.DueDate)
        .ThenBy(t => t.CreatedAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return ApiResponse<PagedResultDto<TaskResponseDto>>.Ok(new PagedResultDto<TaskResponseDto>
    {
        Items = items.Select(MapTaskToDto).ToList(),
        TotalCount = total,
        Page = page,
        PageSize = pageSize
    });
}
```

- [ ] **Step 5: Add endpoint to WorkflowController**

In `WorkflowController.cs`, add after the existing tasks block (before `GetCurrentUserId`):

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

- [ ] **Step 6: Build backend to verify no compile errors**

```bash
dotnet build EliteLeads.API
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 7: Commit**

```bash
git add EliteLeads.Application/DTOs/WorkflowDto.cs \
        EliteLeads.Application/Interfaces/ILeadWorkflowService.cs \
        EliteLeads.Application/Services/LeadWorkflowService.cs \
        EliteLeads.API/Controllers/WorkflowController.cs
git commit -m "feat: add GetAllTasksAsync endpoint with lead name fields"
```

---

## Task 2: Campaign Models and Service

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/models/campaign.model.ts`
- Create: `frontend/eliteleads-ui/src/app/core/services/campaign.service.ts`

- [ ] **Step 1: Create campaign.model.ts**

```typescript
// frontend/eliteleads-ui/src/app/core/models/campaign.model.ts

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

- [ ] **Step 2: Create campaign.service.ts**

```typescript
// frontend/eliteleads-ui/src/app/core/services/campaign.service.ts

import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { PagedResult } from '../models/lead.model';
import {
  CampaignResponseDto,
  CreateCampaignDto,
  UpdateCampaignDto,
  CampaignProgressDto
} from '../models/campaign.model';

@Injectable({ providedIn: 'root' })
export class CampaignService {
  private readonly apiUrl = `${environment.apiUrl}/campaigns`;

  constructor(private http: HttpClient) {}

  getCampaigns(page = 1, pageSize = 20): Observable<ApiResponse<PagedResult<CampaignResponseDto>>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    return this.http.get<ApiResponse<PagedResult<CampaignResponseDto>>>(this.apiUrl, { params });
  }

  getCampaign(id: number): Observable<ApiResponse<CampaignResponseDto>> {
    return this.http.get<ApiResponse<CampaignResponseDto>>(`${this.apiUrl}/${id}`);
  }

  createCampaign(dto: CreateCampaignDto): Observable<ApiResponse<CampaignResponseDto>> {
    return this.http.post<ApiResponse<CampaignResponseDto>>(this.apiUrl, dto);
  }

  updateCampaign(id: number, dto: UpdateCampaignDto): Observable<ApiResponse<CampaignResponseDto>> {
    return this.http.put<ApiResponse<CampaignResponseDto>>(`${this.apiUrl}/${id}`, dto);
  }

  deleteCampaign(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${id}`);
  }

  addLead(campaignId: number, acquisitionId: number): Observable<ApiResponse<void>> {
    return this.http.post<ApiResponse<void>>(
      `${this.apiUrl}/${campaignId}/leads/${acquisitionId}`, {}
    );
  }

  removeLead(campaignId: number, acquisitionId: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(
      `${this.apiUrl}/${campaignId}/leads/${acquisitionId}`
    );
  }

  getProgress(id: number): Observable<ApiResponse<CampaignProgressDto>> {
    return this.http.get<ApiResponse<CampaignProgressDto>>(`${this.apiUrl}/${id}/progress`);
  }
}
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/campaign.model.ts \
        frontend/eliteleads-ui/src/app/core/services/campaign.service.ts
git commit -m "feat: add campaign model and service"
```

---

## Task 3: Update Workflow Model and Service

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts`
- Modify: `frontend/eliteleads-ui/src/app/core/services/workflow.service.ts`

- [ ] **Step 1: Add lead name fields to TaskResponseDto in workflow.model.ts**

In `workflow.model.ts`, add `leadFirstName?` and `leadLastName?` to `TaskResponseDto` after `assignedToName`:

```typescript
export interface TaskResponseDto {
  taskId: number;
  acquiredLeadId: number;
  agencyId?: number;
  campaignId?: number;
  assignedToUserId: number;
  assignedToName?: string;
  leadFirstName?: string;   // ← add
  leadLastName?: string;    // ← add
  title: string;
  description?: string;
  dueDate?: string;
  priority: 'Low' | 'Medium' | 'High' | 'Critical';
  status: 'Pending' | 'InProgress' | 'Done';
  completedAt?: string;
  createdAt?: string;
  updatedAt?: string;
}
```

- [ ] **Step 2: Add getAllTasks method to workflow.service.ts**

Add after the `getActivities` method:

```typescript
getAllTasks(
  page = 1,
  pageSize = 20,
  status?: string,
  priority?: string
): Observable<ApiResponse<PagedResult<TaskResponseDto>>> {
  let params = new HttpParams()
    .set('page', page.toString())
    .set('pageSize', pageSize.toString());
  if (status) params = params.set('status', status);
  if (priority) params = params.set('priority', priority);
  return this.http.get<ApiResponse<PagedResult<TaskResponseDto>>>(
    `${this.apiUrl}/tasks`,
    { params }
  );
}
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/workflow.model.ts \
        frontend/eliteleads-ui/src/app/core/services/workflow.service.ts
git commit -m "feat: add getAllTasks to workflow service and lead name fields to TaskResponseDto"
```

---

## Task 4: Campaign List Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.scss`

- [ ] **Step 1: Create campaign-list.component.ts**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.ts

import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService, ConfirmationService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { CampaignService } from '../../../../core/services/campaign.service';
import {
  CampaignResponseDto,
  CreateCampaignDto,
  UpdateCampaignDto
} from '../../../../core/models/campaign.model';

@Component({
  selector: 'app-campaign-list',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    TableModule, ButtonModule, DialogModule, ConfirmDialogModule,
    InputTextModule, TextareaModule, DatePickerModule, SelectModule,
    TagModule, ToastModule, SkeletonModule, TooltipModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './campaign-list.component.html',
  styleUrl: './campaign-list.component.scss'
})
export class CampaignListComponent implements OnInit, OnDestroy {
  campaigns: CampaignResponseDto[] = [];
  loading = true;
  totalRecords = 0;
  readonly pageSize = 20;

  showDialog = false;
  editing = false;
  saving = false;
  editingId: number | null = null;
  form: {
    name: string;
    description: string;
    startDate: Date | null;
    endDate: Date | null;
    status: CampaignResponseDto['status'];
  } = { name: '', description: '', startDate: null, endDate: null, status: 'Draft' };

  readonly statusOptions = [
    { label: 'Draft', value: 'Draft' },
    { label: 'Active', value: 'Active' },
    { label: 'Paused', value: 'Paused' },
    { label: 'Completed', value: 'Completed' }
  ];

  private destroy$ = new Subject<void>();

  constructor(
    private campaignService: CampaignService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadCampaigns(1);
  }

  loadCampaigns(page: number): void {
    this.loading = true;
    this.campaignService.getCampaigns(page, this.pageSize)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            this.campaigns = res.data.items;
            this.totalRecords = res.data.totalCount;
          }
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load campaigns' });
          this.loading = false;
        }
      });
  }

  onPageChange(event: { first: number; rows: number }): void {
    const page = event.first / event.rows + 1;
    this.loadCampaigns(page);
  }

  openCreate(): void {
    this.editing = false;
    this.editingId = null;
    this.form = { name: '', description: '', startDate: null, endDate: null, status: 'Draft' };
    this.showDialog = true;
  }

  openEdit(campaign: CampaignResponseDto, event: Event): void {
    event.stopPropagation();
    this.editing = true;
    this.editingId = campaign.campaignId;
    this.form = {
      name: campaign.name,
      description: campaign.description ?? '',
      startDate: campaign.startDate ? new Date(campaign.startDate) : null,
      endDate: campaign.endDate ? new Date(campaign.endDate) : null,
      status: campaign.status
    };
    this.showDialog = true;
  }

  save(): void {
    if (!this.form.name.trim()) return;
    this.saving = true;

    const base: CreateCampaignDto = {
      name: this.form.name.trim(),
      description: this.form.description.trim() || undefined,
      startDate: this.form.startDate?.toISOString(),
      endDate: this.form.endDate?.toISOString()
    };

    const call = this.editing && this.editingId != null
      ? this.campaignService.updateCampaign(this.editingId, { ...base, status: this.form.status } as UpdateCampaignDto)
      : this.campaignService.createCampaign(base);

    call.pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        if (res.success) {
          this.showDialog = false;
          this.loadCampaigns(1);
        } else {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Save failed' });
        }
        this.saving = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Save failed' });
        this.saving = false;
      }
    });
  }

  confirmDelete(campaign: CampaignResponseDto, event: Event): void {
    event.stopPropagation();
    this.confirmationService.confirm({
      message: `Delete campaign "${campaign.name}"? This cannot be undone.`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => this.deleteCampaign(campaign)
    });
  }

  private deleteCampaign(campaign: CampaignResponseDto): void {
    this.campaignService.deleteCampaign(campaign.campaignId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            this.campaigns = this.campaigns.filter(c => c.campaignId !== campaign.campaignId);
            this.totalRecords--;
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Delete failed' });
          }
        },
        error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Delete failed' })
      });
  }

  getStatusSeverity(status: string): 'success' | 'warn' | 'info' | 'secondary' {
    switch (status) {
      case 'Active': return 'success';
      case 'Paused': return 'warn';
      case 'Completed': return 'info';
      default: return 'secondary';
    }
  }

  viewCampaign(id: number): void {
    this.router.navigate(['/leads/campaigns', id]);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
```

- [ ] **Step 2: Create campaign-list.component.html**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.html -->

<p-toast />
<p-confirmDialog />

<div class="card">
  <div class="flex justify-between items-center mb-4">
    <h2 class="text-xl font-semibold m-0">Campaigns</h2>
    <p-button label="New Campaign" icon="pi pi-plus" (onClick)="openCreate()" />
  </div>

  @if (loading) {
    @for (_ of [1, 2, 3, 4, 5]; track $_) {
      <p-skeleton height="2.5rem" styleClass="mb-2" />
    }
  } @else {
    <p-table
      [value]="campaigns"
      [paginator]="true"
      [rows]="pageSize"
      [totalRecords]="totalRecords"
      [lazy]="true"
      (onLazyLoad)="onPageChange($event)"
      [rowHover]="true"
      styleClass="p-datatable-sm"
    >
      <ng-template #header>
        <tr>
          <th>Name</th>
          <th style="width:10rem">Status</th>
          <th style="width:12rem">Start Date</th>
          <th style="width:12rem">End Date</th>
          <th style="width:8rem">Actions</th>
        </tr>
      </ng-template>
      <ng-template #body let-campaign>
        <tr class="cursor-pointer" (click)="viewCampaign(campaign.campaignId)">
          <td class="font-medium">{{ campaign.name }}</td>
          <td>
            <p-tag
              [value]="campaign.status"
              [severity]="getStatusSeverity(campaign.status)"
            />
          </td>
          <td>{{ campaign.startDate | date:'mediumDate' }}</td>
          <td>{{ campaign.endDate | date:'mediumDate' }}</td>
          <td>
            <p-button
              icon="pi pi-pencil"
              [rounded]="true"
              [text]="true"
              severity="info"
              pTooltip="Edit"
              (onClick)="openEdit(campaign, $event)"
            />
            <p-button
              icon="pi pi-trash"
              [rounded]="true"
              [text]="true"
              severity="danger"
              pTooltip="Delete"
              (onClick)="confirmDelete(campaign, $event)"
            />
          </td>
        </tr>
      </ng-template>
      <ng-template #emptymessage>
        <tr>
          <td colspan="5" class="text-center py-8 text-color-secondary">
            No campaigns found. Create one to get started.
          </td>
        </tr>
      </ng-template>
    </p-table>
  }
</div>

<p-dialog
  [(visible)]="showDialog"
  [header]="editing ? 'Edit Campaign' : 'New Campaign'"
  [modal]="true"
  [style]="{ width: '480px' }"
  [draggable]="false"
>
  <div class="flex flex-col gap-4 pt-2">
    <div class="flex flex-col gap-1">
      <label class="font-medium">Name <span class="text-red-500">*</span></label>
      <p-inputtext [(ngModel)]="form.name" placeholder="Campaign name" class="w-full" />
    </div>
    <div class="flex flex-col gap-1">
      <label class="font-medium">Description</label>
      <textarea
        pTextarea
        [(ngModel)]="form.description"
        rows="3"
        placeholder="Optional description"
        class="w-full"
      ></textarea>
    </div>
    <div class="grid grid-cols-2 gap-4">
      <div class="flex flex-col gap-1">
        <label class="font-medium">Start Date</label>
        <p-datepicker [(ngModel)]="form.startDate" dateFormat="dd/mm/yy" [showIcon]="true" class="w-full" />
      </div>
      <div class="flex flex-col gap-1">
        <label class="font-medium">End Date</label>
        <p-datepicker [(ngModel)]="form.endDate" dateFormat="dd/mm/yy" [showIcon]="true" class="w-full" />
      </div>
    </div>
    @if (editing) {
      <div class="flex flex-col gap-1">
        <label class="font-medium">Status</label>
        <p-select
          [(ngModel)]="form.status"
          [options]="statusOptions"
          optionLabel="label"
          optionValue="value"
          class="w-full"
        />
      </div>
    }
  </div>
  <ng-template #footer>
    <p-button
      label="Cancel"
      severity="secondary"
      [outlined]="true"
      (onClick)="showDialog = false"
    />
    <p-button
      [label]="editing ? 'Update' : 'Create'"
      icon="pi pi-check"
      (onClick)="save()"
      [loading]="saving"
      [disabled]="!form.name.trim()"
    />
  </ng-template>
</p-dialog>
```

- [ ] **Step 3: Create campaign-list.component.scss (empty)**

```scss
// campaign-list.component.scss
```

- [ ] **Step 4: Verify the component compiles**

Run: `cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -20`

Expected: no errors related to `campaign-list.component`

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/
git commit -m "feat: add CampaignListComponent with create/edit/delete"
```

---

## Task 5: Campaign Detail Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.scss`

- [ ] **Step 1: Create campaign-detail.component.ts**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.ts

import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe, Location } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { CampaignService } from '../../../../core/services/campaign.service';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { CampaignResponseDto, CampaignProgressDto } from '../../../../core/models/campaign.model';
import { AcquiredLeadResponseDto } from '../../../../core/models/workflow.model';

@Component({
  selector: 'app-campaign-detail',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    TabsModule, CardModule, TableModule, ButtonModule,
    TagModule, SelectModule, DialogModule, ToastModule, SkeletonModule, TooltipModule
  ],
  providers: [MessageService],
  templateUrl: './campaign-detail.component.html',
  styleUrl: './campaign-detail.component.scss'
})
export class CampaignDetailComponent implements OnInit, OnDestroy {
  campaign: CampaignResponseDto | null = null;
  progress: CampaignProgressDto | null = null;
  campaignLeads: AcquiredLeadResponseDto[] = [];
  availableLeads: AcquiredLeadResponseDto[] = []; // unassigned leads for the add dialog

  loading = true;
  progressLoading = true;
  leadsLoading = false;
  leadsLoaded = false;
  addingLead = false;

  showAddLeadDialog = false;
  selectedLeadToAdd: AcquiredLeadResponseDto | null = null;

  readonly statusOptions = [
    { label: 'Draft', value: 'Draft' },
    { label: 'Active', value: 'Active' },
    { label: 'Paused', value: 'Paused' },
    { label: 'Completed', value: 'Completed' }
  ];

  private campaignId!: number;
  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private location: Location,
    private campaignService: CampaignService,
    private workflowService: WorkflowService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.campaignId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadCampaign();
    this.loadProgress();
  }

  loadCampaign(): void {
    this.loading = true;
    this.campaignService.getCampaign(this.campaignId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) this.campaign = res.data;
          else this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Campaign not found' });
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load campaign' });
          this.loading = false;
        }
      });
  }

  loadProgress(): void {
    this.progressLoading = true;
    this.campaignService.getProgress(this.campaignId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) this.progress = res.data;
          this.progressLoading = false;
        },
        error: () => { this.progressLoading = false; }
      });
  }

  onTabChange(index: string | number | undefined): void {
    if (Number(index) === 1 && !this.leadsLoaded) {
      this.loadLeads();
    }
  }

  loadLeads(): void {
    this.leadsLoading = true;
    this.workflowService.getAcquiredLeads(1, 500)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            const all = res.data.items;
            this.campaignLeads = all.filter(l => l.campaignId === this.campaignId);
            this.availableLeads = all.filter(l => l.campaignId == null);
          }
          this.leadsLoaded = true;
          this.leadsLoading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
          this.leadsLoaded = true;
          this.leadsLoading = false;
        }
      });
  }

  onStatusChange(): void {
    if (!this.campaign) return;
    const previousStatus = this.campaign.status;
    this.campaignService.updateCampaign(this.campaignId, { status: this.campaign.status })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (!res.success) {
            this.campaign!.status = previousStatus;
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Update failed' });
          }
        },
        error: () => {
          this.campaign!.status = previousStatus;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed' });
        }
      });
  }

  openAddLeadDialog(): void {
    if (!this.leadsLoaded) this.loadLeads();
    this.selectedLeadToAdd = null;
    this.showAddLeadDialog = true;
  }

  confirmAddLead(): void {
    if (!this.selectedLeadToAdd) return;
    this.addingLead = true;
    const leadToAdd = this.selectedLeadToAdd;
    this.campaignService.addLead(this.campaignId, leadToAdd.acquisitionId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            this.campaignLeads = [...this.campaignLeads, { ...leadToAdd, campaignId: this.campaignId }];
            this.availableLeads = this.availableLeads.filter(l => l.acquisitionId !== leadToAdd.acquisitionId);
            this.showAddLeadDialog = false;
            this.loadProgress();
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Failed to add lead' });
          }
          this.addingLead = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to add lead' });
          this.addingLead = false;
        }
      });
  }

  removeLead(lead: AcquiredLeadResponseDto): void {
    this.campaignService.removeLead(this.campaignId, lead.acquisitionId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            this.campaignLeads = this.campaignLeads.filter(l => l.acquisitionId !== lead.acquisitionId);
            this.availableLeads = [...this.availableLeads, { ...lead, campaignId: undefined }];
            this.loadProgress();
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Failed to remove lead' });
          }
        },
        error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to remove lead' })
      });
  }

  viewLead(acquisitionId: number): void {
    this.router.navigate(['/leads/leads', acquisitionId]);
  }

  goBack(): void {
    this.location.back();
  }

  getStatusSeverity(status: string): 'success' | 'warn' | 'info' | 'secondary' {
    switch (status) {
      case 'Active': return 'success';
      case 'Paused': return 'warn';
      case 'Completed': return 'info';
      default: return 'secondary';
    }
  }

  getLeadFullName(lead: AcquiredLeadResponseDto): string {
    return [lead.firstName, lead.lastName].filter(Boolean).join(' ') || '(No name)';
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
```

- [ ] **Step 2: Create campaign-detail.component.html**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/campaign-detail.component.html -->

<p-toast />

<div class="card">
  <!-- Header -->
  <div class="flex items-center gap-3 mb-4">
    <p-button icon="pi pi-arrow-left" [text]="true" severity="secondary" (onClick)="goBack()" />
    @if (loading) {
      <p-skeleton width="200px" height="1.5rem" />
    } @else if (campaign) {
      <h2 class="text-xl font-semibold m-0">{{ campaign.name }}</h2>
      <p-tag
        [value]="campaign.status"
        [severity]="getStatusSeverity(campaign.status)"
      />
    }
  </div>

  @if (loading) {
    <p-skeleton height="200px" />
  } @else if (campaign) {
    <p-tabs [value]="0" (valueChange)="onTabChange($event)">

      <!-- Tab 1: Overview -->
      <p-tabpanel header="Overview" [value]="0">
        <!-- Progress metric cards -->
        @if (progressLoading) {
          <div class="grid grid-cols-5 gap-4 mb-6">
            @for (_ of [1,2,3,4,5]; track $_) {
              <p-skeleton height="5rem" />
            }
          </div>
        } @else if (progress) {
          <div class="grid grid-cols-2 md:grid-cols-5 gap-4 mb-6">
            <div class="card text-center border-1 surface-border">
              <div class="text-3xl font-bold text-primary">{{ progress.totalLeads }}</div>
              <div class="text-color-secondary mt-1">Total Leads</div>
            </div>
            <div class="card text-center border-1 surface-border">
              <div class="text-3xl font-bold text-green-500">{{ progress.wonLeads }}</div>
              <div class="text-color-secondary mt-1">Won</div>
            </div>
            <div class="card text-center border-1 surface-border">
              <div class="text-3xl font-bold text-red-500">{{ progress.lostLeads }}</div>
              <div class="text-color-secondary mt-1">Lost</div>
            </div>
            <div class="card text-center border-1 surface-border">
              <div class="text-3xl font-bold text-orange-500">{{ progress.activeTasks }}</div>
              <div class="text-color-secondary mt-1">Active Tasks</div>
            </div>
            <div class="card text-center border-1 surface-border">
              <div class="text-3xl font-bold text-blue-500">{{ progress.completedTasks }}</div>
              <div class="text-color-secondary mt-1">Completed Tasks</div>
            </div>
          </div>
        }

        <!-- Campaign info -->
        <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div class="flex flex-col gap-1">
            <span class="text-color-secondary text-sm">Description</span>
            <span>{{ campaign.description || '—' }}</span>
          </div>
          <div class="flex flex-col gap-1">
            <span class="text-color-secondary text-sm">Status</span>
            <p-select
              [(ngModel)]="campaign.status"
              [options]="statusOptions"
              optionLabel="label"
              optionValue="value"
              (onChange)="onStatusChange()"
              styleClass="w-full"
            />
          </div>
          <div class="flex flex-col gap-1">
            <span class="text-color-secondary text-sm">Start Date</span>
            <span>{{ campaign.startDate | date:'mediumDate' }}</span>
          </div>
          <div class="flex flex-col gap-1">
            <span class="text-color-secondary text-sm">End Date</span>
            <span>{{ campaign.endDate | date:'mediumDate' }}</span>
          </div>
        </div>
      </p-tabpanel>

      <!-- Tab 2: Leads -->
      <p-tabpanel header="Leads" [value]="1">
        <div class="flex justify-between items-center mb-3">
          <span class="text-color-secondary">{{ campaignLeads.length }} lead(s) in this campaign</span>
          <p-button
            label="Add Lead"
            icon="pi pi-plus"
            size="small"
            (onClick)="openAddLeadDialog()"
          />
        </div>

        @if (leadsLoading) {
          @for (_ of [1,2,3]; track $_) {
            <p-skeleton height="2.5rem" styleClass="mb-2" />
          }
        } @else {
          <p-table [value]="campaignLeads" [rowHover]="true" styleClass="p-datatable-sm">
            <ng-template #header>
              <tr>
                <th>Name</th>
                <th>Pipeline Stage</th>
                <th>Acquired Date</th>
                <th style="width:8rem">Actions</th>
              </tr>
            </ng-template>
            <ng-template #body let-lead>
              <tr>
                <td class="font-medium">{{ getLeadFullName(lead) }}</td>
                <td>{{ lead.pipelineStageName || '—' }}</td>
                <td>{{ lead.acquiredAt | date:'mediumDate' }}</td>
                <td>
                  <p-button
                    icon="pi pi-eye"
                    [rounded]="true"
                    [text]="true"
                    severity="info"
                    pTooltip="View Lead"
                    (onClick)="viewLead(lead.acquisitionId)"
                  />
                  <p-button
                    icon="pi pi-times"
                    [rounded]="true"
                    [text]="true"
                    severity="danger"
                    pTooltip="Remove from Campaign"
                    (onClick)="removeLead(lead)"
                  />
                </td>
              </tr>
            </ng-template>
            <ng-template #emptymessage>
              <tr>
                <td colspan="4" class="text-center py-8 text-color-secondary">
                  No leads in this campaign. Click "Add Lead" to assign one.
                </td>
              </tr>
            </ng-template>
          </p-table>
        }
      </p-tabpanel>

    </p-tabs>
  }
</div>

<!-- Add Lead Dialog -->
<p-dialog
  [(visible)]="showAddLeadDialog"
  header="Add Lead to Campaign"
  [modal]="true"
  [style]="{ width: '480px' }"
  [draggable]="false"
>
  <div class="pt-2">
    <p class="text-color-secondary mb-3">Select an unassigned lead to add to this campaign.</p>
    <p-select
      [(ngModel)]="selectedLeadToAdd"
      [options]="availableLeads"
      [optionLabel]="'firstName'"
      placeholder="Select a lead..."
      [filter]="true"
      filterBy="firstName,lastName,email"
      class="w-full"
    >
      <ng-template #item let-lead>
        <div>{{ getLeadFullName(lead) }}</div>
        <div class="text-sm text-color-secondary">{{ lead.email }}</div>
      </ng-template>
      <ng-template #selectedItem let-lead>
        {{ getLeadFullName(lead) }}
      </ng-template>
    </p-select>
  </div>
  <ng-template #footer>
    <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showAddLeadDialog = false" />
    <p-button
      label="Add Lead"
      icon="pi pi-check"
      (onClick)="confirmAddLead()"
      [loading]="addingLead"
      [disabled]="!selectedLeadToAdd"
    />
  </ng-template>
</p-dialog>
```

- [ ] **Step 3: Create campaign-detail.component.scss (empty)**

```scss
// campaign-detail.component.scss
```

- [ ] **Step 4: Verify compilation**

Run: `cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -20`

Expected: no errors related to `campaign-detail.component`

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/
git commit -m "feat: add CampaignDetailComponent with overview and leads tabs"
```

---

## Task 6: Task Scheduler Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.scss`

- [ ] **Step 1: Create task-scheduler.component.ts**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.ts

import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { UserService } from '../../../../core/services/user.service';
import { TaskResponseDto, UpdateTaskDto } from '../../../../core/models/workflow.model';
import { User } from '../../../../core/models/user.model';

@Component({
  selector: 'app-task-scheduler',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    TableModule, ButtonModule, SelectModule, TagModule,
    DialogModule, InputTextModule, TextareaModule, DatePickerModule,
    ToastModule, SkeletonModule, TooltipModule
  ],
  providers: [MessageService],
  templateUrl: './task-scheduler.component.html',
  styleUrl: './task-scheduler.component.scss'
})
export class TaskSchedulerComponent implements OnInit, OnDestroy {
  tasks: TaskResponseDto[] = [];
  totalRecords = 0;
  readonly pageSize = 20;
  loading = true;

  filterStatus: string | null = null;
  filterPriority: string | null = null;
  private currentPage = 1;

  readonly statusFilterOptions = [
    { label: 'All Statuses', value: null },
    { label: 'Pending', value: 'Pending' },
    { label: 'In Progress', value: 'InProgress' },
    { label: 'Done', value: 'Done' }
  ];

  readonly priorityFilterOptions = [
    { label: 'All Priorities', value: null },
    { label: 'Low', value: 'Low' },
    { label: 'Medium', value: 'Medium' },
    { label: 'High', value: 'High' },
    { label: 'Critical', value: 'Critical' }
  ];

  readonly priorityEditOptions = [
    { label: 'Low', value: 'Low' },
    { label: 'Medium', value: 'Medium' },
    { label: 'High', value: 'High' },
    { label: 'Critical', value: 'Critical' }
  ];

  readonly statusEditOptions = [
    { label: 'Pending', value: 'Pending' },
    { label: 'In Progress', value: 'InProgress' },
    { label: 'Done', value: 'Done' }
  ];

  // Edit dialog
  showEditDialog = false;
  editingTask: TaskResponseDto | null = null;
  editForm: {
    title: string;
    description: string;
    dueDateObj: Date | null;
    priority: string;
    status: string;
    assignedToUserId: number | null;
  } = { title: '', description: '', dueDateObj: null, priority: 'Medium', status: 'Pending', assignedToUserId: null };
  users: User[] = [];
  saving = false;

  private destroy$ = new Subject<void>();

  constructor(
    private workflowService: WorkflowService,
    private userService: UserService,
    private messageService: MessageService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadTasks(1);
    this.loadUsers();
  }

  loadTasks(page: number): void {
    this.currentPage = page;
    this.loading = true;
    this.workflowService.getAllTasks(
      page,
      this.pageSize,
      this.filterStatus ?? undefined,
      this.filterPriority ?? undefined
    )
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            this.tasks = res.data.items;
            this.totalRecords = res.data.totalCount;
          }
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load tasks' });
          this.loading = false;
        }
      });
  }

  onFilterChange(): void {
    this.loadTasks(1);
  }

  clearFilters(): void {
    this.filterStatus = null;
    this.filterPriority = null;
    this.loadTasks(1);
  }

  onPageChange(event: { first: number; rows: number }): void {
    const page = event.first / event.rows + 1;
    this.loadTasks(page);
  }

  loadUsers(): void {
    this.userService.getAll()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => { if (res.success && res.data) this.users = res.data; },
        error: () => {}
      });
  }

  completeTask(task: TaskResponseDto): void {
    this.workflowService.completeTask(task.taskId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            task.status = 'Done';
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Failed to complete task' });
          }
        },
        error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to complete task' })
      });
  }

  openEdit(task: TaskResponseDto): void {
    this.editingTask = task;
    this.editForm = {
      title: task.title,
      description: task.description ?? '',
      dueDateObj: task.dueDate ? new Date(task.dueDate) : null,
      priority: task.priority,
      status: task.status,
      assignedToUserId: task.assignedToUserId
    };
    this.showEditDialog = true;
  }

  saveEdit(): void {
    if (!this.editingTask) return;
    this.saving = true;
    const dto: UpdateTaskDto = {
      title: this.editForm.title || undefined,
      description: this.editForm.description || undefined,
      dueDate: this.editForm.dueDateObj?.toISOString(),
      priority: this.editForm.priority as TaskResponseDto['priority'],
      status: this.editForm.status as TaskResponseDto['status'],
      assignedToUserId: this.editForm.assignedToUserId ?? undefined
    };
    this.workflowService.updateTask(this.editingTask.taskId, dto)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            const idx = this.tasks.findIndex(t => t.taskId === this.editingTask!.taskId);
            if (idx >= 0) this.tasks[idx] = res.data;
            this.showEditDialog = false;
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Update failed' });
          }
          this.saving = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed' });
          this.saving = false;
        }
      });
  }

  viewLead(acquisitionId: number): void {
    this.router.navigate(['/leads/leads', acquisitionId]);
  }

  getLeadName(task: TaskResponseDto): string {
    return [task.leadFirstName, task.leadLastName].filter(Boolean).join(' ') || `Lead #${task.acquiredLeadId}`;
  }

  getPrioritySeverity(priority: string): 'danger' | 'warn' | 'info' | 'secondary' {
    switch (priority) {
      case 'Critical': return 'danger';
      case 'High': return 'warn';
      case 'Medium': return 'info';
      default: return 'secondary';
    }
  }

  getStatusSeverity(status: string): 'success' | 'warn' | 'secondary' {
    switch (status) {
      case 'Done': return 'success';
      case 'InProgress': return 'warn';
      default: return 'secondary';
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
```

- [ ] **Step 2: Create task-scheduler.component.html**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/task-scheduler.component.html -->

<p-toast />

<div class="card">
  <div class="flex justify-between items-center mb-4">
    <h2 class="text-xl font-semibold m-0">Task Scheduler</h2>
  </div>

  <!-- Filters -->
  <div class="flex gap-3 items-center mb-4 flex-wrap">
    <p-select
      [(ngModel)]="filterStatus"
      [options]="statusFilterOptions"
      optionLabel="label"
      optionValue="value"
      placeholder="All Statuses"
      (onChange)="onFilterChange()"
      styleClass="w-48"
    />
    <p-select
      [(ngModel)]="filterPriority"
      [options]="priorityFilterOptions"
      optionLabel="label"
      optionValue="value"
      placeholder="All Priorities"
      (onChange)="onFilterChange()"
      styleClass="w-48"
    />
    @if (filterStatus || filterPriority) {
      <p-button
        label="Clear"
        icon="pi pi-times"
        severity="secondary"
        [outlined]="true"
        size="small"
        (onClick)="clearFilters()"
      />
    }
  </div>

  @if (loading) {
    @for (_ of [1, 2, 3, 4, 5]; track $_) {
      <p-skeleton height="2.5rem" styleClass="mb-2" />
    }
  } @else {
    <p-table
      [value]="tasks"
      [paginator]="true"
      [rows]="pageSize"
      [totalRecords]="totalRecords"
      [lazy]="true"
      (onLazyLoad)="onPageChange($event)"
      [rowHover]="true"
      styleClass="p-datatable-sm"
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
  }
</div>

<!-- Edit Task Dialog -->
<p-dialog
  [(visible)]="showEditDialog"
  header="Edit Task"
  [modal]="true"
  [style]="{ width: '480px' }"
  [draggable]="false"
>
  <div class="flex flex-col gap-4 pt-2">
    <div class="flex flex-col gap-1">
      <label class="font-medium">Title</label>
      <p-inputtext [(ngModel)]="editForm.title" class="w-full" />
    </div>
    <div class="flex flex-col gap-1">
      <label class="font-medium">Description</label>
      <textarea pTextarea [(ngModel)]="editForm.description" rows="3" class="w-full"></textarea>
    </div>
    <div class="grid grid-cols-2 gap-4">
      <div class="flex flex-col gap-1">
        <label class="font-medium">Priority</label>
        <p-select
          [(ngModel)]="editForm.priority"
          [options]="priorityEditOptions"
          optionLabel="label"
          optionValue="value"
          class="w-full"
        />
      </div>
      <div class="flex flex-col gap-1">
        <label class="font-medium">Status</label>
        <p-select
          [(ngModel)]="editForm.status"
          [options]="statusEditOptions"
          optionLabel="label"
          optionValue="value"
          class="w-full"
        />
      </div>
    </div>
    <div class="flex flex-col gap-1">
      <label class="font-medium">Due Date</label>
      <p-datepicker [(ngModel)]="editForm.dueDateObj" dateFormat="dd/mm/yy" [showIcon]="true" class="w-full" />
    </div>
    <div class="flex flex-col gap-1">
      <label class="font-medium">Assigned To</label>
      <p-select
        [(ngModel)]="editForm.assignedToUserId"
        [options]="users"
        optionLabel="fullName"
        optionValue="id"
        placeholder="Select user..."
        class="w-full"
      />
    </div>
  </div>
  <ng-template #footer>
    <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showEditDialog = false" />
    <p-button label="Save" icon="pi pi-check" (onClick)="saveEdit()" [loading]="saving" />
  </ng-template>
</p-dialog>
```

- [ ] **Step 3: Create task-scheduler.component.scss (empty)**

```scss
// task-scheduler.component.scss
```

- [ ] **Step 4: Verify compilation**

Run: `cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -20`

Expected: no errors related to `task-scheduler.component`

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/
git commit -m "feat: add TaskSchedulerComponent with filters and edit dialog"
```

---

## Task 7: Route Wiring and Seed Data

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts`
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs`

- [ ] **Step 1: Update lead-center.routes.ts**

Replace the entire file content:

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts

import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const LEAD_CENTER_ROUTES: Routes = [
  {
    path: 'search',
    loadComponent: () => import('../leads/components/lead-list/lead-list.component').then(m => m.LeadListComponent)
  },
  {
    path: 'pipeline',
    loadComponent: () => import('./components/pipeline-kanban/pipeline-kanban.component').then(m => m.PipelineKanbanComponent)
  },
  {
    path: 'unassigned',
    loadComponent: () => import('./components/unassigned-pool/unassigned-pool.component').then(m => m.UnassignedPoolComponent)
  },
  {
    path: 'campaigns',
    loadComponent: () => import('./components/campaign-list/campaign-list.component').then(m => m.CampaignListComponent)
  },
  {
    path: 'campaigns/:id',
    loadComponent: () => import('./components/campaign-detail/campaign-detail.component').then(m => m.CampaignDetailComponent)
  },
  {
    path: 'tasks',
    loadComponent: () => import('./components/task-scheduler/task-scheduler.component').then(m => m.TaskSchedulerComponent)
  },
  {
    path: 'archived',
    loadComponent: () => import('./components/lost-archived/lost-archived.component').then(m => m.LostArchivedComponent)
  },
  {
    path: 'leads/:id',
    loadComponent: () => import('./components/lead-detail/lead-detail.component').then(m => m.LeadDetailComponent)
  },
  { path: '', redirectTo: 'search', pathMatch: 'full' }
];
```

- [ ] **Step 2: Add Campaigns menu item to SeedData.cs**

In `EliteLeads.Infrastructure/Data/SeedData.cs`, find the Lead Center section (around line 245-250). Add the Campaigns item and renumber DisplayOrder:

```csharp
// Lead Center
new() { MenuName = "Search",               MenuPath = "/leads/search",      ParentMenuId = Id("Lead Center"), DisplayOrder = 1, Icon = "pi pi-search" },
new() { MenuName = "My Active Pipeline",   MenuPath = "/leads/pipeline",    ParentMenuId = Id("Lead Center"), DisplayOrder = 2, Icon = "pi pi-filter" },
new() { MenuName = "Unassigned Pool",      MenuPath = "/leads/unassigned",  ParentMenuId = Id("Lead Center"), DisplayOrder = 3, Icon = "pi pi-inbox" },
new() { MenuName = "Campaigns",            MenuPath = "/leads/campaigns",   ParentMenuId = Id("Lead Center"), DisplayOrder = 4, Icon = "pi pi-megaphone" },
new() { MenuName = "Task Scheduler",       MenuPath = "/leads/tasks",       ParentMenuId = Id("Lead Center"), DisplayOrder = 5, Icon = "pi pi-calendar" },
new() { MenuName = "Lost & Archived",      MenuPath = "/leads/archived",    ParentMenuId = Id("Lead Center"), DisplayOrder = 6, Icon = "pi pi-folder" },
```

- [ ] **Step 3: Add Campaigns menu item to existing database**

Since `SeedData.cs` only runs when the Menus table is empty, run this SQL against the development database to add the new menu item. First find the Lead Center parent ID:

```sql
-- Find Lead Center parent menu ID
SELECT MenuId, MenuName FROM Menus WHERE MenuName = 'Lead Center';

-- Insert Campaigns item (replace @ParentId with the MenuId from above)
INSERT INTO Menus (MenuName, MenuPath, ParentMenuId, DisplayOrder, Icon, IsActive)
VALUES ('Campaigns', '/leads/campaigns', @ParentId, 4, 'pi pi-megaphone', 1);

-- Update Task Scheduler to DisplayOrder 5 and Lost & Archived to 6
UPDATE Menus SET DisplayOrder = 5 WHERE MenuName = 'Task Scheduler';
UPDATE Menus SET DisplayOrder = 6 WHERE MenuName = 'Lost & Archived';
```

- [ ] **Step 4: Build and verify the complete app compiles**

Run:
```bash
dotnet build EliteLeads.API
cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -30
```

Expected: both succeed with 0 errors.

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts \
        EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "feat: wire campaign and task scheduler routes, add Campaigns menu item"
```
