# Filter UI Improvements — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix the lead search filter dialog so all API-supported fields have working UI controls, remove dead filters, load dynamic data from the API, and clean up the filter pills row to match.

**Architecture:** Pure frontend change except Task 1 which adds `SourceId` to the backend `LeadSearchDto`. The `LeadFilters` interface is updated to match exactly what the API accepts. All lookup data (statuses, sources, owners) is loaded from existing API endpoints.

**Tech Stack:** Angular 19, PrimeNG, RxJS, ASP.NET Core Web API (one endpoint change)

---

## Current State Analysis

### Dead filters in the dialog (UI exists, nothing sent to API)
- **Pipeline Stage** — `stages` is not a field in `LeadSearchDto`; remove it
- **Source (string)** — `source` is sent as a string but API has no such field; fix to `sourceId` (numeric)

### Filters missing from the dialog (API supports them, no UI)
- **Status** — `StatusId` exists in `LeadSearchDto` and is wired in `LeadService`; `selectedStatusId` in `lead-list.component.ts` is never set via any UI control
- **Owner** — `OwnerId` exists in `LeadSearchDto`; dialog has hardcoded fake users (John Doe, Jane Smith, Bob Johnson)
- **DoNotCall / DoNotEmail** — both in `LeadSearchDto` and `LeadService`; no UI

### Hardcoded data that must load from API
- Sources: `['Website', 'Referral', 'Direct', 'Marketplace', 'Campaign']` in `LeadFilterService` — load from `GET /api/lookup?typeCode=LEAD_SOURCE`
- Owners: 3 fake records in `LeadFiltersComponent.loadOwners()` — load from `GET /api/users`

---

## File Map

| File | Action | Change |
|---|---|---|
| `EliteLeads.Application/DTOs/LeadDto.cs` | Modify | Add `SourceId` to `LeadSearchDto` |
| `EliteLeads.Application/Services/LeadService.cs` | Modify | Add `SourceId` filter clause to both search queries |
| `frontend/.../shared/services/lead-filter.service.ts` | Modify | Add `statusId`, `ownerId`, `sourceId`, `doNotCall`, `doNotEmail`; remove `stages`, `source`; delete `getPipelineStages()` and `getSources()` |
| `frontend/.../lead-filters/lead-filters.component.ts` | Modify | Load statuses/sources/owners from API; add Status, DoNotCall/DoNotEmail controls; remove Stage filter; fix Source to use `sourceId` |
| `frontend/.../lead-filters/lead-filters.component.html` | Modify | Reorganize dialog: Status + Rating + Owner row, Source + Country + Industry row, Score row, DoNotCall/DoNotEmail row, Date row |
| `frontend/.../lead-list/lead-list.component.ts` | Modify | Remove `selectedStatusId`, `statuses`, `statusOptions`, `loadStatuses()`, `onStatusFilter()`; add `sourceId` and `ownerId` to search params |

---

## Task 1: Add SourceId to Backend Search

**Files:**
- Modify: `EliteLeads.Application/DTOs/LeadDto.cs` (line ~186)
- Modify: `EliteLeads.Application/Services/LeadService.cs` (lines ~43–73 and ~407–412)

- [ ] **Step 1: Add SourceId to LeadSearchDto**

In `EliteLeads.Application/DTOs/LeadDto.cs`, add after `OwnerId`:
```csharp
public long? SourceId { get; set; }
```

- [ ] **Step 2: Add SourceId filter clause to SearchLeadsAsync**

In `EliteLeads.Application/Services/LeadService.cs`, after the `OwnerId` filter block (~line 46):
```csharp
if (search.SourceId.HasValue)
    query = query.Where(l => l.SourceId == search.SourceId.Value);
```

- [ ] **Step 3: Add same clause to ExportLeadsToExcelAsync**

Same pattern after the `OwnerId` filter in the export query (~line 410):
```csharp
if (search.SourceId.HasValue)
    query = query.Where(l => l.SourceId == search.SourceId.Value);
```

- [ ] **Step 4: Verify build compiles**

```powershell
dotnet build EliteLeads.API
```
Expected: Build succeeded, 0 errors.

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.Application/DTOs/LeadDto.cs EliteLeads.Application/Services/LeadService.cs
git commit -m "feat: add SourceId filter to lead search and export"
```

---

## Task 2: Update LeadFilters Interface & LeadFilterService

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts`

- [ ] **Step 1: Replace the entire file content**

```typescript
import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

export interface LeadFilters {
  searchText?: string;
  statusId?: number;
  ownerId?: number;
  sourceId?: number;
  leadRating?: string[];
  country?: string;
  industry?: string;
  minScore?: number;
  maxScore?: number;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  startDate?: Date;
  endDate?: Date;
}

@Injectable({ providedIn: 'root' })
export class LeadFilterService {
  private filters$ = new BehaviorSubject<LeadFilters>({});

  getFilters(): Observable<LeadFilters> {
    return this.filters$.asObservable();
  }

  setFilters(filters: LeadFilters): void {
    this.filters$.next(filters);
  }

  clearFilters(): void {
    this.filters$.next({});
  }

  hasActiveFilters(): boolean {
    const f = this.filters$.value;
    return Object.values(f).some(v => v !== undefined && v !== '' && !(Array.isArray(v) && v.length === 0));
  }
}
```

- [ ] **Step 2: Verify no TypeScript errors**

```powershell
cd frontend/eliteleads-ui && npx tsc --noEmit 2>&1 | head -30
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts
git commit -m "refactor: update LeadFilters interface to match API contract"
```

---

## Task 3: Rewrite LeadFiltersComponent Logic

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.ts`

- [ ] **Step 1: Replace component class**

```typescript
import { Component, OnInit, OnDestroy, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, takeUntil, forkJoin } from 'rxjs';
import { MultiSelectModule } from 'primeng/multiselect';
import { DatePickerModule } from 'primeng/datepicker';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { ChipModule } from 'primeng/chip';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { BadgeModule } from 'primeng/badge';
import { CheckboxModule } from 'primeng/checkbox';
import { LeadFilterService, LeadFilters } from '../../../../shared/services/lead-filter.service';
import { LookupService } from '../../../../core/services/lookup.service';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../../environments/environment';

interface DropdownOption { label: string; value: number; }

@Component({
  selector: 'app-lead-filters',
  standalone: true,
  imports: [
    CommonModule, FormsModule, MultiSelectModule, DatePickerModule,
    InputTextModule, ButtonModule, SelectModule, DialogModule,
    ChipModule, IconFieldModule, InputIconModule, BadgeModule, CheckboxModule
  ],
  templateUrl: './lead-filters.component.html',
  styleUrls: ['./lead-filters.component.scss']
})
export class LeadFiltersComponent implements OnInit, OnDestroy {
  @Output() filtersChanged = new EventEmitter<LeadFilters>();

  searchText = '';
  showFiltersDialog = false;

  // Options loaded from API
  statusOptions: DropdownOption[] = [];
  sourceOptions: DropdownOption[] = [];
  ownerOptions: DropdownOption[] = [];
  readonly leadRatingOptions = ['Cold', 'Warm', 'Hot'];

  // Dialog working copies (committed on Apply only)
  dlgStatusIds: number[] = [];
  dlgOwnerId: number | null = null;
  dlgSourceId: number | null = null;
  dlgLeadRating: string[] = [];
  dlgCountry = '';
  dlgIndustry = '';
  dlgMinScore: number | null = null;
  dlgMaxScore: number | null = null;
  dlgDoNotCall = false;
  dlgDoNotEmail = false;
  dlgDateRange: (Date | null)[] = [];

  // Applied filter values
  selectedStatusIds: number[] = [];
  selectedOwnerId: number | null = null;
  selectedSourceId: number | null = null;
  selectedLeadRating: string[] = [];
  selectedCountry = '';
  selectedIndustry = '';
  selectedMinScore: number | null = null;
  selectedMaxScore: number | null = null;
  selectedDoNotCall = false;
  selectedDoNotEmail = false;
  startDate: Date | null = null;
  endDate: Date | null = null;

  private searchSubject = new Subject<string>();
  private destroy$ = new Subject<void>();

  constructor(
    private filterService: LeadFilterService,
    private lookupService: LookupService,
    private http: HttpClient
  ) {}

  ngOnInit(): void {
    this.loadFilterOptions();
    this.searchSubject.pipe(debounceTime(400), takeUntil(this.destroy$))
      .subscribe(() => this.emitFilters());
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private loadFilterOptions(): void {
    forkJoin({
      statuses: this.lookupService.getByTypeCode('LEAD_STATUS'),
      sources:  this.lookupService.getByTypeCode('LEAD_SOURCE'),
      users:    this.http.get<any>(`${environment.apiUrl}/users`)
    }).subscribe({
      next: ({ statuses, sources, users }) => {
        this.statusOptions = (statuses.data || []).map((s: any) => ({ label: s.displayText, value: s.id }));
        this.sourceOptions = (sources.data  || []).map((s: any) => ({ label: s.displayText, value: s.id }));
        this.ownerOptions  = (users.data    || []).map((u: any) => ({ label: u.fullName || u.email, value: u.id }));
      }
    });
  }

  onSearchChange(): void { this.searchSubject.next(this.searchText); }

  openFiltersDialog(): void {
    this.dlgStatusIds  = [...this.selectedStatusIds];
    this.dlgOwnerId    = this.selectedOwnerId;
    this.dlgSourceId   = this.selectedSourceId;
    this.dlgLeadRating = [...this.selectedLeadRating];
    this.dlgCountry    = this.selectedCountry;
    this.dlgIndustry   = this.selectedIndustry;
    this.dlgMinScore   = this.selectedMinScore;
    this.dlgMaxScore   = this.selectedMaxScore;
    this.dlgDoNotCall  = this.selectedDoNotCall;
    this.dlgDoNotEmail = this.selectedDoNotEmail;
    this.dlgDateRange  = (this.startDate || this.endDate) ? [this.startDate, this.endDate] : [];
    this.showFiltersDialog = true;
  }

  applyAndClose(): void {
    this.selectedStatusIds  = [...this.dlgStatusIds];
    this.selectedOwnerId    = this.dlgOwnerId;
    this.selectedSourceId   = this.dlgSourceId;
    this.selectedLeadRating = [...this.dlgLeadRating];
    this.selectedCountry    = this.dlgCountry;
    this.selectedIndustry   = this.dlgIndustry;
    this.selectedMinScore   = this.dlgMinScore;
    this.selectedMaxScore   = this.dlgMaxScore;
    this.selectedDoNotCall  = this.dlgDoNotCall;
    this.selectedDoNotEmail = this.dlgDoNotEmail;
    this.startDate = this.dlgDateRange?.[0] ?? null;
    this.endDate   = this.dlgDateRange?.[1] ?? null;
    this.showFiltersDialog = false;
    this.emitFilters();
  }

  resetDialog(): void {
    this.dlgStatusIds = []; this.dlgOwnerId = null; this.dlgSourceId = null;
    this.dlgLeadRating = []; this.dlgCountry = ''; this.dlgIndustry = '';
    this.dlgMinScore = null; this.dlgMaxScore = null;
    this.dlgDoNotCall = false; this.dlgDoNotEmail = false; this.dlgDateRange = [];
  }

  clearFilter(type: string): void {
    switch (type) {
      case 'status':   this.selectedStatusIds = []; break;
      case 'owner':    this.selectedOwnerId = null; break;
      case 'source':   this.selectedSourceId = null; break;
      case 'rating':   this.selectedLeadRating = []; break;
      case 'country':  this.selectedCountry = ''; break;
      case 'industry': this.selectedIndustry = ''; break;
      case 'score':    this.selectedMinScore = null; this.selectedMaxScore = null; break;
      case 'contact':  this.selectedDoNotCall = false; this.selectedDoNotEmail = false; break;
      case 'dates':    this.startDate = null; this.endDate = null; break;
    }
    this.emitFilters();
  }

  clearFilters(): void {
    this.selectedStatusIds = []; this.selectedOwnerId = null; this.selectedSourceId = null;
    this.selectedLeadRating = []; this.selectedCountry = ''; this.selectedIndustry = '';
    this.selectedMinScore = null; this.selectedMaxScore = null;
    this.selectedDoNotCall = false; this.selectedDoNotEmail = false;
    this.startDate = null; this.endDate = null;
    this.filterService.clearFilters();
    this.filtersChanged.emit({});
  }

  hasActiveFilters(): boolean { return this.activeFilterCount > 0; }

  get activeFilterCount(): number {
    let n = 0;
    if (this.selectedStatusIds.length)              n++;
    if (this.selectedOwnerId)                       n++;
    if (this.selectedSourceId)                      n++;
    if (this.selectedLeadRating.length)             n++;
    if (this.selectedCountry)                       n++;
    if (this.selectedIndustry)                      n++;
    if (this.selectedMinScore != null || this.selectedMaxScore != null) n++;
    if (this.selectedDoNotCall || this.selectedDoNotEmail)              n++;
    if (this.startDate || this.endDate)             n++;
    return n;
  }

  getLabel(options: DropdownOption[], value: number | null): string {
    return options.find(o => o.value === value)?.label ?? String(value);
  }

  getStatusLabels(): string {
    return this.selectedStatusIds.map(id => this.getLabel(this.statusOptions, id)).join(', ');
  }

  getDateRangeLabel(): string {
    const fmt = (d: Date) => d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
    if (this.startDate && this.endDate) return `${fmt(this.startDate)} – ${fmt(this.endDate)}`;
    if (this.startDate) return `From ${fmt(this.startDate)}`;
    if (this.endDate) return `To ${fmt(this.endDate)}`;
    return '';
  }

  getContactRestrictionLabel(): string {
    if (this.selectedDoNotCall && this.selectedDoNotEmail) return 'No Call & No Email';
    if (this.selectedDoNotCall) return 'Do Not Call';
    if (this.selectedDoNotEmail) return 'Do Not Email';
    return '';
  }

  private emitFilters(): void {
    const filters: LeadFilters = {
      searchText: this.searchText || undefined,
      statusId:   this.selectedStatusIds[0] ?? undefined,
      ownerId:    this.selectedOwnerId    ?? undefined,
      sourceId:   this.selectedSourceId   ?? undefined,
      leadRating: this.selectedLeadRating.length ? this.selectedLeadRating : undefined,
      country:    this.selectedCountry    || undefined,
      industry:   this.selectedIndustry   || undefined,
      minScore:   this.selectedMinScore   ?? undefined,
      maxScore:   this.selectedMaxScore   ?? undefined,
      doNotCall:  this.selectedDoNotCall  || undefined,
      doNotEmail: this.selectedDoNotEmail || undefined,
      startDate:  this.startDate          ?? undefined,
      endDate:    this.endDate            ?? undefined,
    };
    this.filterService.setFilters(filters);
    this.filtersChanged.emit(filters);
  }
}
```

> **Note:** `statusId` uses single-value from the array (`selectedStatusIds[0]`) because `LeadSearchDto.StatusId` is a single `long?`. If multi-status support is needed later, add `StatusIds` to the DTO.

- [ ] **Step 2: Verify no TypeScript errors**

```powershell
cd frontend/eliteleads-ui && npx tsc --noEmit 2>&1 | head -30
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.ts
git commit -m "feat: reload filter options from API, add status/owner/source/contact filters"
```

---

## Task 4: Rewrite Filter Dialog HTML

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.html`

- [ ] **Step 1: Replace the entire template**

```html
<!-- Search + Advanced Filters button -->
<div class="filter-bar">
  <p-iconfield class="search-field">
    <p-inputicon styleClass="pi pi-search" />
    <input
      pInputText
      type="text"
      placeholder="Search by name, email, phone..."
      [(ngModel)]="searchText"
      (input)="onSearchChange()"
      (keyup.enter)="onSearchChange()"
    />
  </p-iconfield>
  <p-button
    label="Filters"
    icon="pi pi-sliders-h"
    severity="secondary"
    [outlined]="true"
    [badge]="activeFilterCount > 0 ? activeFilterCount.toString() : ''"
    badgeSeverity="info"
    (onClick)="openFiltersDialog()"
  />
</div>

<!-- Active filter pills -->
@if (hasActiveFilters()) {
  <div class="filter-pills">
    <span class="pills-label">Active filters:</span>
    @if (selectedStatusIds.length) {
      <p-chip [label]="'Status: ' + getStatusLabels()" [removable]="true" (onRemove)="clearFilter('status')" />
    }
    @if (selectedOwnerId) {
      <p-chip [label]="'Owner: ' + getLabel(ownerOptions, selectedOwnerId)" [removable]="true" (onRemove)="clearFilter('owner')" />
    }
    @if (selectedSourceId) {
      <p-chip [label]="'Source: ' + getLabel(sourceOptions, selectedSourceId)" [removable]="true" (onRemove)="clearFilter('source')" />
    }
    @if (selectedLeadRating.length) {
      <p-chip [label]="'Rating: ' + selectedLeadRating.join(', ')" [removable]="true" (onRemove)="clearFilter('rating')" />
    }
    @if (selectedCountry) {
      <p-chip [label]="'Country: ' + selectedCountry" [removable]="true" (onRemove)="clearFilter('country')" />
    }
    @if (selectedIndustry) {
      <p-chip [label]="'Industry: ' + selectedIndustry" [removable]="true" (onRemove)="clearFilter('industry')" />
    }
    @if (selectedMinScore != null || selectedMaxScore != null) {
      <p-chip [label]="'Score: ' + (selectedMinScore ?? 0) + '–' + (selectedMaxScore ?? 100)" [removable]="true" (onRemove)="clearFilter('score')" />
    }
    @if (selectedDoNotCall || selectedDoNotEmail) {
      <p-chip [label]="getContactRestrictionLabel()" [removable]="true" (onRemove)="clearFilter('contact')" />
    }
    @if (startDate || endDate) {
      <p-chip [label]="'Date: ' + getDateRangeLabel()" [removable]="true" (onRemove)="clearFilter('dates')" />
    }
    <p-button label="Clear all" severity="secondary" [text]="true" size="small" (onClick)="clearFilters()" />
  </div>
}

<!-- Advanced Filters Dialog -->
<p-dialog
  [(visible)]="showFiltersDialog"
  [modal]="true"
  [draggable]="false"
  [resizable]="false"
  [style]="{ width: 'min(560px, 95vw)' }"
>
  <ng-template #header>
    <div class="dialog-header">
      <div class="dialog-header-icon"><i class="pi pi-sliders-h"></i></div>
      <div>
        <div class="dialog-header-title">Filter Leads</div>
        <div class="dialog-header-sub">Narrow results by status, ownership, and attributes</div>
      </div>
    </div>
  </ng-template>

  <div class="filter-dialog-body">

    <!-- Row 1: Status + Owner -->
    <div class="filter-section">
      <div class="filter-section-title"><i class="pi pi-user"></i> Ownership & Status</div>
      <div class="two-col">
        <div class="field">
          <label>Status</label>
          <p-multiSelect
            [options]="statusOptions"
            [(ngModel)]="dlgStatusIds"
            optionLabel="label"
            optionValue="value"
            [maxSelectedLabels]="2"
            selectedItemsLabel="{0} selected"
            placeholder="Any status"
            styleClass="w-full"
          />
        </div>
        <div class="field">
          <label>Owner</label>
          <p-select
            [options]="ownerOptions"
            [(ngModel)]="dlgOwnerId"
            optionLabel="label"
            optionValue="value"
            placeholder="Any owner"
            [showClear]="true"
            styleClass="w-full"
          />
        </div>
      </div>
    </div>

    <div class="filter-divider"></div>

    <!-- Row 2: Qualification -->
    <div class="filter-section">
      <div class="filter-section-title"><i class="pi pi-star"></i> Qualification</div>
      <div class="two-col">
        <div class="field">
          <label>Lead Rating</label>
          <p-multiSelect
            [options]="leadRatingOptions"
            [(ngModel)]="dlgLeadRating"
            placeholder="Any rating"
            styleClass="w-full"
          />
        </div>
        <div class="field">
          <label>Source</label>
          <p-select
            [options]="sourceOptions"
            [(ngModel)]="dlgSourceId"
            optionLabel="label"
            optionValue="value"
            placeholder="Any source"
            [showClear]="true"
            styleClass="w-full"
          />
        </div>
      </div>
      <div class="two-col">
        <div class="field">
          <label>Min Score</label>
          <input type="number" pInputText [(ngModel)]="dlgMinScore" placeholder="0" min="0" max="100" class="w-full" />
        </div>
        <div class="field">
          <label>Max Score</label>
          <input type="number" pInputText [(ngModel)]="dlgMaxScore" placeholder="100" min="0" max="100" class="w-full" />
        </div>
      </div>
    </div>

    <div class="filter-divider"></div>

    <!-- Row 3: Location -->
    <div class="filter-section">
      <div class="filter-section-title"><i class="pi pi-map-marker"></i> Location</div>
      <div class="two-col">
        <div class="field">
          <label>Country</label>
          <input type="text" pInputText [(ngModel)]="dlgCountry" placeholder="e.g. United States" class="w-full" />
        </div>
        <div class="field">
          <label>Industry</label>
          <input type="text" pInputText [(ngModel)]="dlgIndustry" placeholder="e.g. Technology" class="w-full" />
        </div>
      </div>
    </div>

    <div class="filter-divider"></div>

    <!-- Row 4: Contact restrictions + Date -->
    <div class="filter-section">
      <div class="filter-section-title"><i class="pi pi-calendar"></i> Date & Contact Rules</div>
      <div class="field">
        <label>Created Between</label>
        <p-datepicker
          [(ngModel)]="dlgDateRange"
          selectionMode="range"
          [showIcon]="true"
          placeholder="Select date range"
          dateFormat="mm/dd/yy"
          styleClass="w-full"
        />
      </div>
      <div class="two-col" style="margin-top: 0.75rem;">
        <div class="field" style="display:flex; align-items:center; gap:0.5rem;">
          <p-checkbox [(ngModel)]="dlgDoNotCall" [binary]="true" inputId="dlgDoNotCall" />
          <label for="dlgDoNotCall">Do Not Call only</label>
        </div>
        <div class="field" style="display:flex; align-items:center; gap:0.5rem;">
          <p-checkbox [(ngModel)]="dlgDoNotEmail" [binary]="true" inputId="dlgDoNotEmail" />
          <label for="dlgDoNotEmail">Do Not Email only</label>
        </div>
      </div>
    </div>

  </div>

  <ng-template #footer>
    <div class="dialog-footer">
      <p-button label="Reset" icon="pi pi-refresh" severity="secondary" [text]="true" (onClick)="resetDialog()" />
      <p-button label="Apply Filters" icon="pi pi-check" (onClick)="applyAndClose()" />
    </div>
  </ng-template>
</p-dialog>
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.html
git commit -m "feat: redesign filter dialog with all API-supported fields"
```

---

## Task 5: Clean Up lead-list.component.ts

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.ts`

- [ ] **Step 1: Remove dead state and wire new filter fields**

Remove these class fields (they are now handled inside LeadFiltersComponent):
```typescript
statuses: Lookup[] = [];
selectedStatusId: number | null = null;
statusOptions: { label: string; value: number | null }[] = [];
```

Remove these methods:
```typescript
loadStatuses(): void { ... }
onStatusFilter(): void { ... }
```

In `ngOnInit()`, remove the call `this.loadStatuses();`

Update the `params` object inside `loadTrigger$.pipe(switchMap(...))` to:
```typescript
const params = {
  search:     this.currentFilters.searchText || undefined,
  statusId:   this.currentFilters.statusId   ?? undefined,
  ownerId:    this.currentFilters.ownerId    ?? undefined,
  sourceId:   this.currentFilters.sourceId   ?? undefined,
  leadRating: this.currentFilters.leadRating?.join(',') || undefined,
  country:    this.currentFilters.country    || undefined,
  industry:   this.currentFilters.industry   || undefined,
  minScore:   this.currentFilters.minScore   ?? undefined,
  maxScore:   this.currentFilters.maxScore   ?? undefined,
  doNotCall:  this.currentFilters.doNotCall  ?? undefined,
  doNotEmail: this.currentFilters.doNotEmail ?? undefined,
  page:       this.page,
  pageSize:   this.rows,
  sortDesc:   true,
};
```

Remove unused imports `Lookup` from model imports if no longer needed elsewhere.

- [ ] **Step 2: Verify TypeScript compiles**

```powershell
cd frontend/eliteleads-ui && npx tsc --noEmit 2>&1 | head -30
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.ts
git commit -m "refactor: remove dead statusId field, wire all filter params from LeadFilters"
```

---

## Task 6: Verify End-to-End in Browser

- [ ] **Step 1: Start the Angular dev server**

```powershell
cd frontend/eliteleads-ui && ng serve
```

- [ ] **Step 2: Manual verification checklist**

Open `http://localhost:4200/leads` and verify:

1. Click "Filters" button → dialog opens with: Status, Owner (loads real users), Rating, Source (loads real sources), Score, Country, Industry, Date range, Do Not Call / Do Not Email
2. Select a Status → click Apply → table reloads with status filter → pill appears in bar
3. Select an Owner → Apply → pills row shows owner name (not hardcoded)
4. Select Source → Apply → pills row shows source name
5. Set Score range → Apply → pills row shows range
6. Check "Do Not Call" → Apply → pill appears "Do Not Call"
7. Set date range → Apply → date pill appears
8. Click individual pill × → filter clears and table reloads
9. Click "Clear all" → all filters reset
10. Filter count badge on button updates correctly for each combination

- [ ] **Step 3: Final commit**

```bash
git add -A
git commit -m "feat: filter UI improvements complete — all API fields wired, dynamic options loaded"
```
