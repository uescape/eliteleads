# Lead Center Workflow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the four missing Lead Center screens (Lead Detail, Pipeline Kanban, Unassigned Pool, Lost & Archived) that connect to the already-complete backend WorkflowController.

**Architecture:** Feature-first vertical slices. A shared Angular service + model layer is built first, then each screen is implemented independently. No backend changes needed — all endpoints exist in `WorkflowController` at `/api/workflow`. Navigation to Lead Detail flows from the three list screens (Kanban, Unassigned Pool, Lost & Archived), not from the raw Lead Search list (which operates on a different entity type).

**Tech Stack:** Angular 20, PrimeNG 20.4, Angular CDK drag-drop (already installed), TypeScript. All templates use Angular 20 control flow (`@if`, `@for`). All components are standalone.

---

## Critical Context

- `AcquiredLeadResponseDto` fields: `acquisitionId`, `leadId`, `firstName`, `lastName`, `email`, `phone`, `title`, `ownerId`, `ownerName`, `agencyId`, `pipelineStageId`, `pipelineStageName`, `campaignId`, `acquiredAt` — no `companyName`, no task count
- `PipelineStageResponseDto` fields: `stageId`, `agencyId`, `stageName`, `displayOrder`, `color`, `isWon`, `isLost`
- `TaskResponseDto` fields: `taskId`, `acquiredLeadId`, `agencyId`, `campaignId`, `assignedToUserId`, `assignedToName`, `title`, `description`, `dueDate`, `priority` (Low/Medium/High/Critical), `status` (Pending/InProgress/Done), `completedAt`, `createdAt`, `updatedAt`
- `ActivityResponseDto` fields: `activityId`, `acquiredLeadId`, `userId`, `userName`, `activityType`, `oldValue`, `newValue`, `notes`, `createdAt`
- `PagedResult<T>` already exists in `core/models/lead.model.ts` — reuse it, do NOT redefine
- `ApiResponse<T>` is in `core/models/api-response.model.ts`
- Service pattern: `@Injectable({ providedIn: 'root' })`, all methods return `Observable<ApiResponse<T>>`
- Template pattern: use `@if` / `@for` (Angular 20 control flow), NOT `*ngIf` / `*ngFor`
- PrimeNG template pattern: use `#header` / `#body` / `#emptymessage` (not `pTemplate="header"`)
- All errors → `MessageService` toast (severity `'error'`)
- Loading states → `loading = true` flag (component manages skeleton/spinner)
- `environment.apiUrl` is imported from `'../../../environments/environment'` (adjust `../` depth per component location)
- `UserService.getAll()` returns `Observable<ApiResponse<User[]>>` — use for task "Assigned To" dropdown
- `User` interface is in `core/models/user.model.ts`

---

## File Map

### New files
| File | Responsibility |
|------|----------------|
| `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts` | TypeScript interfaces for all workflow DTOs |
| `frontend/eliteleads-ui/src/app/core/services/workflow.service.ts` | All WorkflowController API calls |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts` | Tabbed lead detail smart component |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.html` | Three-tab layout |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.scss` | Component styles |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.ts` | Kanban board smart component |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.html` | CDK drag-drop columns |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.scss` | Kanban styles |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.ts` | Filtered list — no stage |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.html` | p-table |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.scss` | Minimal styles |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.ts` | Filtered list — won/lost |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.html` | p-table |
| `frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.scss` | Minimal styles |

### Modified files
| File | Change |
|------|--------|
| `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts` | Replace ComingSoon for `pipeline`, `unassigned`, `archived`; add `leads/:id` route |

---

## Task 1: Workflow Models

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts`

- [ ] **Step 1: Create `workflow.model.ts`**

```typescript
// frontend/eliteleads-ui/src/app/core/models/workflow.model.ts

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

export interface MoveStageDto {
  stageId: number;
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
  priority: string;
  status: string;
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
```

- [ ] **Step 2: Commit**

```bash
cd frontend/eliteleads-ui
git add src/app/core/models/workflow.model.ts
git commit -m "feat: add workflow TypeScript models"
```

---

## Task 2: Workflow Service

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/services/workflow.service.ts`

- [ ] **Step 1: Create `workflow.service.ts`**

```typescript
// frontend/eliteleads-ui/src/app/core/services/workflow.service.ts

import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { PagedResult } from '../models/lead.model';
import {
  AcquiredLeadResponseDto,
  PipelineStageResponseDto,
  MoveStageDto,
  TaskResponseDto,
  CreateTaskDto,
  UpdateTaskDto,
  ActivityResponseDto,
} from '../models/workflow.model';

@Injectable({ providedIn: 'root' })
export class WorkflowService {
  private readonly apiUrl = `${environment.apiUrl}/workflow`;

  constructor(private http: HttpClient) {}

  getAcquiredLeads(page = 1, pageSize = 100): Observable<ApiResponse<PagedResult<AcquiredLeadResponseDto>>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    return this.http.get<ApiResponse<PagedResult<AcquiredLeadResponseDto>>>(
      `${this.apiUrl}/acquired-leads`,
      { params }
    );
  }

  getAcquiredLead(id: number): Observable<ApiResponse<AcquiredLeadResponseDto>> {
    return this.http.get<ApiResponse<AcquiredLeadResponseDto>>(
      `${this.apiUrl}/acquired-leads/${id}`
    );
  }

  getPipelineStages(): Observable<ApiResponse<PipelineStageResponseDto[]>> {
    return this.http.get<ApiResponse<PipelineStageResponseDto[]>>(
      `${this.apiUrl}/pipeline-stages`
    );
  }

  moveToStage(acquisitionId: number, stageId: number): Observable<ApiResponse<AcquiredLeadResponseDto>> {
    const dto: MoveStageDto = { stageId };
    return this.http.put<ApiResponse<AcquiredLeadResponseDto>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/stage`,
      dto
    );
  }

  getTasks(acquisitionId: number): Observable<ApiResponse<TaskResponseDto[]>> {
    return this.http.get<ApiResponse<TaskResponseDto[]>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tasks`
    );
  }

  createTask(acquisitionId: number, dto: CreateTaskDto): Observable<ApiResponse<TaskResponseDto>> {
    return this.http.post<ApiResponse<TaskResponseDto>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tasks`,
      dto
    );
  }

  updateTask(taskId: number, dto: UpdateTaskDto): Observable<ApiResponse<TaskResponseDto>> {
    return this.http.put<ApiResponse<TaskResponseDto>>(
      `${this.apiUrl}/tasks/${taskId}`,
      dto
    );
  }

  completeTask(taskId: number): Observable<ApiResponse<TaskResponseDto>> {
    return this.http.put<ApiResponse<TaskResponseDto>>(
      `${this.apiUrl}/tasks/${taskId}/complete`,
      {}
    );
  }

  deleteTask(taskId: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(
      `${this.apiUrl}/tasks/${taskId}`
    );
  }

  getActivities(acquisitionId: number): Observable<ApiResponse<ActivityResponseDto[]>> {
    return this.http.get<ApiResponse<ActivityResponseDto[]>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/activities`
    );
  }
}
```

- [ ] **Step 2: Commit**

```bash
git add src/app/core/services/workflow.service.ts
git commit -m "feat: add WorkflowService connecting to /api/workflow endpoints"
```

---

## Task 3: Lead Detail Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.scss`

- [ ] **Step 1: Create `lead-detail.component.ts`**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts

import { Component, OnInit } from '@angular/core';
import { CommonModule, Location } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { TabsModule } from 'primeng/tabs';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { MessageService, ConfirmationService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { UserService } from '../../../../core/services/user.service';
import {
  AcquiredLeadResponseDto,
  PipelineStageResponseDto,
  TaskResponseDto,
  CreateTaskDto,
  ActivityResponseDto,
} from '../../../../core/models/workflow.model';
import { User } from '../../../../core/models/user.model';

@Component({
  selector: 'app-lead-detail',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TabsModule,
    CardModule,
    TableModule,
    ButtonModule,
    TagModule,
    SelectModule,
    DialogModule,
    TextareaModule,
    DatePickerModule,
    SkeletonModule,
    ToastModule,
    ConfirmDialogModule,
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './lead-detail.component.html',
  styleUrl: './lead-detail.component.scss',
})
export class LeadDetailComponent implements OnInit {
  acquisitionId!: number;
  lead: AcquiredLeadResponseDto | null = null;
  stages: PipelineStageResponseDto[] = [];
  tasks: TaskResponseDto[] = [];
  activities: ActivityResponseDto[] = [];
  users: User[] = [];

  loadingLead = true;
  loadingTasks = false;
  loadingActivities = false;

  selectedStageId: number | null = null;
  stageOptions: { label: string; value: number }[] = [];
  userOptions: { label: string; value: number }[] = [];

  showTaskDialog = false;
  taskError = '';
  newTask: CreateTaskDto = { title: '', priority: 'Medium', assignedToUserId: 0 };
  priorityOptions = [
    { label: 'Low', value: 'Low' },
    { label: 'Medium', value: 'Medium' },
    { label: 'High', value: 'High' },
    { label: 'Critical', value: 'Critical' },
  ];

  constructor(
    private route: ActivatedRoute,
    private location: Location,
    private workflowService: WorkflowService,
    private userService: UserService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService
  ) {}

  ngOnInit(): void {
    this.acquisitionId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadLead();
    this.loadStages();
    this.loadUsers();
  }

  loadLead(): void {
    this.loadingLead = true;
    this.workflowService.getAcquiredLead(this.acquisitionId).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.lead = res.data;
          this.selectedStageId = res.data.pipelineStageId ?? null;
        } else {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Lead not found' });
        }
        this.loadingLead = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load lead' });
        this.loadingLead = false;
      },
    });
  }

  loadStages(): void {
    this.workflowService.getPipelineStages().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.stages = res.data;
          this.stageOptions = res.data.map((s) => ({ label: s.stageName, value: s.stageId }));
        }
      },
    });
  }

  loadUsers(): void {
    this.userService.getAll().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.users = res.data;
          this.userOptions = res.data.map((u) => ({
            label: u.fullName,
            value: u.id,
          }));
        }
      },
    });
  }

  loadTasks(): void {
    this.loadingTasks = true;
    this.workflowService.getTasks(this.acquisitionId).subscribe({
      next: (res) => {
        this.tasks = res.data ?? [];
        this.loadingTasks = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load tasks' });
        this.loadingTasks = false;
      },
    });
  }

  loadActivities(): void {
    this.loadingActivities = true;
    this.workflowService.getActivities(this.acquisitionId).subscribe({
      next: (res) => {
        this.activities = res.data ?? [];
        this.loadingActivities = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load activities' });
        this.loadingActivities = false;
      },
    });
  }

  onTabChange(index: number): void {
    if (index === 1 && this.tasks.length === 0 && !this.loadingTasks) {
      this.loadTasks();
    }
    if (index === 2 && this.activities.length === 0 && !this.loadingActivities) {
      this.loadActivities();
    }
  }

  onStageChange(): void {
    if (this.selectedStageId == null) return;
    this.workflowService.moveToStage(this.acquisitionId, this.selectedStageId).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.lead = res.data;
          this.messageService.add({ severity: 'success', summary: 'Stage Updated', detail: `Moved to ${res.data.pipelineStageName}` });
        } else {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Stage update failed' });
        }
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to update stage' });
      },
    });
  }

  openTaskDialog(): void {
    this.newTask = { title: '', priority: 'Medium', assignedToUserId: this.users[0]?.id ?? 0 };
    this.taskError = '';
    this.showTaskDialog = true;
  }

  saveTask(): void {
    if (!this.newTask.title.trim()) {
      this.taskError = 'Title is required.';
      return;
    }
    this.taskError = '';
    this.workflowService.createTask(this.acquisitionId, this.newTask).subscribe({
      next: (res) => {
        if (res.success) {
          this.showTaskDialog = false;
          this.loadTasks();
          this.messageService.add({ severity: 'success', summary: 'Task Created', detail: this.newTask.title });
        } else {
          this.taskError = res.message || 'Failed to create task.';
        }
      },
      error: (err) => {
        this.taskError = err.error?.message || 'Failed to create task.';
      },
    });
  }

  completeTask(task: TaskResponseDto): void {
    this.workflowService.completeTask(task.taskId).subscribe({
      next: (res) => {
        if (res.success) {
          this.loadTasks();
          this.messageService.add({ severity: 'success', summary: 'Task Completed', detail: task.title });
        }
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to complete task' });
      },
    });
  }

  confirmDeleteTask(task: TaskResponseDto): void {
    this.confirmationService.confirm({
      message: `Delete task "${task.title}"?`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.workflowService.deleteTask(task.taskId).subscribe({
          next: () => {
            this.loadTasks();
            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Task removed' });
          },
          error: () => {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete task' });
          },
        });
      },
    });
  }

  getTaskPrioritySeverity(priority: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (priority) {
      case 'Critical': return 'danger';
      case 'High': return 'warn';
      case 'Medium': return 'info';
      default: return 'secondary';
    }
  }

  getTaskStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
      case 'Done': return 'success';
      case 'InProgress': return 'warn';
      default: return 'secondary';
    }
  }

  getStageSeverity(stage: AcquiredLeadResponseDto): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    const s = this.stages.find(st => st.stageId === stage.pipelineStageId);
    if (!s) return 'secondary';
    if (s.isWon) return 'success';
    if (s.isLost) return 'danger';
    return 'info';
  }

  goBack(): void {
    this.location.back();
  }
}
```

- [ ] **Step 2: Verify `User` model fields**

`core/models/user.model.ts` exposes `id: number` and `fullName: string` (not separate firstName/lastName). The `loadUsers()` method in this component already uses `u.id` and `u.fullName` — no changes needed.

- [ ] **Step 3: Create `lead-detail.component.html`**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.html -->

<p-toast />
<p-confirmDialog />

@if (loadingLead) {
  <div class="lead-detail-loading">
    <p-skeleton width="100%" height="3rem" styleClass="mb-3" />
    <p-skeleton width="100%" height="12rem" />
  </div>
}

@if (!loadingLead && lead) {
  <div class="lead-detail">

    <!-- Header -->
    <div class="page-header">
      <p-button icon="pi pi-arrow-left" [text]="true" severity="secondary" (onClick)="goBack()" />
      <div class="header-info">
        <h2>{{ lead.firstName }} {{ lead.lastName }}</h2>
        @if (lead.title) {
          <span class="lead-title">{{ lead.title }}</span>
        }
      </div>
      @if (lead.pipelineStageName) {
        <p-tag [value]="lead.pipelineStageName" [severity]="getStageSeverity(lead)" />
      }
    </div>

    <!-- Tabs -->
    <p-tabs [value]="0" (valueChange)="onTabChange($event)">

      <!-- Tab 0: Overview -->
      <p-tabpanel header="Overview" [value]="0">
        <p-card>
          <div class="overview-grid">
            <div class="overview-field">
              <span class="field-label">Email</span>
              <span class="field-value">{{ lead.email || '—' }}</span>
            </div>
            <div class="overview-field">
              <span class="field-label">Phone</span>
              <span class="field-value">{{ lead.phone || '—' }}</span>
            </div>
            <div class="overview-field">
              <span class="field-label">Title</span>
              <span class="field-value">{{ lead.title || '—' }}</span>
            </div>
            <div class="overview-field">
              <span class="field-label">Owner</span>
              <span class="field-value">{{ lead.ownerName || '—' }}</span>
            </div>
            <div class="overview-field">
              <span class="field-label">Pipeline Stage</span>
              <span class="field-value">{{ lead.pipelineStageName || 'Unassigned' }}</span>
            </div>
            <div class="overview-field">
              <span class="field-label">Acquired</span>
              <span class="field-value">{{ lead.acquiredAt | date:'medium' }}</span>
            </div>
          </div>
        </p-card>
      </p-tabpanel>

      <!-- Tab 1: Pipeline & Tasks -->
      <p-tabpanel header="Pipeline & Tasks" [value]="1">
        <!-- Stage selector -->
        <div class="stage-row">
          <label class="stage-label">Pipeline Stage</label>
          <p-select
            [(ngModel)]="selectedStageId"
            [options]="stageOptions"
            placeholder="Select stage"
            (onChange)="onStageChange()"
          />
        </div>

        <!-- Tasks -->
        <div class="tasks-header">
          <h3>Tasks</h3>
          <p-button label="Add Task" icon="pi pi-plus" size="small" (onClick)="openTaskDialog()" />
        </div>

        @if (loadingTasks) {
          <p-skeleton width="100%" height="8rem" />
        } @else {
          <p-table
            [value]="tasks"
            styleClass="p-datatable-sm p-datatable-striped"
          >
            <ng-template #header>
              <tr>
                <th>Title</th>
                <th>Priority</th>
                <th>Due Date</th>
                <th>Status</th>
                <th>Assigned To</th>
                <th>Actions</th>
              </tr>
            </ng-template>
            <ng-template #body let-task>
              <tr>
                <td>{{ task.title }}</td>
                <td>
                  <p-tag [value]="task.priority" [severity]="getTaskPrioritySeverity(task.priority)" />
                </td>
                <td>{{ task.dueDate ? (task.dueDate | date:'shortDate') : '—' }}</td>
                <td>
                  <p-tag [value]="task.status" [severity]="getTaskStatusSeverity(task.status)" />
                </td>
                <td>{{ task.assignedToName || '—' }}</td>
                <td>
                  @if (task.status !== 'Done') {
                    <p-button
                      icon="pi pi-check"
                      severity="success"
                      [rounded]="true"
                      [text]="true"
                      pTooltip="Complete"
                      (onClick)="completeTask(task)"
                    />
                  }
                  <p-button
                    icon="pi pi-trash"
                    severity="danger"
                    [rounded]="true"
                    [text]="true"
                    pTooltip="Delete"
                    (onClick)="confirmDeleteTask(task)"
                  />
                </td>
              </tr>
            </ng-template>
            <ng-template #emptymessage>
              <tr>
                <td colspan="6" class="text-center">No tasks yet. Add one above.</td>
              </tr>
            </ng-template>
          </p-table>
        }
      </p-tabpanel>

      <!-- Tab 2: Activity Log -->
      <p-tabpanel header="Activity Log" [value]="2">
        @if (loadingActivities) {
          <p-skeleton width="100%" height="10rem" />
        } @else {
          <p-table
            [value]="activities"
            styleClass="p-datatable-sm p-datatable-striped"
          >
            <ng-template #header>
              <tr>
                <th>Type</th>
                <th>Change</th>
                <th>Notes</th>
                <th>User</th>
                <th>Date</th>
              </tr>
            </ng-template>
            <ng-template #body let-activity>
              <tr>
                <td>{{ activity.activityType }}</td>
                <td>
                  @if (activity.oldValue || activity.newValue) {
                    <span class="change-old">{{ activity.oldValue || '—' }}</span>
                    <i class="pi pi-arrow-right change-arrow"></i>
                    <span class="change-new">{{ activity.newValue || '—' }}</span>
                  } @else {
                    —
                  }
                </td>
                <td>{{ activity.notes || '—' }}</td>
                <td>{{ activity.userName || '—' }}</td>
                <td>{{ activity.createdAt | date:'short' }}</td>
              </tr>
            </ng-template>
            <ng-template #emptymessage>
              <tr>
                <td colspan="5" class="text-center">No activity recorded yet.</td>
              </tr>
            </ng-template>
          </p-table>
        }
      </p-tabpanel>

    </p-tabs>
  </div>
}

<!-- Create Task Dialog -->
<p-dialog
  header="Add Task"
  [(visible)]="showTaskDialog"
  [modal]="true"
  [style]="{ width: '500px' }"
>
  @if (taskError) {
    <div class="task-error">{{ taskError }}</div>
  }
  <div class="task-form">
    <div class="field">
      <label>Title *</label>
      <input type="text" pInputText [(ngModel)]="newTask.title" class="w-full" placeholder="Task title" />
    </div>
    <div class="field">
      <label>Description</label>
      <textarea pTextarea [(ngModel)]="newTask.description" rows="3" class="w-full" placeholder="Optional description"></textarea>
    </div>
    <div class="field">
      <label>Due Date</label>
      <p-datepicker [(ngModel)]="newTask.dueDate" [showIcon]="true" dateFormat="yy-mm-dd" styleClass="w-full" />
    </div>
    <div class="field">
      <label>Priority</label>
      <p-select [(ngModel)]="newTask.priority" [options]="priorityOptions" styleClass="w-full" />
    </div>
    <div class="field">
      <label>Assigned To</label>
      <p-select [(ngModel)]="newTask.assignedToUserId" [options]="userOptions" styleClass="w-full" />
    </div>
  </div>
  <ng-template #footer>
    <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showTaskDialog = false" />
    <p-button label="Create Task" icon="pi pi-check" (onClick)="saveTask()" />
  </ng-template>
</p-dialog>
```

- [ ] **Step 4: Create `lead-detail.component.scss`**

```scss
// frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.scss

.lead-detail-loading {
  padding: 1.5rem;
}

.lead-detail {
  padding: 1.5rem;
}

.page-header {
  display: flex;
  align-items: center;
  gap: 1rem;
  margin-bottom: 1.5rem;

  .header-info {
    flex: 1;

    h2 {
      margin: 0;
      font-size: 1.5rem;
    }

    .lead-title {
      color: var(--text-color-secondary);
      font-size: 0.9rem;
    }
  }
}

.overview-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
  gap: 1.25rem;
}

.overview-field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;

  .field-label {
    font-size: 0.8rem;
    color: var(--text-color-secondary);
    text-transform: uppercase;
    letter-spacing: 0.05em;
  }

  .field-value {
    font-size: 1rem;
    font-weight: 500;
  }
}

.stage-row {
  display: flex;
  align-items: center;
  gap: 1rem;
  margin-bottom: 1.5rem;

  .stage-label {
    font-weight: 600;
    white-space: nowrap;
  }
}

.tasks-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 0.75rem;

  h3 {
    margin: 0;
  }
}

.change-old { color: var(--red-400); }
.change-new { color: var(--green-500); font-weight: 500; }
.change-arrow { margin: 0 0.4rem; color: var(--text-color-secondary); }

.task-error {
  color: var(--red-500);
  margin-bottom: 0.75rem;
  font-size: 0.9rem;
}

.task-form .field {
  margin-bottom: 1rem;

  label {
    display: block;
    font-weight: 600;
    margin-bottom: 0.35rem;
    font-size: 0.9rem;
  }
}
```

- [ ] **Step 5: Verify PrimeNG `p-tabs` import name**

PrimeNG 20 uses `TabsModule` from `'primeng/tabs'` and the elements are `<p-tabs>` / `<p-tabpanel>`. If the build errors on `TabsModule`, check the PrimeNG 20 docs — it may be named `TabViewModule` from `'primeng/tabview'` with `<p-tabView>` / `<p-tabPanel>`. Use whichever is correct for the installed version.

- [ ] **Step 6: Build check**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration=development 2>&1 | tail -20
```

Expected: `Application bundle generation complete.` (or zero TS errors).

- [ ] **Step 7: Commit**

```bash
git add src/app/features/lead-center/components/lead-detail/
git commit -m "feat: add LeadDetailComponent with Overview/Tasks/Activity tabs"
```

---

## Task 4: Pipeline Kanban Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.scss`

- [ ] **Step 1: Create `pipeline-kanban.component.ts`**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.ts

import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { CdkDragDrop, DragDropModule, moveItemInArray, transferArrayItem } from '@angular/cdk/drag-drop';
import { CardModule } from 'primeng/card';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ButtonModule } from 'primeng/button';
import { MessageService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { AcquiredLeadResponseDto, PipelineStageResponseDto } from '../../../../core/models/workflow.model';

export interface KanbanColumn {
  stageId: number | null;
  stageName: string;
  color: string;
  isWon: boolean;
  isLost: boolean;
  leads: AcquiredLeadResponseDto[];
}

@Component({
  selector: 'app-pipeline-kanban',
  standalone: true,
  imports: [
    CommonModule,
    DragDropModule,
    CardModule,
    SkeletonModule,
    TagModule,
    ToastModule,
    ButtonModule,
  ],
  providers: [MessageService],
  templateUrl: './pipeline-kanban.component.html',
  styleUrl: './pipeline-kanban.component.scss',
})
export class PipelineKanbanComponent implements OnInit {
  columns: KanbanColumn[] = [];
  loading = true;

  constructor(
    private workflowService: WorkflowService,
    private router: Router,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadBoard();
  }

  loadBoard(): void {
    this.loading = true;
    let stages: PipelineStageResponseDto[] = [];
    let leads: AcquiredLeadResponseDto[] = [];
    let stagesLoaded = false;
    let leadsLoaded = false;

    const tryBuild = () => {
      if (stagesLoaded && leadsLoaded) {
        this.buildColumns(stages, leads);
        this.loading = false;
      }
    };

    this.workflowService.getPipelineStages().subscribe({
      next: (res) => {
        stages = res.data ?? [];
        stagesLoaded = true;
        tryBuild();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load pipeline stages' });
        this.loading = false;
      },
    });

    this.workflowService.getAcquiredLeads(1, 200).subscribe({
      next: (res) => {
        leads = res.data?.items ?? [];
        leadsLoaded = true;
        tryBuild();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load acquired leads' });
        this.loading = false;
      },
    });
  }

  buildColumns(stages: PipelineStageResponseDto[], leads: AcquiredLeadResponseDto[]): void {
    const sorted = [...stages].sort((a, b) => a.displayOrder - b.displayOrder);

    // Unassigned column first
    this.columns = [
      {
        stageId: null,
        stageName: 'Unassigned',
        color: '#94a3b8',
        isWon: false,
        isLost: false,
        leads: leads.filter(l => l.pipelineStageId == null),
      },
      ...sorted.map(s => ({
        stageId: s.stageId,
        stageName: s.stageName,
        color: s.color || '#6366f1',
        isWon: s.isWon,
        isLost: s.isLost,
        leads: leads.filter(l => l.pipelineStageId === s.stageId),
      })),
    ];
  }

  getConnectedLists(): string[] {
    return this.columns.map((_, i) => `column-${i}`);
  }

  onDrop(event: CdkDragDrop<AcquiredLeadResponseDto[]>, targetColumn: KanbanColumn): void {
    if (event.previousContainer === event.container) {
      moveItemInArray(event.container.data, event.previousIndex, event.currentIndex);
      return;
    }

    const lead = event.previousContainer.data[event.previousIndex];
    const targetStageId = targetColumn.stageId;

    if (targetStageId == null) {
      this.messageService.add({ severity: 'warn', summary: 'Cannot Move', detail: 'Cannot move lead to Unassigned via drag. Use Lead Detail.' });
      return;
    }

    // Optimistic UI update
    transferArrayItem(
      event.previousContainer.data,
      event.container.data,
      event.previousIndex,
      event.currentIndex
    );

    const prevStageId = lead.pipelineStageId;
    lead.pipelineStageId = targetStageId;
    lead.pipelineStageName = targetColumn.stageName;

    this.workflowService.moveToStage(lead.acquisitionId, targetStageId).subscribe({
      next: (res) => {
        if (!res.success) {
          // Revert
          this.revertMove(event, lead, prevStageId);
          this.messageService.add({ severity: 'error', summary: 'Move Failed', detail: res.message || 'Could not update stage' });
        }
      },
      error: () => {
        // Revert
        this.revertMove(event, lead, prevStageId);
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to move lead to new stage' });
      },
    });
  }

  private revertMove(
    event: CdkDragDrop<AcquiredLeadResponseDto[]>,
    lead: AcquiredLeadResponseDto,
    prevStageId: number | undefined
  ): void {
    const targetArr = event.container.data;
    const sourceArr = event.previousContainer.data;
    const movedIndex = targetArr.indexOf(lead);
    if (movedIndex > -1) {
      targetArr.splice(movedIndex, 1);
      sourceArr.splice(event.previousIndex, 0, lead);
      lead.pipelineStageId = prevStageId;
    }
  }

  getColumnSeverity(col: KanbanColumn): 'success' | 'danger' | 'secondary' {
    if (col.isWon) return 'success';
    if (col.isLost) return 'danger';
    return 'secondary';
  }

  openLead(lead: AcquiredLeadResponseDto): void {
    this.router.navigate(['/lead-center/leads', lead.acquisitionId]);
  }
}
```

- [ ] **Step 2: Create `pipeline-kanban.component.html`**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.html -->

<p-toast />

<div class="kanban-page">
  <div class="page-header">
    <h2>Pipeline</h2>
  </div>

  @if (loading) {
    <div class="kanban-loading">
      @for (i of [1, 2, 3, 4]; track i) {
        <p-skeleton width="260px" height="400px" borderRadius="12px" />
      }
    </div>
  } @else {
    <div class="kanban-board" cdkDropListGroup>
      @for (col of columns; track col.stageId; let i = $index) {
        <div class="kanban-column">
          <div class="column-header" [style.borderTopColor]="col.color">
            <span class="column-name">{{ col.stageName }}</span>
            <span class="column-count">{{ col.leads.length }}</span>
          </div>

          <div
            class="column-drop-zone"
            [id]="'column-' + i"
            cdkDropList
            [cdkDropListData]="col.leads"
            [cdkDropListConnectedTo]="getConnectedLists()"
            (cdkDropListDropped)="onDrop($event, col)"
          >
            @for (lead of col.leads; track lead.acquisitionId) {
              <div class="lead-card" cdkDrag (click)="openLead(lead)">
                <div class="card-drag-handle" cdkDragHandle>
                  <i class="pi pi-bars"></i>
                </div>
                <div class="card-body">
                  <div class="card-name">{{ lead.firstName }} {{ lead.lastName }}</div>
                  @if (lead.title) {
                    <div class="card-title">{{ lead.title }}</div>
                  }
                  <div class="card-meta">
                    <span class="card-owner">{{ lead.ownerName }}</span>
                    <span class="card-date">{{ lead.acquiredAt | date:'shortDate' }}</span>
                  </div>
                </div>
              </div>
            }

            @if (col.leads.length === 0) {
              <div class="empty-column">Drop leads here</div>
            }
          </div>
        </div>
      }
    </div>
  }
</div>
```

- [ ] **Step 3: Create `pipeline-kanban.component.scss`**

```scss
// frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.scss

.kanban-page {
  padding: 1.5rem;
  height: 100%;
}

.page-header {
  margin-bottom: 1.5rem;

  h2 { margin: 0; }
}

.kanban-loading {
  display: flex;
  gap: 1rem;
  overflow-x: auto;
}

.kanban-board {
  display: flex;
  gap: 1rem;
  overflow-x: auto;
  align-items: flex-start;
  min-height: calc(100vh - 160px);
  padding-bottom: 1rem;
}

.kanban-column {
  flex: 0 0 260px;
  background: var(--surface-card);
  border-radius: 12px;
  overflow: hidden;
  box-shadow: 0 1px 3px rgba(0,0,0,0.08);
}

.column-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0.75rem 1rem;
  border-top: 4px solid;
  background: var(--surface-ground);

  .column-name {
    font-weight: 600;
    font-size: 0.9rem;
  }

  .column-count {
    background: var(--surface-border);
    border-radius: 99px;
    padding: 0.15rem 0.6rem;
    font-size: 0.8rem;
    font-weight: 600;
  }
}

.column-drop-zone {
  min-height: 100px;
  padding: 0.5rem;
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.lead-card {
  background: var(--surface-overlay);
  border-radius: 8px;
  border: 1px solid var(--surface-border);
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
  padding: 0.75rem;
  cursor: pointer;
  transition: box-shadow 0.15s, transform 0.15s;

  &:hover {
    box-shadow: 0 4px 12px rgba(0,0,0,0.12);
    transform: translateY(-1px);
  }

  &.cdk-drag-placeholder {
    opacity: 0.3;
    border: 2px dashed var(--primary-color);
  }

  &.cdk-drag-animating {
    transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
  }
}

.card-drag-handle {
  cursor: grab;
  color: var(--text-color-secondary);
  padding-top: 2px;
  font-size: 0.8rem;

  &:active { cursor: grabbing; }
}

.card-body {
  flex: 1;
  min-width: 0;
}

.card-name {
  font-weight: 600;
  font-size: 0.9rem;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.card-title {
  font-size: 0.8rem;
  color: var(--text-color-secondary);
  margin-top: 0.15rem;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.card-meta {
  display: flex;
  justify-content: space-between;
  margin-top: 0.5rem;
  font-size: 0.75rem;
  color: var(--text-color-secondary);
}

.empty-column {
  text-align: center;
  padding: 1.5rem 0.5rem;
  color: var(--text-color-secondary);
  font-size: 0.85rem;
  border: 2px dashed var(--surface-border);
  border-radius: 8px;
}

.cdk-drop-list-dragging .lead-card:not(.cdk-drag-placeholder) {
  transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
}
```

- [ ] **Step 4: Build check**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration=development 2>&1 | tail -20
```

Expected: `Application bundle generation complete.`

- [ ] **Step 5: Commit**

```bash
git add src/app/features/lead-center/components/pipeline-kanban/
git commit -m "feat: add PipelineKanbanComponent with CDK drag-and-drop"
```

---

## Task 5: Unassigned Pool Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.scss`

- [ ] **Step 1: Create `unassigned-pool.component.ts`**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.ts

import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { AcquiredLeadResponseDto, PipelineStageResponseDto } from '../../../../core/models/workflow.model';

@Component({
  selector: 'app-unassigned-pool',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    SelectModule,
    SkeletonModule,
    ToastModule,
  ],
  providers: [MessageService],
  templateUrl: './unassigned-pool.component.html',
  styleUrl: './unassigned-pool.component.scss',
})
export class UnassignedPoolComponent implements OnInit {
  leads: AcquiredLeadResponseDto[] = [];
  stages: PipelineStageResponseDto[] = [];
  stageOptions: { label: string; value: number }[] = [];
  selectedStages: { [acquisitionId: number]: number | null } = {};
  loading = true;

  constructor(
    private workflowService: WorkflowService,
    private router: Router,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadStages();
    this.loadUnassigned();
  }

  loadStages(): void {
    this.workflowService.getPipelineStages().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.stages = res.data.filter(s => !s.isWon && !s.isLost);
          this.stageOptions = this.stages.map(s => ({ label: s.stageName, value: s.stageId }));
        }
      },
    });
  }

  loadUnassigned(): void {
    this.loading = true;
    this.workflowService.getAcquiredLeads(1, 200).subscribe({
      next: (res) => {
        this.leads = (res.data?.items ?? []).filter(l => l.pipelineStageId == null);
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
        this.loading = false;
      },
    });
  }

  assignStage(lead: AcquiredLeadResponseDto): void {
    const stageId = this.selectedStages[lead.acquisitionId];
    if (!stageId) return;
    this.workflowService.moveToStage(lead.acquisitionId, stageId).subscribe({
      next: (res) => {
        if (res.success) {
          this.leads = this.leads.filter(l => l.acquisitionId !== lead.acquisitionId);
          this.messageService.add({ severity: 'success', summary: 'Stage Assigned', detail: `Moved to ${res.data?.pipelineStageName}` });
        } else {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message });
        }
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to assign stage' });
      },
    });
  }

  viewLead(lead: AcquiredLeadResponseDto): void {
    this.router.navigate(['/lead-center/leads', lead.acquisitionId]);
  }
}
```

- [ ] **Step 2: Create `unassigned-pool.component.html`**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.html -->

<p-toast />

<div class="unassigned-page">
  <div class="page-header">
    <h2>Unassigned Pool</h2>
    <span class="subtitle">Acquired leads not yet placed in a pipeline stage</span>
  </div>

  @if (loading) {
    <p-skeleton width="100%" height="12rem" />
  } @else {
    <p-table [value]="leads" styleClass="p-datatable-striped">
      <ng-template #header>
        <tr>
          <th>Name</th>
          <th>Email</th>
          <th>Owner</th>
          <th>Acquired</th>
          <th>Assign Stage</th>
          <th>Actions</th>
        </tr>
      </ng-template>
      <ng-template #body let-lead>
        <tr>
          <td>{{ lead.firstName }} {{ lead.lastName }}</td>
          <td>{{ lead.email || '—' }}</td>
          <td>{{ lead.ownerName || '—' }}</td>
          <td>{{ lead.acquiredAt | date:'shortDate' }}</td>
          <td>
            <div class="stage-assign-row">
              <p-select
                [(ngModel)]="selectedStages[lead.acquisitionId]"
                [options]="stageOptions"
                placeholder="Pick stage"
                styleClass="stage-select"
              />
              <p-button
                icon="pi pi-check"
                severity="success"
                size="small"
                [disabled]="!selectedStages[lead.acquisitionId]"
                (onClick)="assignStage(lead)"
              />
            </div>
          </td>
          <td>
            <p-button
              icon="pi pi-eye"
              [text]="true"
              severity="info"
              pTooltip="View Lead"
              (onClick)="viewLead(lead)"
            />
          </td>
        </tr>
      </ng-template>
      <ng-template #emptymessage>
        <tr>
          <td colspan="6" class="text-center">No unassigned leads. All leads are placed in pipeline stages.</td>
        </tr>
      </ng-template>
    </p-table>
  }
</div>
```

- [ ] **Step 3: Create `unassigned-pool.component.scss`**

```scss
// frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.scss

.unassigned-page {
  padding: 1.5rem;
}

.page-header {
  margin-bottom: 1.5rem;

  h2 { margin: 0 0 0.25rem; }

  .subtitle {
    color: var(--text-color-secondary);
    font-size: 0.9rem;
  }
}

.stage-assign-row {
  display: flex;
  align-items: center;
  gap: 0.5rem;

  .stage-select {
    min-width: 160px;
  }
}
```

- [ ] **Step 4: Build check**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration=development 2>&1 | tail -20
```

Expected: `Application bundle generation complete.`

- [ ] **Step 5: Commit**

```bash
git add src/app/features/lead-center/components/unassigned-pool/
git commit -m "feat: add UnassignedPoolComponent"
```

---

## Task 6: Lost & Archived Component

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.scss`

- [ ] **Step 1: Create `lost-archived.component.ts`**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.ts

import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { AcquiredLeadResponseDto, PipelineStageResponseDto } from '../../../../core/models/workflow.model';

@Component({
  selector: 'app-lost-archived',
  standalone: true,
  imports: [
    CommonModule,
    TableModule,
    ButtonModule,
    TagModule,
    SkeletonModule,
    ToastModule,
  ],
  providers: [MessageService],
  templateUrl: './lost-archived.component.html',
  styleUrl: './lost-archived.component.scss',
})
export class LostArchivedComponent implements OnInit {
  leads: AcquiredLeadResponseDto[] = [];
  wonLostStageIds = new Set<number>();
  loading = true;

  constructor(
    private workflowService: WorkflowService,
    private router: Router,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    let stages: PipelineStageResponseDto[] = [];
    let allLeads: AcquiredLeadResponseDto[] = [];
    let stagesLoaded = false;
    let leadsLoaded = false;

    const tryFilter = () => {
      if (stagesLoaded && leadsLoaded) {
        this.wonLostStageIds = new Set(
          stages.filter(s => s.isWon || s.isLost).map(s => s.stageId)
        );
        this.leads = allLeads.filter(
          l => l.pipelineStageId != null && this.wonLostStageIds.has(l.pipelineStageId)
        );
        this.loading = false;
      }
    };

    this.workflowService.getPipelineStages().subscribe({
      next: (res) => {
        stages = res.data ?? [];
        stagesLoaded = true;
        tryFilter();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load stages' });
        this.loading = false;
      },
    });

    this.workflowService.getAcquiredLeads(1, 200).subscribe({
      next: (res) => {
        allLeads = res.data?.items ?? [];
        leadsLoaded = true;
        tryFilter();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
        this.loading = false;
      },
    });
  }

  getStageSeverity(lead: AcquiredLeadResponseDto): 'success' | 'danger' | 'secondary' {
    // Determine won vs lost by stageName convention (stageName contains "Won" or "Lost")
    const name = lead.pipelineStageName?.toLowerCase() ?? '';
    if (name.includes('won')) return 'success';
    if (name.includes('lost')) return 'danger';
    return 'secondary';
  }

  viewLead(lead: AcquiredLeadResponseDto): void {
    this.router.navigate(['/lead-center/leads', lead.acquisitionId]);
  }
}
```

- [ ] **Step 2: Create `lost-archived.component.html`**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.html -->

<p-toast />

<div class="archived-page">
  <div class="page-header">
    <h2>Lost & Archived</h2>
    <span class="subtitle">Leads in Won or Lost pipeline stages</span>
  </div>

  @if (loading) {
    <p-skeleton width="100%" height="12rem" />
  } @else {
    <p-table [value]="leads" styleClass="p-datatable-striped">
      <ng-template #header>
        <tr>
          <th>Name</th>
          <th>Email</th>
          <th>Stage</th>
          <th>Owner</th>
          <th>Acquired</th>
          <th>Actions</th>
        </tr>
      </ng-template>
      <ng-template #body let-lead>
        <tr>
          <td>{{ lead.firstName }} {{ lead.lastName }}</td>
          <td>{{ lead.email || '—' }}</td>
          <td>
            <p-tag [value]="lead.pipelineStageName || ''" [severity]="getStageSeverity(lead)" />
          </td>
          <td>{{ lead.ownerName || '—' }}</td>
          <td>{{ lead.acquiredAt | date:'shortDate' }}</td>
          <td>
            <p-button
              icon="pi pi-eye"
              [text]="true"
              severity="info"
              pTooltip="View Lead"
              (onClick)="viewLead(lead)"
            />
          </td>
        </tr>
      </ng-template>
      <ng-template #emptymessage>
        <tr>
          <td colspan="6" class="text-center">No won or lost leads yet.</td>
        </tr>
      </ng-template>
    </p-table>
  }
</div>
```

- [ ] **Step 3: Create `lost-archived.component.scss`**

```scss
// frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/lost-archived.component.scss

.archived-page {
  padding: 1.5rem;
}

.page-header {
  margin-bottom: 1.5rem;

  h2 { margin: 0 0 0.25rem; }

  .subtitle {
    color: var(--text-color-secondary);
    font-size: 0.9rem;
  }
}
```

- [ ] **Step 4: Build check**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration=development 2>&1 | tail -20
```

Expected: `Application bundle generation complete.`

- [ ] **Step 5: Commit**

```bash
git add src/app/features/lead-center/components/lost-archived/
git commit -m "feat: add LostArchivedComponent"
```

---

## Task 7: Route Wiring

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts`

- [ ] **Step 1: Read the current `lead-center.routes.ts`**

Current content (for reference):
```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const LEAD_CENTER_ROUTES: Routes = [
  {
    path: 'search',
    loadComponent: () => import('../leads/components/lead-list/lead-list.component').then(m => m.LeadListComponent)
  },
  {
    path: 'pipeline',
    component: ComingSoonComponent,
    data: { title: 'My Active Pipeline' }
  },
  {
    path: 'unassigned',
    component: ComingSoonComponent,
    data: { title: 'Unassigned Pool' }
  },
  {
    path: 'tasks',
    component: ComingSoonComponent,
    data: { title: 'Task Scheduler' }
  },
  {
    path: 'archived',
    component: ComingSoonComponent,
    data: { title: 'Lost & Archived' }
  },
  { path: '', redirectTo: 'search', pathMatch: 'full' }
];
```

- [ ] **Step 2: Replace `lead-center.routes.ts` with wired routes**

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
    path: 'tasks',
    component: ComingSoonComponent,
    data: { title: 'Task Scheduler' }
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

- [ ] **Step 3: Final build check**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration=development 2>&1 | tail -20
```

Expected: `Application bundle generation complete.`

- [ ] **Step 4: Manual smoke test**

Start the dev server:
```bash
npx ng serve
```

Verify each route loads without console errors:
1. Navigate to `/lead-center/pipeline` → Kanban board renders (columns visible even if empty)
2. Navigate to `/lead-center/unassigned` → Table renders
3. Navigate to `/lead-center/archived` → Table renders
4. Navigate to `/lead-center/leads/1` (use a real acquisitionId from your DB) → Tabbed detail renders with Overview data

- [ ] **Step 5: Commit**

```bash
git add src/app/features/lead-center/lead-center.routes.ts
git commit -m "feat: wire Lead Center routes — pipeline, unassigned, archived, lead detail"
```

---

## Self-Review Checklist (for agentic worker)

Before marking this plan complete:

- [ ] `workflow.model.ts` — all interfaces match `WorkflowDto.cs` field names (camelCase in TS, PascalCase in C#)
- [ ] `WorkflowService` — all method URLs match `WorkflowController` route attributes exactly
- [ ] `LeadDetailComponent` — `User` model uses `id` and `fullName` (confirmed from `user.model.ts`) — `loadUsers()` uses `u.fullName` correctly
- [ ] `PipelineKanbanComponent` — `getConnectedLists()` returns `column-0`, `column-1`, etc. matching the `[id]` bindings in the template
- [ ] `LostArchivedComponent` — parallel HTTP calls use the `tryFilter()` closure pattern (same as `PipelineKanbanComponent.loadBoard()`)
- [ ] All four new components are `standalone: true`
- [ ] All imports are from `primeng/<module>` (not `primeng/api` for UI components)
- [ ] All templates use `@if` / `@for` control flow (not `*ngIf` / `*ngFor`)
- [ ] Build passes with zero TypeScript errors before each commit
