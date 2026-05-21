# Lead Inbox & Admin Assignment — Design Spec

**Date:** 2026-05-21
**Status:** Approved
**Scope:** Backend (Lead entity, import service, lead service, bulk assign API) + Frontend (Unassigned Leads screen, bulk assign UI)

---

## Problem

When leads are imported, `OwnerId` is immediately set to the importing user. There is no true "unassigned" state, so:
- Admins cannot see a queue of leads that need distribution
- There is no bulk-assignment workflow
- The "Unassigned Pool" in Lead Center (which shows `LeadAcquisition` records) is a different concept and should not be confused with this

## Goal

1. Make imported leads truly unassigned (`OwnerId = null`)
2. Provide an **Unassigned Leads** screen where admins can see all ownerless leads, select them, and bulk-assign to team members
3. Notify the team member when a lead is assigned to them

---

## Architecture

### Backend

**Entity change:** `Lead.OwnerId` changes from `long` (non-nullable) to `long?` (nullable). A migration makes the column nullable; existing rows keep their current owner values.

**Import change:** `ImportService` sets `OwnerId = null` instead of the current user's ID. The `AgencyId` stays resolved from the importing user.

**Search extension:** `LeadSearchDto` gains a `bool? UnassignedOnly` field. When true, `SearchLeadsAsync` adds `WHERE OwnerId IS NULL`.

**Bulk assign:** New `POST /api/leads/bulk-assign` endpoint accepts `{ leadIds: long[], ownerId: long }`. Assigns all specified leads, fires a "LeadAssigned" notification to the new owner for each lead (try/catch per the existing notification pattern).

**Notification trigger:** `LeadService.AssignOwnerAsync` (single assign, already exists) gains a notification call after saving.

**No new controller needed** — `BulkAssignAsync` goes in `ILeadService`/`LeadService`, exposed via `LeadsController`.

### Frontend

**New screen:** `features/leads/components/unassigned-leads/` at route `/leads/unassigned-pool`.

**Reuses:** `LeadService.search({ unassignedOnly: true })`, `LeadService.assignOwner()`, `UserService.getAll()`, `MemberQuickViewComponent` (owner popover), `LeadQuickViewComponent` (lead detail drawer).

**No new services needed** — `LeadService` and `UserService` already cover all API calls after the backend changes.

---

## Backend Changes Detail

### 1. Entity & Migration

`Lead.OwnerId: long` → `long?`

The `Owner` navigation property stays as-is (EF Core handles nullable FK).

Migration: `ALTER TABLE Leads ALTER COLUMN OwnerId bigint NULL`

### 2. LeadSearchDto

```csharp
public bool? UnassignedOnly { get; set; }
```

Filter clause in `SearchLeadsAsync` and `ExportLeadsToExcelAsync`:
```csharp
if (search.UnassignedOnly == true)
    query = query.Where(l => l.OwnerId == null);
```

### 3. BulkAssignDto + ILeadService + LeadService

```csharp
// DTO
public class BulkAssignDto
{
    public List<long> LeadIds { get; set; } = new();
    public long OwnerId { get; set; }
}

// Interface method
Task<ApiResponse<int>> BulkAssignAsync(BulkAssignDto dto, long requestingUserId);

// Implementation: loop LeadIds, load each lead, set OwnerId, save, notify
// Returns count of successfully assigned leads
// Runs in a single SaveChangesAsync call (bulk update) for efficiency
```

Use `ExecuteUpdateAsync` for the bulk update (no entity materialisation):
```csharp
var count = await _context.Leads
    .Where(l => dto.LeadIds.Contains(l.LeadId) && l.AgencyId == agencyId)
    .ExecuteUpdateAsync(s => s
        .SetProperty(l => l.OwnerId, dto.OwnerId)
        .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));
```

Then fire one notification per lead (try/catch, non-fatal):
```csharp
// Load lead names for notification messages (separate query after update)
var leads = await _context.Leads
    .Where(l => dto.LeadIds.Contains(l.LeadId))
    .Select(l => new { l.LeadId, l.FirstName, l.LastName, l.AgencyId })
    .ToListAsync();

foreach (var lead in leads)
{
    try
    {
        await _notificationService.CreateAsync(
            userId: dto.OwnerId,
            agencyId: lead.AgencyId ?? 0,
            type: "LeadAssigned",
            title: "A lead has been assigned to you",
            message: $"{lead.FirstName} {lead.LastName} is now in your queue",
            entityType: "Lead",
            entityId: lead.LeadId);
    }
    catch { }
}
```

### 4. LeadsController

```csharp
[HttpPost("bulk-assign")]
public async Task<IActionResult> BulkAssign([FromBody] BulkAssignDto dto)
{
    var userId = GetCurrentUserId();
    var result = await _leadService.BulkAssignAsync(dto, userId);
    return result.Success ? Ok(result) : BadRequest(result);
}
```

### 5. AssignOwnerAsync — add notification

In `LeadService.AssignOwnerAsync`, after `SaveChangesAsync()`:
```csharp
try
{
    await _notificationService.CreateAsync(
        userId: ownerId,
        agencyId: lead.AgencyId ?? 0,
        type: "LeadAssigned",
        title: "A lead has been assigned to you",
        message: $"{lead.FirstName} {lead.LastName} is now in your queue",
        entityType: "Lead",
        entityId: leadId);
}
catch { }
```

### 6. ImportService

Change the line that sets `OwnerId`:
```csharp
// Before:
OwnerId = currentUserId,

// After:
OwnerId = null,
```

---

## Frontend Changes Detail

### Angular model

Add to `LeadSearchParams` in `lead.model.ts`:
```typescript
unassignedOnly?: boolean;
```

Add to `lead.service.ts` `search()` method:
```typescript
if (params.unassignedOnly) httpParams = httpParams.set('unassignedOnly', 'true');
```

### New component: UnassignedLeadsComponent

**Files:**
```
features/leads/components/unassigned-leads/
  unassigned-leads.component.ts
  unassigned-leads.component.html
  unassigned-leads.component.scss
```

**State:**
```typescript
leads: Lead[] = [];
totalRecords = 0;
loading = false;
rows = 20;
first = 0;
page = 1;

// Selection
selectedLeads: Lead[] = [];

// Assignment
ownerOptions: { label: string; value: number }[] = [];
selectedOwnerId: number | null = null;
assigning = false;
```

**Methods:**
- `loadLeads()` — calls `LeadService.search({ unassignedOnly: true, page, pageSize: rows })`
- `onPageChange(event)` — updates page/rows, calls `loadLeads()`
- `loadOwners()` — calls `UserService.getAll()`, maps to dropdown options
- `assignSelected()` — calls `POST /api/leads/bulk-assign` with `selectedLeads.map(l => l.leadId)` and `selectedOwnerId`, then reloads
- `assignSingle(lead, ownerId)` — calls `LeadService.assignOwner(lead.leadId, ownerId)`, reloads

**Template layout:**
```
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">Unassigned Leads <p-badge [value]="totalRecords" /></div>
      <div class="app-card-actions">
        <!-- Bulk assign panel: visible when selectedLeads.length > 0 -->
        @if (selectedLeads.length > 0) {
          <span>{{ selectedLeads.length }} selected</span>
          <p-select [options]="ownerOptions" [(ngModel)]="selectedOwnerId" placeholder="Assign to..." />
          <p-button label="Assign" [loading]="assigning" [disabled]="!selectedOwnerId" (onClick)="assignSelected()" />
        }
      </div>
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
        (onLazyLoad)="onPageChange($event)"
        dataKey="leadId"
        styleClass="p-datatable-sm p-datatable-striped"
      >
        <ng-template #header>
          <tr>
            <th style="width:3rem"><p-tableHeaderCheckbox /></th>
            <th>Name</th>
            <th>Email</th>
            <th>Phone</th>
            <th>Company</th>
            <th>Source</th>
            <th>Created</th>
            <th>Actions</th>
          </tr>
        </ng-template>
        <ng-template #body let-lead>
          <tr>
            <td><p-tableCheckbox [value]="lead" /></td>
            <td><a class="lead-name-link" (click)="openQuickView(lead.leadId)">{{ lead.firstName }} {{ lead.lastName }}</a></td>
            <td>{{ lead.email || '—' }}</td>
            <td>{{ lead.phone || '—' }}</td>
            <td>{{ lead.companyName || '—' }}</td>
            <td>{{ lead.sourceName || '—' }}</td>
            <td>{{ lead.createdAt | date:'shortDate' }}</td>
            <td>
              <!-- Inline assign: dropdown + button per row -->
              <p-select [options]="ownerOptions" [(ngModel)]="lead._assignTo" placeholder="Assign..." styleClass="w-8rem" />
              <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true"
                [disabled]="!lead._assignTo" (onClick)="assignSingle(lead, lead._assignTo)" />
            </td>
          </tr>
        </ng-template>
        <ng-template #emptymessage>
          <tr><td colspan="8" class="text-center">No unassigned leads — all leads have owners.</td></tr>
        </ng-template>
      </p-table>
    </div>
  </div>
</div>

<!-- Lead quick-view drawer -->
<app-lead-quick-view [(visible)]="quickViewVisible" [leadId]="quickViewLeadId" />
```

**Note:** `lead._assignTo` is a transient UI field (not on the `Lead` interface). Use type `any` for the lead object in the template, or add a parallel map `assignToMap: Record<number, number | null> = {}`.

Better approach for per-row assignment: use `assignToMap[lead.leadId]`:
```typescript
assignToMap: { [leadId: number]: number | null } = {};
```

Template: `[(ngModel)]="assignToMap[lead.leadId]"` and `(onClick)="assignSingle(lead, assignToMap[lead.leadId])"`.

### Route registration

In `features/leads/leads.routes.ts`, add:
```typescript
{ path: 'unassigned-pool', component: UnassignedLeadsComponent }
```

### Menu item

The menu is seeded from the backend (`SeedData.cs`). Add a menu seed entry for "Unassigned Leads" under the Leads section with `DisplayOrder` after the main Leads item.

Alternatively — add a frontend-only route link in the leads layout if a menu seed is too heavy for this change.

Check if the menu items are already in the DB seed or if they're dynamically managed. The existing approach uses `SeedMenuItemsAsync` in `SeedData.cs`.

Add seed entry:
```csharp
new Menu { MenuName = "Unassigned Leads", Url = "/leads/unassigned-pool", Icon = "pi pi-inbox",
           ParentId = leadsMenuId, DisplayOrder = 2, IsActive = true }
```

---

## What Is NOT in Scope

- Automated assignment rules (round-robin, territory-based) — future
- Lead Lists entity — Sub-project B
- Converting Lead → LeadAcquisition from this screen — Sub-project B
- Changing the Lead Center "Unassigned Pool" (that shows LeadAcquisitions, not raw Leads) — different concept, leave as-is

---

## File Map Summary

| File | Action |
|---|---|
| `EliteLeads.Domain/Entities/Lead.cs` (Core) | `OwnerId: long` → `long?` |
| `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs` | Update FK config for nullable OwnerId |
| `EliteLeads.API/Migrations/` | New migration: `MakeLeadOwnerIdNullable` |
| `EliteLeads.Application/DTOs/LeadDto.cs` | Add `UnassignedOnly` to `LeadSearchDto`; add `BulkAssignDto` |
| `EliteLeads.Application/Interfaces/ILeadService.cs` | Add `BulkAssignAsync` |
| `EliteLeads.Application/Services/LeadService.cs` | Implement `BulkAssignAsync`; add `UnassignedOnly` filter; add notification to `AssignOwnerAsync` |
| `EliteLeads.Application/Services/ImportService.cs` | Set `OwnerId = null` on import |
| `EliteLeads.API/Controllers/LeadsController.cs` | Add `POST /leads/bulk-assign` |
| `EliteLeads.Infrastructure/Data/SeedData.cs` | Add "Unassigned Leads" menu item |
| `frontend/.../core/models/lead.model.ts` | Add `unassignedOnly?: boolean` to `LeadSearchParams` |
| `frontend/.../core/services/lead.service.ts` | Add `unassignedOnly` param serialisation; add `bulkAssign(dto)` method |
| `frontend/.../features/leads/components/unassigned-leads/` | Create component (3 files) |
| `frontend/.../features/leads/leads.routes.ts` | Add `/unassigned-pool` route |
