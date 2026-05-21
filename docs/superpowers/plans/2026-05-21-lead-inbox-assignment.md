# Lead Inbox & Admin Assignment — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make imported leads truly unassigned (`OwnerId = null`), add a Lead Inbox screen where admins can see all ownerless leads and bulk-assign them to team members, and notify the assignee on assignment.

**Architecture:** Six backend tasks (entity change + migration, import fix, search extension, bulk-assign service + controller, notification wiring, menu seed) followed by three frontend tasks (model + service, component, routing). All tasks are independent except Task 3 (search extension) which must precede Task 8 (frontend component).

**Tech Stack:** ASP.NET Core 10, EF Core (Code First migrations), Angular 19 standalone components, PrimeNG v20 Table with row selection, RxJS

---

## File Map

| File | Action | What changes |
|---|---|---|
| `EliteLeads.Core/Entities/Lead.cs` | Modify | `OwnerId: long` → `long?`; `Owner` nav prop → nullable |
| `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs` | Modify | FK `OwnerId` already `ClientSetNull` — no change needed; index survives |
| `EliteLeads.API/Migrations/` | Create | `dotnet ef migrations add MakeLeadOwnerIdNullable` |
| `EliteLeads.Application/DTOs/LeadDto.cs` | Modify | Add `UnassignedOnly?: bool` to `LeadSearchDto`; add `BulkAssignDto` |
| `EliteLeads.Application/Interfaces/ILeadService.cs` | Modify | Add `BulkAssignAsync` signature |
| `EliteLeads.Application/Services/LeadService.cs` | Modify | Inject `INotificationService`; add `UnassignedOnly` filter; implement `BulkAssignAsync`; add notification to `AssignOwnerAsync` |
| `EliteLeads.API/Controllers/LeadsController.cs` | Modify | Add `POST /api/leads/bulk-assign` |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Modify | Add `EnsureLeadInboxMenuAsync` helper + call it from `SeedAsync` |
| `frontend/.../core/models/lead.model.ts` | Modify | Add `unassignedOnly?: boolean` to `LeadSearchParams` |
| `frontend/.../core/services/lead.service.ts` | Modify | Add `unassignedOnly` param serialisation; add `bulkAssign(dto)` method |
| `frontend/.../features/leads/components/unassigned-leads/unassigned-leads.component.ts` | Create | Component logic |
| `frontend/.../features/leads/components/unassigned-leads/unassigned-leads.component.html` | Create | Table with row selection, bulk assign bar |
| `frontend/.../features/leads/components/unassigned-leads/unassigned-leads.component.scss` | Create | Minimal layout styles |
| `frontend/.../features/leads/leads.routes.ts` | Modify | Add `/inbox` route |

Base frontend path: `frontend/eliteleads-ui/src/app`

---

## Task 1: Make Lead.OwnerId Nullable + Migration

**Files:**
- Modify: `EliteLeads.Core/Entities/Lead.cs` line 26 and 89
- Run: `dotnet ef migrations add`

- [ ] **Step 1: Update the Lead entity**

In `EliteLeads.Core/Entities/Lead.cs`, change:
```csharp
// line 26 — was: public long OwnerId { get; set; }
public long? OwnerId { get; set; }
```

And on the navigation property (line 89), change:
```csharp
// was: public virtual ApplicationUser Owner { get; set; } = null!;
public virtual ApplicationUser? Owner { get; set; }
```

- [ ] **Step 2: Verify the DbContext FK config still compiles**

The existing config at `EliteLeadsDbContext.cs` lines 396-399:
```csharp
entity.HasOne(d => d.Owner).WithMany(p => p.LeadOwners)
    .HasForeignKey(d => d.OwnerId)
    .OnDelete(DeleteBehavior.ClientSetNull)
    .HasConstraintName("FkLeadsUsersOwner");
```
`ClientSetNull` is already the correct behaviour for a nullable FK — **no change needed here**. Verify it still compiles:
```powershell
dotnet build D:\Projects\EliteLeads\EliteLeads.API
```
Expected: Build succeeded, 0 errors.

- [ ] **Step 3: Create and apply the migration**

```powershell
cd D:\Projects\EliteLeads
dotnet ef migrations add MakeLeadOwnerIdNullable --project EliteLeads.API --startup-project EliteLeads.API
dotnet ef database update --project EliteLeads.API --startup-project EliteLeads.API
```

Expected: `Done.`

The generated migration should contain:
```csharp
migrationBuilder.AlterColumn<long>(
    name: "OwnerId",
    table: "Leads",
    type: "bigint",
    nullable: true,
    oldClrType: typeof(long),
    oldType: "bigint");
```

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Core/Entities/Lead.cs EliteLeads.Infrastructure/Data/ EliteLeads.API/Migrations/
git commit -m "feat: make Lead.OwnerId nullable to support unassigned state"
```

---

## Task 2: Import Service — Set OwnerId = null

**Files:**
- Modify: `EliteLeads.Application/Services/LeadService.cs` lines 352 and 370

- [ ] **Step 1: Find and update the two OwnerId assignments in the import method**

In `LeadService.cs`, the `ImportLeadsFromExcelAsync` method creates both a `Lead` and a `LeadAcquisition` per row. Change both:

**Lead creation (around line 352):**
```csharp
// was: OwnerId = currentUserId,
OwnerId = null,
```

**LeadAcquisition creation (around line 370):**
Leave `LeadAcquisition.OwnerId` as `currentUserId` — the acquisition is in the pipeline and should be owned. Only the raw `Lead` record becomes unassigned.

> **Why only Lead?** The `Lead` is the raw imported contact. The `LeadAcquisition` is the sales opportunity. Admins assign raw Leads; pipeline acquisition ownership is managed separately via the Kanban.

- [ ] **Step 2: Build to verify**

```powershell
dotnet build D:\Projects\EliteLeads\EliteLeads.API
```
Expected: 0 errors.

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.Application/Services/LeadService.cs
git commit -m "feat: set Lead.OwnerId = null on import — leads land in inbox unassigned"
```

---

## Task 3: Extend LeadSearchDto with UnassignedOnly Filter

**Files:**
- Modify: `EliteLeads.Application/DTOs/LeadDto.cs` (the `LeadSearchDto` class, around line 186)
- Modify: `EliteLeads.Application/Services/LeadService.cs` (two filter blocks)

- [ ] **Step 1: Add UnassignedOnly to LeadSearchDto**

In `LeadDto.cs`, in the `LeadSearchDto` class add after the last filter field (around line 199):
```csharp
public bool? UnassignedOnly { get; set; }
```

- [ ] **Step 2: Add filter clause to SearchLeadsAsync**

In `LeadService.cs`, in `SearchLeadsAsync`, after the `DoNotEmail` filter block (around line 76), add:
```csharp
if (search.UnassignedOnly == true)
    query = query.Where(l => l.OwnerId == null);
```

- [ ] **Step 3: Add same clause to ExportLeadsToExcelAsync**

In the export method, after its `DoNotEmail` filter block (around line 412), add:
```csharp
if (search.UnassignedOnly == true)
    query = query.Where(l => l.OwnerId == null);
```

- [ ] **Step 4: Build to verify**

```powershell
dotnet build D:\Projects\EliteLeads\EliteLeads.API
```
Expected: 0 errors.

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.Application/DTOs/LeadDto.cs EliteLeads.Application/Services/LeadService.cs
git commit -m "feat: add UnassignedOnly filter to lead search and export"
```

---

## Task 4: BulkAssignDto + ILeadService + LeadService Implementation

**Files:**
- Modify: `EliteLeads.Application/DTOs/LeadDto.cs` — add `BulkAssignDto`
- Modify: `EliteLeads.Application/Interfaces/ILeadService.cs` — add `BulkAssignAsync`
- Modify: `EliteLeads.Application/Services/LeadService.cs` — inject `INotificationService`, implement `BulkAssignAsync`, add notification to `AssignOwnerAsync`

- [ ] **Step 1: Add BulkAssignDto to LeadDto.cs**

At the bottom of `LeadDto.cs`, add:
```csharp
public class BulkAssignDto
{
    public List<long> LeadIds { get; set; } = new();
    public long OwnerId { get; set; }
}
```

- [ ] **Step 2: Add BulkAssignAsync to ILeadService**

In `EliteLeads.Application/Interfaces/ILeadService.cs`, add alongside existing methods:
```csharp
Task<ApiResponse<int>> BulkAssignAsync(BulkAssignDto dto, long requestingUserId);
```

- [ ] **Step 3: Inject INotificationService into LeadService**

`LeadService` currently only injects `EliteLeadsDbContext`. Add `INotificationService`:

Change the constructor (lines 11-18):
```csharp
public class LeadService : ILeadService
{
    private readonly EliteLeadsDbContext _context;
    private readonly INotificationService _notificationService;

    public LeadService(EliteLeadsDbContext context, INotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }
```

- [ ] **Step 4: Add notification to AssignOwnerAsync**

In `AssignOwnerAsync` (around line 236), after `await _context.SaveChangesAsync();` and before `return ApiResponse.Ok(...)`:
```csharp
try
{
    await _notificationService.CreateAsync(
        userId:     ownerId,
        agencyId:   lead.AgencyId ?? 0,
        type:       "LeadAssigned",
        title:      "A lead has been assigned to you",
        message:    $"{lead.FirstName} {lead.LastName} is now in your queue",
        entityType: "Lead",
        entityId:   leadId);
}
catch { }
```

- [ ] **Step 5: Implement BulkAssignAsync**

Add this method to `LeadService` (after `AssignOwnerAsync`):
```csharp
public async Task<ApiResponse<int>> BulkAssignAsync(BulkAssignDto dto, long requestingUserId)
{
    if (dto.LeadIds == null || dto.LeadIds.Count == 0)
        return ApiResponse<int>.Fail("No leads specified.");

    // Bulk update via ExecuteUpdateAsync — no entity materialisation
    var count = await _context.Leads
        .Where(l => dto.LeadIds.Contains(l.LeadId) && l.IsDeleted != true)
        .ExecuteUpdateAsync(s => s
            .SetProperty(l => l.OwnerId, dto.OwnerId)
            .SetProperty(l => l.ModifiedBy, requestingUserId)
            .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));

    if (count == 0)
        return ApiResponse<int>.Fail("No matching leads found.");

    // Fire notifications (non-fatal)
    var leads = await _context.Leads
        .Where(l => dto.LeadIds.Contains(l.LeadId))
        .Select(l => new { l.LeadId, l.FirstName, l.LastName, l.AgencyId })
        .AsNoTracking()
        .ToListAsync();

    foreach (var lead in leads)
    {
        try
        {
            await _notificationService.CreateAsync(
                userId:     dto.OwnerId,
                agencyId:   lead.AgencyId ?? 0,
                type:       "LeadAssigned",
                title:      "A lead has been assigned to you",
                message:    $"{lead.FirstName} {lead.LastName} is now in your queue",
                entityType: "Lead",
                entityId:   lead.LeadId);
        }
        catch { }
    }

    return ApiResponse<int>.Ok(count, $"{count} lead(s) assigned successfully.");
}
```

- [ ] **Step 6: Build to verify**

```powershell
dotnet build D:\Projects\EliteLeads\EliteLeads.API
```
Expected: 0 errors.

- [ ] **Step 7: Commit**

```bash
git add EliteLeads.Application/DTOs/LeadDto.cs \
        EliteLeads.Application/Interfaces/ILeadService.cs \
        EliteLeads.Application/Services/LeadService.cs
git commit -m "feat: add BulkAssignAsync, inject INotificationService, notify on single and bulk assign"
```

---

## Task 5: Add POST /api/leads/bulk-assign Endpoint

**Files:**
- Modify: `EliteLeads.API/Controllers/LeadsController.cs`

- [ ] **Step 1: Add the endpoint**

In `LeadsController.cs`, add after the existing `AssignOwner` endpoint:
```csharp
[HttpPost("bulk-assign")]
public async Task<IActionResult> BulkAssign([FromBody] BulkAssignDto dto)
{
    var userId = GetCurrentUserId();
    var result = await _leadService.BulkAssignAsync(dto, userId);
    return result.Success ? Ok(result) : BadRequest(result);
}
```

- [ ] **Step 2: Build and smoke-test via Swagger**

```powershell
dotnet run --project D:\Projects\EliteLeads\EliteLeads.API
```

Open `https://localhost:7100/swagger`, authenticate, and call:
- `POST /api/leads/bulk-assign` with body `{ "leadIds": [], "ownerId": 1 }` → expect `400 Bad Request` with message "No leads specified."

- [ ] **Step 3: Run tests**

```powershell
dotnet test D:\Projects\EliteLeads\EliteLeads.Tests --no-build
```
Expected: all 93 pass.

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.API/Controllers/LeadsController.cs
git commit -m "feat: add POST /api/leads/bulk-assign endpoint"
```

---

## Task 6: Add Lead Inbox Menu Item to Seed Data

**Files:**
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs`

- [ ] **Step 1: Add EnsureLeadInboxMenuAsync helper method**

In `SeedData.cs`, add this private static method after the last `EnsureXxx` method:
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
        Icon         = "pi pi-inbox",
        IsActive     = true
    });
    await context.SaveChangesAsync();
}
```

- [ ] **Step 2: Call the helper from SeedAsync**

In `SeedAsync` (or equivalent top-level seed method), add alongside the other `EnsureXxx` calls:
```csharp
await EnsureLeadInboxMenuAsync(context);
```

- [ ] **Step 3: Build to verify**

```powershell
dotnet build D:\Projects\EliteLeads\EliteLeads.API
```
Expected: 0 errors.

- [ ] **Step 4: Restart the API to trigger seed**

```powershell
dotnet run --project D:\Projects\EliteLeads\EliteLeads.API
```

Check DB: `SELECT MenuName, MenuPath FROM Menus WHERE MenuPath = '/leads/inbox'` — should return 1 row.

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "feat: seed Lead Inbox menu item under Lead Center"
```

---

## Task 7: Angular — Model + Service Changes

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/core/models/lead.model.ts`
- Modify: `frontend/eliteleads-ui/src/app/core/services/lead.service.ts`

- [ ] **Step 1: Add unassignedOnly to LeadSearchParams**

In `lead.model.ts`, in the `LeadSearchParams` interface (around line 84), add after `doNotEmail`:
```typescript
unassignedOnly?: boolean;
```

- [ ] **Step 2: Add BulkAssignRequest interface to lead.model.ts**

In the same file, add after `LeadSearchParams`:
```typescript
export interface BulkAssignRequest {
  leadIds: number[];
  ownerId: number;
}
```

- [ ] **Step 3: Add unassignedOnly serialisation to lead.service.ts search()**

In `lead.service.ts`, in the `search()` method, after the `doNotEmail` param line add:
```typescript
if (params.unassignedOnly) httpParams = httpParams.set('unassignedOnly', 'true');
```

- [ ] **Step 4: Add bulkAssign method to lead.service.ts**

Add after the `assignOwner` method:
```typescript
bulkAssign(dto: BulkAssignRequest): Observable<ApiResponse<number>> {
  return this.http.post<ApiResponse<number>>(`${this.apiUrl}/bulk-assign`, dto);
}
```

You will need to import `BulkAssignRequest` from the model file at the top.

- [ ] **Step 5: TypeScript check**

```powershell
cd D:\Projects\EliteLeads\frontend\eliteleads-ui && npx tsc --noEmit 2>&1 | Select-Object -First 20
```
Expected: no output (clean).

- [ ] **Step 6: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/lead.model.ts \
        frontend/eliteleads-ui/src/app/core/services/lead.service.ts
git commit -m "feat: add unassignedOnly filter and bulkAssign to Angular lead service"
```

---

## Task 8: Create UnassignedLeadsComponent

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/unassigned-leads.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/unassigned-leads.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/unassigned-leads.component.scss`

- [ ] **Step 1: Create the component TS**

```typescript
// frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/unassigned-leads.component.ts
import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { BadgeModule } from 'primeng/badge';
import { ToastModule } from 'primeng/toast';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';
import { Subject, switchMap, takeUntil, catchError, EMPTY } from 'rxjs';
import { LeadService } from '../../../../core/services/lead.service';
import { UserService } from '../../../../core/services/user.service';
import { Lead } from '../../../../core/models/lead.model';
import { LeadQuickViewComponent } from '../../../../shared/components/lead-quick-view/lead-quick-view.component';

@Component({
  selector: 'app-unassigned-leads',
  standalone: true,
  imports: [
    CommonModule, FormsModule, TableModule, ButtonModule,
    SelectModule, BadgeModule, ToastModule, TagModule,
    LeadQuickViewComponent
  ],
  providers: [MessageService],
  templateUrl: './unassigned-leads.component.html',
  styleUrls: ['./unassigned-leads.component.scss']
})
export class UnassignedLeadsComponent implements OnInit, OnDestroy {
  leads: Lead[] = [];
  totalRecords = 0;
  loading = false;
  rows = 20;
  first = 0;
  private page = 1;

  selectedLeads: Lead[] = [];
  ownerOptions: { label: string; value: number }[] = [];
  bulkOwnerId: number | null = null;
  assigning = false;

  // Per-row assignment map: leadId → selected ownerId
  assignToMap: { [leadId: number]: number | null } = {};

  // Quick-view
  quickViewLeadId: number | null = null;
  quickViewVisible = false;

  private loadTrigger$ = new Subject<void>();
  private destroy$ = new Subject<void>();

  constructor(
    private leadService: LeadService,
    private userService: UserService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadTrigger$
      .pipe(
        switchMap(() => {
          this.loading = true;
          return this.leadService.search({
            unassignedOnly: true,
            page: this.page,
            pageSize: this.rows,
            sortDesc: true
          }).pipe(
            catchError(() => {
              this.loading = false;
              this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
              return EMPTY;
            })
          );
        }),
        takeUntil(this.destroy$)
      )
      .subscribe({
        next: (res) => {
          this.leads = res.data?.items || [];
          this.totalRecords = res.data?.totalCount || 0;
          this.loading = false;
          // Reset per-row map entries for newly loaded leads
          this.leads.forEach(l => {
            if (!(l.leadId in this.assignToMap)) this.assignToMap[l.leadId] = null;
          });
        }
      });

    this.loadOwners();
    this.loadLeads();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadLeads(): void { this.loadTrigger$.next(); }

  onPageChange(event: any): void {
    this.first = event.first ?? 0;
    this.rows = event.rows > 0 ? event.rows : this.rows;
    this.page = Math.floor(this.first / this.rows) + 1;
    this.loadLeads();
  }

  loadOwners(): void {
    this.userService.getAll().subscribe({
      next: (res) => {
        this.ownerOptions = (res.data || []).map(u => ({
          label: u.fullName || u.email,
          value: u.id
        }));
      }
    });
  }

  assignBulk(): void {
    if (!this.bulkOwnerId || this.selectedLeads.length === 0) return;
    this.assigning = true;
    this.leadService.bulkAssign({
      leadIds: this.selectedLeads.map(l => l.leadId),
      ownerId: this.bulkOwnerId
    }).subscribe({
      next: (res) => {
        this.assigning = false;
        this.selectedLeads = [];
        this.bulkOwnerId = null;
        this.messageService.add({ severity: 'success', summary: 'Assigned', detail: res.message || `${res.data} lead(s) assigned` });
        this.page = 1;
        this.first = 0;
        this.loadLeads();
      },
      error: () => {
        this.assigning = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Assignment failed' });
      }
    });
  }

  assignSingle(lead: Lead): void {
    const ownerId = this.assignToMap[lead.leadId];
    if (!ownerId) return;
    this.leadService.assignOwner(lead.leadId, ownerId).subscribe({
      next: () => {
        this.messageService.add({ severity: 'success', summary: 'Assigned', detail: `${lead.firstName} ${lead.lastName} assigned` });
        this.loadLeads();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Assignment failed' });
      }
    });
  }

  openQuickView(leadId: number): void {
    this.quickViewLeadId = leadId;
    this.quickViewVisible = true;
  }
}
```

- [ ] **Step 2: Create the HTML template**

```html
<!-- frontend/.../unassigned-leads/unassigned-leads.component.html -->
<p-toast />

<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Lead Inbox</span>
        @if (totalRecords > 0) {
          <p-badge [value]="totalRecords.toString()" severity="warn" />
        }
      </div>
      @if (selectedLeads.length > 0) {
        <div class="app-card-actions bulk-assign-bar">
          <span class="bulk-label">{{ selectedLeads.length }} selected</span>
          <p-select
            [options]="ownerOptions"
            [(ngModel)]="bulkOwnerId"
            optionLabel="label"
            optionValue="value"
            placeholder="Assign to team member..."
            [showClear]="true"
            styleClass="bulk-owner-select"
          />
          <p-button
            label="Assign"
            icon="pi pi-user-plus"
            [loading]="assigning"
            [disabled]="!bulkOwnerId"
            (onClick)="assignBulk()"
          />
        </div>
      }
    </div>

    <div class="app-card-body--flush">
      <p-table
        [value]="leads"
        [(selection)]="selectedLeads"
        [lazy]="true"
        [paginator]="true"
        [rows]="rows"
        [first]="first"
        [totalRecords]="totalRecords"
        [loading]="loading"
        [rowsPerPageOptions]="[10, 20, 50]"
        (onLazyLoad)="onPageChange($event)"
        dataKey="leadId"
        styleClass="p-datatable-sm p-datatable-striped"
      >
        <ng-template #header>
          <tr>
            <th style="width: 3rem"><p-tableHeaderCheckbox /></th>
            <th>Name</th>
            <th>Email</th>
            <th>Phone</th>
            <th>Company</th>
            <th>Source</th>
            <th>Created</th>
            <th style="width: 18rem">Assign To</th>
          </tr>
        </ng-template>

        <ng-template #body let-lead>
          <tr>
            <td><p-tableCheckbox [value]="lead" /></td>
            <td>
              <a class="lead-name-link" (click)="openQuickView(lead.leadId)">
                {{ lead.firstName }} {{ lead.lastName }}
              </a>
            </td>
            <td>{{ lead.email || '—' }}</td>
            <td>{{ lead.phone || '—' }}</td>
            <td>{{ lead.companyName || '—' }}</td>
            <td>{{ lead.sourceName || '—' }}</td>
            <td>{{ lead.createdAt | date:'shortDate' }}</td>
            <td>
              <div class="row-assign">
                <p-select
                  [options]="ownerOptions"
                  [(ngModel)]="assignToMap[lead.leadId]"
                  optionLabel="label"
                  optionValue="value"
                  placeholder="Pick owner..."
                  [showClear]="true"
                  styleClass="w-full"
                />
                <p-button
                  icon="pi pi-check"
                  severity="success"
                  [text]="true"
                  [rounded]="true"
                  pTooltip="Assign this lead"
                  [disabled]="!assignToMap[lead.leadId]"
                  (onClick)="assignSingle(lead)"
                />
              </div>
            </td>
          </tr>
        </ng-template>

        <ng-template #emptymessage>
          <tr>
            <td colspan="8" class="text-center" style="padding: 2rem;">
              <i class="pi pi-check-circle" style="font-size:2rem; color: var(--p-green-500)"></i>
              <p style="margin-top:0.5rem; color: var(--p-text-muted-color)">All leads are assigned — inbox is empty.</p>
            </td>
          </tr>
        </ng-template>
      </p-table>
    </div>
  </div>
</div>

<app-lead-quick-view [(visible)]="quickViewVisible" [leadId]="quickViewLeadId" />
```

- [ ] **Step 3: Create the SCSS**

```scss
/* frontend/.../unassigned-leads/unassigned-leads.component.scss */
.bulk-assign-bar {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-wrap: wrap;
}

.bulk-label {
  font-size: 0.9rem;
  color: var(--p-text-muted-color);
  white-space: nowrap;
}

.bulk-owner-select {
  min-width: 220px;
}

.row-assign {
  display: flex;
  align-items: center;
  gap: 0.25rem;
}

.lead-name-link {
  color: var(--p-primary-color);
  cursor: pointer;
  text-decoration: none;
  &:hover { text-decoration: underline; }
}
```

- [ ] **Step 4: TypeScript check**

```powershell
cd D:\Projects\EliteLeads\frontend\eliteleads-ui && npx tsc --noEmit 2>&1 | Select-Object -First 30
```
Expected: no output (clean).

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/
git commit -m "feat: add UnassignedLeadsComponent with bulk and single assign"
```

---

## Task 9: Add Route + Wire Routing

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/leads/leads.routes.ts`

- [ ] **Step 1: Add the inbox route**

Replace the entire file content:
```typescript
import { Routes } from '@angular/router';

export const LEADS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./components/lead-list/lead-list.component').then(m => m.LeadListComponent)
  },
  {
    path: 'inbox',
    loadComponent: () =>
      import('./components/unassigned-leads/unassigned-leads.component').then(m => m.UnassignedLeadsComponent)
  }
];
```

- [ ] **Step 2: TypeScript check + Angular build**

```powershell
cd D:\Projects\EliteLeads\frontend\eliteleads-ui && npx tsc --noEmit 2>&1 | Select-Object -First 10
npx ng build 2>&1 | Select-String "ERROR|complete|failed"
```
Expected: `Application bundle generation complete.`

- [ ] **Step 3: Run backend tests**

```powershell
dotnet test D:\Projects\EliteLeads\EliteLeads.Tests --no-build
```
Expected: 93/93 pass.

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/leads/leads.routes.ts
git commit -m "feat: add /leads/inbox route for UnassignedLeadsComponent"
```

---

## Task 10: End-to-End Verification

- [ ] **Step 1: Start both servers**

```powershell
# Terminal 1
dotnet run --project D:\Projects\EliteLeads\EliteLeads.API

# Terminal 2
cd D:\Projects\EliteLeads\frontend\eliteleads-ui && ng serve
```

- [ ] **Step 2: Verification checklist**

1. Navigate to `http://localhost:4200/leads/inbox` — "Lead Inbox" screen loads
2. Table shows leads with `OwnerId = null` (if none exist, import a test lead — it should land here instead of getting an owner)
3. Total badge in header reflects the count
4. Check "Select All" checkbox — all visible rows get selected, bulk assign bar appears at top
5. Pick a team member from the "Assign to..." dropdown
6. Click "Assign" — leads disappear from the table (they now have owners), success toast appears
7. Navigate to `/leads` (main leads list) — assigned leads appear with owner names
8. Back on inbox: click individual row's owner dropdown, pick a member, click the ✓ button — lead disappears, toast appears
9. Click a lead name → LeadQuickView drawer opens with lead details
10. Verify in DB or via Swagger: `GET /api/notifications` for the assigned user shows "LeadAssigned" notifications
11. Navigate to Lead Center menu — "Lead Inbox" appears as first item with inbox icon

- [ ] **Step 3: Final commit (any last cleanup)**

```bash
git add -A
git commit -m "chore: lead inbox & assignment — final cleanup"
```
