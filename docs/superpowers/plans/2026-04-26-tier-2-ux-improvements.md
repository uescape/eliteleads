# Tier 2 UX Improvements Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Enhance user experience across authenticated app with breadcrumb navigation, advanced lead filtering, consistent super admin styling, and in-app help documentation.

**Architecture:**

- Breadcrumbs: Service-based route tracking injected into layout
- Lead Filters: Angular component with multi-select dropdowns and search box
- Super Admin UI: PrimeNG Sakai component refactor with consistent styling
- Help Pages: Modular component structure with searchable documentation

**Tech Stack:** Angular (standalone components), PrimeNG Sakai template, TypeScript, RxJS

---

## Overview

**Tier 2 consists of 4 independent features in priority order:**

1. **Breadcrumb Navigation** (Task 1) - 1 day - Foundational quick win
2. **Advanced Lead Search & Filters** (Task 2) - 2-3 days - High-impact UX
3. **Super Admin UI Redesign** (Task 3) - 2-3 days - Visual consistency
4. **User Guide / Help Pages** (Task 4) - 2-3 days - Onboarding support

---

## Task 1: Breadcrumb Navigation

**Files:**

- Create: `frontend/eliteleads-ui/src/app/shared/services/breadcrumb.service.ts`
- Create: `frontend/eliteleads-ui/src/app/shared/components/breadcrumb/breadcrumb.component.ts`
- Create: `frontend/eliteleads-ui/src/app/shared/components/breadcrumb/breadcrumb.component.html`
- Create: `frontend/eliteleads-ui/src/app/shared/components/breadcrumb/breadcrumb.component.scss`
- Modify: `frontend/eliteleads-ui/src/app/layout/layout.component.html`
- Modify: `frontend/eliteleads-ui/src/app/layout/layout.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/app.routes.ts` (add breadcrumb data)

### Step 1.1: Create BreadcrumbService

```typescript
// frontend/eliteleads-ui/src/app/shared/services/breadcrumb.service.ts

import { Injectable } from "@angular/core";
import { BehaviorSubject, Observable } from "rxjs";

export interface Breadcrumb {
  label: string;
  url?: string;
  icon?: string;
}

@Injectable({
  providedIn: "root",
})
export class BreadcrumbService {
  private breadcrumbs$ = new BehaviorSubject<Breadcrumb[]>([
    { label: "Home", url: "/insights/dashboard", icon: "pi pi-home" },
  ]);

  constructor() {}

  getBreadcrumbs(): Observable<Breadcrumb[]> {
    return this.breadcrumbs$.asObservable();
  }

  setBreadcrumbs(breadcrumbs: Breadcrumb[]): void {
    // Always include Home as first breadcrumb
    const withHome = [
      { label: "Home", url: "/insights/dashboard", icon: "pi pi-home" },
      ...breadcrumbs,
    ];
    this.breadcrumbs$.next(withHome);
  }

  reset(): void {
    this.breadcrumbs$.next([
      { label: "Home", url: "/insights/dashboard", icon: "pi pi-home" },
    ]);
  }
}
```

### Step 1.2: Create BreadcrumbComponent

```typescript
// frontend/eliteleads-ui/src/app/shared/components/breadcrumb/breadcrumb.component.ts

import { Component, OnInit } from "@angular/core";
import { CommonModule } from "@angular/common";
import { RouterModule } from "@angular/router";
import { BreadcrumbModule } from "primeng/breadcrumb";
import {
  BreadcrumbService,
  Breadcrumb,
} from "../../services/breadcrumb.service";

@Component({
  selector: "app-breadcrumb",
  standalone: true,
  imports: [CommonModule, RouterModule, BreadcrumbModule],
  templateUrl: "./breadcrumb.component.html",
  styleUrls: ["./breadcrumb.component.scss"],
})
export class BreadcrumbComponent implements OnInit {
  breadcrumbs: Breadcrumb[] = [];

  constructor(private breadcrumbService: BreadcrumbService) {}

  ngOnInit(): void {
    this.breadcrumbService.getBreadcrumbs().subscribe((breadcrumbs) => {
      this.breadcrumbs = breadcrumbs;
    });
  }
}
```

### Step 1.3: Create BreadcrumbComponent Template

```html
<!-- frontend/eliteleads-ui/src/app/shared/components/breadcrumb/breadcrumb.component.html -->

<div class="breadcrumb-container">
  <nav aria-label="breadcrumb">
    <ol class="breadcrumb-list">
      <li
        *ngFor="let crumb of breadcrumbs; let last = last"
        class="breadcrumb-item"
      >
        <a
          *ngIf="!last && crumb.url"
          [routerLink]="crumb.url"
          class="breadcrumb-link"
        >
          <i
            *ngIf="crumb.icon"
            [class]="crumb.icon"
            class="breadcrumb-icon"
          ></i>
          {{ crumb.label }}
        </a>
        <span *ngIf="last" class="breadcrumb-current">
          <i
            *ngIf="crumb.icon"
            [class]="crumb.icon"
            class="breadcrumb-icon"
          ></i>
          {{ crumb.label }}
        </span>
        <span *ngIf="!last" class="breadcrumb-separator">/</span>
      </li>
    </ol>
  </nav>
</div>
```

### Step 1.4: Create BreadcrumbComponent Styles

```scss
// frontend/eliteleads-ui/src/app/shared/components/breadcrumb/breadcrumb.component.scss

.breadcrumb-container {
  padding: 12px 20px;

  border-bottom: 1px solid var(--border);
  margin-bottom: 20px;
}

.breadcrumb-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  align-items: center;
  gap: 4px;
  font-size: 14px;
}

.breadcrumb-item {
  display: flex;
  align-items: center;
  gap: 6px;
}

.breadcrumb-link {
  color: var(--color-blue);
  text-decoration: none;
  transition: color 0.3s ease;

  &:hover {
    color: var(--color-orange);
    text-decoration: underline;
  }
}

.breadcrumb-current {
  color: var(--text-primary);
  font-weight: 500;
}

.breadcrumb-separator {
  color: var(--text-muted);
  margin: 0 4px;
}

.breadcrumb-icon {
  font-size: 14px;
}
```

### Step 1.5: Add BreadcrumbComponent to Layout

```typescript
// frontend/eliteleads-ui/src/app/layout/layout.component.ts (modify imports)

import { BreadcrumbComponent } from "../shared/components/breadcrumb/breadcrumb.component";

@Component({
  // ... existing config
  imports: [
    // ... existing imports
    BreadcrumbComponent,
  ],
})
export class LayoutComponent {
  // ... existing code
}
```

```html
<!-- frontend/eliteleads-ui/src/app/layout/layout.component.html (add after header) -->

<app-breadcrumb></app-breadcrumb>
```

### Step 1.6: Update Routes with Breadcrumb Data

```typescript
// frontend/eliteleads-ui/src/app/app.routes.ts (add data property to routes)

export const routes: Routes = [
  { path: "", component: LandingComponent },
  { path: "pricing", component: PricingComponent },
  { path: "contact", component: ContactComponent },
  {
    path: "auth",
    component: AuthLayoutComponent,
    children: [
      { path: "login", component: LoginComponent },
      { path: "register", component: RegisterComponent },
    ],
  },
  {
    path: "insights",
    component: LayoutComponent,
    canActivate: [AuthGuard],
    children: [
      {
        path: "dashboard",
        component: InsightsComponent,
        data: { breadcrumbs: [] },
      },
      {
        path: "leads",
        component: LeadsComponent,
        data: { breadcrumbs: [{ label: "Leads" }] },
      },
      {
        path: "leads/pipeline",
        component: PipelineComponent,
        data: {
          breadcrumbs: [
            { label: "Leads", url: "/insights/leads" },
            { label: "Pipeline" },
          ],
        },
      },
      // Add breadcrumb data to all other routes similarly
    ],
  },
];
```

### Step 1.7: Implement Breadcrumb Updates in Route Resolver

```typescript
// Create in frontend/eliteleads-ui/src/app/shared/services/breadcrumb-resolver.service.ts

import { Injectable } from "@angular/core";
import { Router, NavigationEnd } from "@angular/router";
import { filter } from "rxjs/operators";
import { BreadcrumbService } from "./breadcrumb.service";

@Injectable({
  providedIn: "root",
})
export class BreadcrumbResolverService {
  constructor(
    private router: Router,
    private breadcrumbService: BreadcrumbService,
  ) {
    this.initializeBreadcrumbs();
  }

  private initializeBreadcrumbs(): void {
    this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => {
        const route = this.router.routerState.root.firstChild;
        if (route?.data && route.data["breadcrumbs"]) {
          this.breadcrumbService.setBreadcrumbs(route.data["breadcrumbs"]);
        } else {
          this.breadcrumbService.reset();
        }
      });
  }
}
```

### Step 1.8: Register BreadcrumbResolverService in App Component

```typescript
// frontend/eliteleads-ui/src/app/app.component.ts (add to providers)

import { BreadcrumbResolverService } from "./shared/services/breadcrumb-resolver.service";

@Component({
  // ... existing config
  providers: [
    // ... existing providers
    BreadcrumbResolverService,
  ],
})
export class AppComponent {
  // ... existing code
}
```

### Step 1.9: Test Breadcrumbs

- [ ] Navigate to `/insights/dashboard` - breadcrumb shows "Home" only
- [ ] Navigate to `/insights/leads` - breadcrumb shows "Home / Leads"
- [ ] Navigate to `/insights/leads/pipeline` - breadcrumb shows "Home / Leads / Pipeline"
- [ ] Click breadcrumb links - navigates correctly
- [ ] Breadcrumb styling matches app theme (dark/light mode)

### Step 1.10: Commit

```bash
git add frontend/eliteleads-ui/src/app/shared/services/breadcrumb.service.ts
git add frontend/eliteleads-ui/src/app/shared/services/breadcrumb-resolver.service.ts
git add frontend/eliteleads-ui/src/app/shared/components/breadcrumb/
git add frontend/eliteleads-ui/src/app/layout/layout.component.*
git add frontend/eliteleads-ui/src/app/app.routes.ts
git commit -m "feat: add breadcrumb navigation to all nested pages"
```

---

## Task 2: Advanced Lead Search & Filters

**Files:**

- Create: `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.scss`
- Create: `frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/leads/leads.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/leads/leads.component.html`

### Step 2.1: Create LeadFilterService

```typescript
// frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts

import { Injectable } from "@angular/core";
import { BehaviorSubject, Observable } from "rxjs";

export interface LeadFilters {
  searchText?: string;
  stages?: string[];
  owner?: string;
  startDate?: Date;
  endDate?: Date;
  source?: string;
}

@Injectable({
  providedIn: "root",
})
export class LeadFilterService {
  private filters$ = new BehaviorSubject<LeadFilters>({});
  private pipelineStages = [
    "New",
    "Contacted",
    "Qualified",
    "Proposal",
    "Negotiation",
    "Won",
    "Lost",
  ];
  private sources = [
    "Website",
    "Referral",
    "Direct",
    "Marketplace",
    "Campaign",
  ];

  constructor() {}

  getFilters(): Observable<LeadFilters> {
    return this.filters$.asObservable();
  }

  setFilters(filters: LeadFilters): void {
    this.filters$.next(filters);
  }

  updateFilter(key: keyof LeadFilters, value: any): void {
    const current = this.filters$.value;
    this.filters$.next({ ...current, [key]: value });
  }

  clearFilters(): void {
    this.filters$.next({});
  }

  getPipelineStages(): string[] {
    return this.pipelineStages;
  }

  getSources(): string[] {
    return this.sources;
  }

  hasActiveFilters(): boolean {
    const filters = this.filters$.value;
    return Object.keys(filters).some(
      (key) =>
        filters[key as keyof LeadFilters] !== undefined &&
        filters[key as keyof LeadFilters] !== "",
    );
  }
}
```

### Step 2.2: Create LeadFiltersComponent

```typescript
// frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.ts

import { Component, OnInit, Output, EventEmitter } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { MultiSelectModule } from "primeng/multiselect";
import { CalendarModule } from "primeng/calendar";
import { InputTextModule } from "primeng/inputtext";
import { ButtonModule } from "primeng/button";
import { DropdownModule } from "primeng/dropdown";
import {
  LeadFilterService,
  LeadFilters,
} from "../../../../shared/services/lead-filter.service";

@Component({
  selector: "app-lead-filters",
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MultiSelectModule,
    CalendarModule,
    InputTextModule,
    ButtonModule,
    DropdownModule,
  ],
  templateUrl: "./lead-filters.component.html",
  styleUrls: ["./lead-filters.component.scss"],
})
export class LeadFiltersComponent implements OnInit {
  @Output() filtersChanged = new EventEmitter<LeadFilters>();

  searchText: string = "";
  selectedStages: string[] = [];
  selectedOwner: string = "";
  startDate: Date | null = null;
  endDate: Date | null = null;
  selectedSource: string = "";

  pipelineStages: string[] = [];
  sources: string[] = [];
  owners: any[] = []; // Load from API in real implementation

  showFilters = false;

  constructor(private filterService: LeadFilterService) {}

  ngOnInit(): void {
    this.pipelineStages = this.filterService.getPipelineStages();
    this.sources = this.filterService.getSources();
    this.loadOwners();
  }

  loadOwners(): void {
    // TODO: Load from API - for now mock data
    this.owners = [
      { label: "John Doe", value: "john-doe" },
      { label: "Jane Smith", value: "jane-smith" },
      { label: "Bob Johnson", value: "bob-johnson" },
    ];
  }

  applyFilters(): void {
    const filters: LeadFilters = {
      searchText: this.searchText || undefined,
      stages: this.selectedStages.length > 0 ? this.selectedStages : undefined,
      owner: this.selectedOwner || undefined,
      startDate: this.startDate || undefined,
      endDate: this.endDate || undefined,
      source: this.selectedSource || undefined,
    };

    this.filterService.setFilters(filters);
    this.filtersChanged.emit(filters);
  }

  clearFilters(): void {
    this.searchText = "";
    this.selectedStages = [];
    this.selectedOwner = "";
    this.startDate = null;
    this.endDate = null;
    this.selectedSource = "";

    this.filterService.clearFilters();
    this.filtersChanged.emit({});
  }

  toggleFilters(): void {
    this.showFilters = !this.showFilters;
  }

  hasActiveFilters(): boolean {
    return this.filterService.hasActiveFilters();
  }
}
```

### Step 2.3: Create LeadFiltersComponent Template

```html
<!-- frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.html -->

<div class="lead-filters-container">
  <!-- Search Box -->
  <div class="search-box">
    <span class="p-input-icon-left">
      <i class="pi pi-search"></i>
      <input
        pInputText
        type="text"
        placeholder="Search by name, email, phone..."
        [(ngModel)]="searchText"
        (keyup.enter)="applyFilters()"
        class="search-input"
      />
    </span>
    <button
      pButton
      type="button"
      [label]="showFilters ? 'Hide Filters' : 'Show Filters'"
      icon="pi pi-sliders-h"
      (click)="toggleFilters()"
      class="filter-toggle-btn"
    ></button>
  </div>

  <!-- Advanced Filters (Collapsible) -->
  <div class="filters-panel" *ngIf="showFilters">
    <div class="filter-row">
      <!-- Pipeline Stages -->
      <div class="filter-group">
        <label>Pipeline Stages</label>
        <p-multiSelect
          [options]="pipelineStages"
          [(ngModel)]="selectedStages"
          [maxSelectedLabels]="2"
          selectedItemsLabel="{0} stages selected"
          placeholder="Select stages..."
        ></p-multiSelect>
      </div>

      <!-- Owner -->
      <div class="filter-group">
        <label>Lead Owner</label>
        <p-dropdown
          [options]="owners"
          [(ngModel)]="selectedOwner"
          placeholder="Select owner..."
          optionLabel="label"
          optionValue="value"
        ></p-dropdown>
      </div>

      <!-- Source -->
      <div class="filter-group">
        <label>Source</label>
        <p-dropdown
          [options]="sources"
          [(ngModel)]="selectedSource"
          placeholder="Select source..."
        ></p-dropdown>
      </div>
    </div>

    <!-- Date Range -->
    <div class="filter-row">
      <div class="filter-group">
        <label>From Date</label>
        <p-calendar
          [(ngModel)]="startDate"
          [showIcon]="true"
          placeholder="Select start date"
          dateFormat="mm/dd/yy"
        ></p-calendar>
      </div>

      <div class="filter-group">
        <label>To Date</label>
        <p-calendar
          [(ngModel)]="endDate"
          [showIcon]="true"
          placeholder="Select end date"
          dateFormat="mm/dd/yy"
        ></p-calendar>
      </div>
    </div>

    <!-- Action Buttons -->
    <div class="filter-actions">
      <button
        pButton
        type="button"
        label="Apply Filters"
        icon="pi pi-check"
        (click)="applyFilters()"
        class="apply-btn"
      ></button>
      <button
        pButton
        type="button"
        label="Clear Filters"
        icon="pi pi-times"
        (click)="clearFilters()"
        [disabled]="!hasActiveFilters()"
        class="clear-btn"
      ></button>
    </div>
  </div>
</div>
```

### Step 2.4: Create LeadFiltersComponent Styles

```scss
// frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.scss

.lead-filters-container {
  border: 1px solid var(--border);
  border-radius: 8px;
  padding: 16px;
  margin-bottom: 20px;
}

.search-box {
  display: flex;
  gap: 12px;
  margin-bottom: 12px;

  .search-input {
    width: 100%;
  }

  .filter-toggle-btn {
    white-space: nowrap;
  }
}

.filters-panel {
  border-top: 1px solid var(--border);
  padding-top: 16px;
  animation: slideDown 0.3s ease;
}

.filter-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 16px;
  margin-bottom: 16px;
}

.filter-group {
  display: flex;
  flex-direction: column;
  gap: 6px;

  label {
    font-weight: 600;
    font-size: 13px;
    color: var(--text-primary);
    text-transform: uppercase;
  }
}

.filter-actions {
  display: flex;
  gap: 12px;
  margin-top: 16px;
  border-top: 1px solid var(--border);
  padding-top: 16px;

  .apply-btn {
    background: var(--color-blue);
    color: white;
  }

  .clear-btn {
    background: transparent;
    color: var(--text-secondary);
  }
}

@keyframes slideDown {
  from {
    opacity: 0;
    transform: translateY(-10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@media (max-width: 768px) {
  .search-box {
    flex-direction: column;
  }

  .filter-row {
    grid-template-columns: 1fr;
  }
}
```

### Step 2.5: Integrate Filters into LeadsComponent

```typescript
// Modify frontend/eliteleads-ui/src/app/features/leads/leads.component.ts

import { LeadFiltersComponent } from "./components/lead-filters/lead-filters.component";
import {
  LeadFilterService,
  LeadFilters,
} from "../../shared/services/lead-filter.service";

@Component({
  // ... existing config
  imports: [
    // ... existing imports
    LeadFiltersComponent,
  ],
})
export class LeadsComponent implements OnInit {
  leads: any[] = [];
  filteredLeads: any[] = [];

  constructor(
    private leadService: LeadService,
    private filterService: LeadFilterService,
  ) {}

  ngOnInit(): void {
    this.loadLeads();
    this.filterService.getFilters().subscribe((filters) => {
      this.applyFilters(filters);
    });
  }

  loadLeads(): void {
    this.leadService.getLeads().subscribe((leads) => {
      this.leads = leads;
      this.filteredLeads = leads;
    });
  }

  applyFilters(filters: LeadFilters): void {
    this.filteredLeads = this.leads.filter((lead) => {
      if (filters.searchText) {
        const search = filters.searchText.toLowerCase();
        const matchesSearch =
          lead.name?.toLowerCase().includes(search) ||
          lead.email?.toLowerCase().includes(search) ||
          lead.phone?.toLowerCase().includes(search);
        if (!matchesSearch) return false;
      }

      if (filters.stages && filters.stages.length > 0) {
        if (!filters.stages.includes(lead.stage)) return false;
      }

      if (filters.owner && lead.ownerId !== filters.owner) {
        return false;
      }

      if (filters.source && lead.source !== filters.source) {
        return false;
      }

      if (filters.startDate && new Date(lead.createdAt) < filters.startDate) {
        return false;
      }

      if (filters.endDate && new Date(lead.createdAt) > filters.endDate) {
        return false;
      }

      return true;
    });
  }

  onFiltersChanged(filters: LeadFilters): void {
    this.applyFilters(filters);
  }
}
```

### Step 2.6: Update LeadsComponent Template

```html
<!-- Modify frontend/eliteleads-ui/src/app/features/leads/leads.component.html -->

<app-lead-filters
  (filtersChanged)="onFiltersChanged($event)"
></app-lead-filters>

<!-- Lead table showing filteredLeads instead of leads -->
<p-table [value]="filteredLeads" ...>
  <!-- existing table columns -->
</p-table>
```

### Step 2.7: Test Lead Filters

- [ ] Open Leads page
- [ ] Search box filters by name, email, phone
- [ ] Click "Show Filters" to expand advanced filters
- [ ] Multi-select Pipeline Stages works
- [ ] Owner dropdown filters correctly
- [ ] Source dropdown filters correctly
- [ ] Date range filtering works
- [ ] "Apply Filters" button applies all selected filters
- [ ] "Clear Filters" button clears all filters and shows all leads
- [ ] Filters persist when navigating away and back
- [ ] Responsive on mobile (filters stack vertically)

### Step 2.8: Commit

```bash
git add frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts
git add frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/
git add frontend/eliteleads-ui/src/app/features/leads/leads.component.*
git commit -m "feat: add advanced lead search and filtering with multi-select filters"
```

---

## Task 3: Super Admin UI Redesign

**Files:**

- Modify: `frontend/eliteleads-ui/src/app/features/admin/super-admin/*` (all pages)
- Create: `frontend/eliteleads-ui/src/app/features/admin/super-admin/shared/super-admin-layout.component.ts`
- Modify: All .scss files to use PrimeNG Sakai patterns

**Note:** This is a larger refactor. Focus on:

1. Replace custom HTML tables with p-table
2. Replace custom cards with p-card
3. Use consistent colors from CSS variables
4. Update typography to match Sakai
5. Use PrimeNG buttons, dialogs, menus

### Step 3.1: Create SuperAdminLayout Component

```typescript
// frontend/eliteleads-ui/src/app/features/admin/super-admin/shared/super-admin-layout.component.ts

import { Component } from "@angular/core";
import { CommonModule } from "@angular/common";
import { RouterModule } from "@angular/router";
import { CardModule } from "primeng/card";

@Component({
  selector: "app-super-admin-layout",
  standalone: true,
  imports: [CommonModule, RouterModule, CardModule],
  template: `
    <div class="super-admin-container">
      <div class="super-admin-header">
        <h1>Super Admin Dashboard</h1>
        <p>Manage plans, agencies, and system settings</p>
      </div>
      <router-outlet></router-outlet>
    </div>
  `,
  styles: [
    `
      .super-admin-container {
        padding: 24px;
        margin: 0 auto;
      }

      .super-admin-header {
        margin-bottom: 32px;

        h1 {
          font-size: 28px;
          font-weight: 700;
          color: var(--text-primary);
          margin: 0 0 8px 0;
        }

        p {
          color: var(--text-secondary);
          font-size: 14px;
          margin: 0;
        }
      }
    `,
  ],
})
export class SuperAdminLayoutComponent {}
```

### Step 3.2: Refactor SubscriptionPlansComponent

```typescript
// Existing file: frontend/eliteleads-ui/src/app/features/admin/super-admin/subscription-plans/subscription-plans.component.ts

import { Component, OnInit } from "@angular/core";
import { CommonModule } from "@angular/common";
import { TableModule } from "primeng/table";
import { ButtonModule } from "primeng/button";
import { DialogModule } from "primeng/dialog";
import { CardModule } from "primeng/card";
import { FormsModule } from "@angular/forms";
import { InputTextModule } from "primeng/inputtext";
import { InputNumberModule } from "primeng/inputnumber";

@Component({
  selector: "app-subscription-plans",
  standalone: true,
  imports: [
    CommonModule,
    TableModule,
    ButtonModule,
    DialogModule,
    CardModule,
    FormsModule,
    InputTextModule,
    InputNumberModule,
  ],
  templateUrl: "./subscription-plans.component.html",
  styleUrls: ["./subscription-plans.component.scss"],
})
export class SubscriptionPlansComponent implements OnInit {
  plans: any[] = [];
  selectedPlan: any;
  displayDialog: boolean = false;

  constructor(private adminService: AdminService) {}

  ngOnInit(): void {
    this.loadPlans();
  }

  loadPlans(): void {
    this.adminService.getSubscriptionPlans().subscribe((plans) => {
      this.plans = plans;
    });
  }

  editPlan(plan: any): void {
    this.selectedPlan = { ...plan };
    this.displayDialog = true;
  }

  savePlan(): void {
    this.adminService
      .updateSubscriptionPlan(this.selectedPlan)
      .subscribe(() => {
        this.displayDialog = false;
        this.loadPlans();
      });
  }

  deletePlan(plan: any): void {
    if (confirm("Are you sure you want to delete this plan?")) {
      this.adminService.deleteSubscriptionPlan(plan.id).subscribe(() => {
        this.loadPlans();
      });
    }
  }
}
```

### Step 3.3: Refactor SubscriptionPlansComponent Template

```html
<!-- frontend/eliteleads-ui/src/app/features/admin/super-admin/subscription-plans/subscription-plans.component.html -->

<p-card class="subscription-plans-card">
  <ng-template pTemplate="header">
    <div class="card-header">
      <h2>Subscription Plans</h2>
      <button
        pButton
        type="button"
        label="New Plan"
        icon="pi pi-plus"
        class="new-plan-btn"
      ></button>
    </div>
  </ng-template>

  <p-table
    [value]="plans"
    responsiveLayout="scroll"
    [rows]="10"
    [paginator]="true"
    styleClass="p-datatable-striped"
  >
    <ng-template pTemplate="header">
      <tr>
        <th pSortableColumn="name">
          Name <p-sortIcon field="name"></p-sortIcon>
        </th>
        <th pSortableColumn="price">
          Price <p-sortIcon field="price"></p-sortIcon>
        </th>
        <th pSortableColumn="maxLeads">
          Max Leads <p-sortIcon field="maxLeads"></p-sortIcon>
        </th>
        <th>Actions</th>
      </tr>
    </ng-template>
    <ng-template pTemplate="body" let-plan>
      <tr>
        <td>{{ plan.name }}</td>
        <td>${{ plan.price }}</td>
        <td>{{ plan.maxLeads }}</td>
        <td>
          <button
            pButton
            type="button"
            icon="pi pi-pencil"
            class="p-button-rounded p-button-text"
            (click)="editPlan(plan)"
          ></button>
          <button
            pButton
            type="button"
            icon="pi pi-trash"
            class="p-button-rounded p-button-text p-button-danger"
            (click)="deletePlan(plan)"
          ></button>
        </td>
      </tr>
    </ng-template>
  </p-table>
</p-card>

<!-- Edit Dialog -->
<p-dialog
  [(visible)]="displayDialog"
  [header]="'Edit Plan'"
  [modal]="true"
  [style]="{ width: '50vw' }"
>
  <div class="form-group">
    <label>Name</label>
    <input pInputText [(ngModel)]="selectedPlan.name" class="w-full" />
  </div>

  <div class="form-group">
    <label>Price</label>
    <p-inputNumber
      [(ngModel)]="selectedPlan.price"
      mode="currency"
      currency="USD"
      [useGrouping]="true"
    ></p-inputNumber>
  </div>

  <div class="form-group">
    <label>Max Leads</label>
    <p-inputNumber
      [(ngModel)]="selectedPlan.maxLeads"
      [useGrouping]="true"
    ></p-inputNumber>
  </div>

  <ng-template pTemplate="footer">
    <button
      pButton
      type="button"
      label="Cancel"
      (click)="displayDialog = false"
      class="p-button-text"
    ></button>
    <button
      pButton
      type="button"
      label="Save"
      (click)="savePlan()"
      icon="pi pi-check"
    ></button>
  </ng-template>
</p-dialog>
```

### Step 3.4: Update Super Admin SCSS

```scss
// frontend/eliteleads-ui/src/app/features/admin/super-admin/subscription-plans/subscription-plans.component.scss

.subscription-plans-card {
  ::ng-deep {
    .p-card-header {
      padding: 0;
    }

    .p-card-body {
      padding: 20px;
    }
  }
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 20px;
  border-bottom: 1px solid var(--border);

  h2 {
    font-size: 20px;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0;
  }
}

.new-plan-btn {
  background: var(--color-blue) !important;
  color: white !important;
}

.form-group {
  margin-bottom: 16px;

  label {
    display: block;
    margin-bottom: 8px;
    font-weight: 600;
    color: var(--text-primary);
  }

  input,
  select {
    width: 100%;
    padding: 8px 12px;
    border: 1px solid var(--border);
    border-radius: 4px;
    font-size: 14px;
  }
}
```

### Step 3.5: Apply Same Pattern to Other Super Admin Pages

Repeat Steps 3.2-3.4 for:

- `marketplace-config.component.ts`
- `masking-config.component.ts`
- `agency-list.component.ts`

Focus on:

1. Use p-table instead of custom tables
2. Use p-card for layouts
3. Use p-dialog for modals
4. Use PrimeNG buttons
5. Consistent color scheme from CSS variables

### Step 3.6: Test Super Admin UI

- [ ] SubscriptionPlans page loads with PrimeNG table
- [ ] Edit button opens p-dialog
- [ ] Save button updates plan and closes dialog
- [ ] Delete button removes plan
- [ ] Sorting works on table columns
- [ ] Pagination works if multiple plans
- [ ] Dark/light mode works on all pages
- [ ] All pages follow consistent styling
- [ ] No console errors

### Step 3.7: Commit

```bash
git add frontend/eliteleads-ui/src/app/features/admin/super-admin/
git commit -m "refactor: redesign Super Admin UI with PrimeNG Sakai components"
```

---

## Task 4: User Guide / Help Pages

**Files:**

- Create: `frontend/eliteleads-ui/src/app/features/help/help.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/help/help.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/help/help.component.scss`
- Create: `frontend/eliteleads-ui/src/app/features/help/pages/*` (individual help pages)
- Create: `frontend/eliteleads-ui/src/app/shared/services/help.service.ts`

### Step 4.1: Create HelpService

```typescript
// frontend/eliteleads-ui/src/app/shared/services/help.service.ts

import { Injectable } from "@angular/core";

export interface HelpTopic {
  id: string;
  title: string;
  category: string;
  description: string;
  content: string;
  keywords: string[];
  icon: string;
}

@Injectable({
  providedIn: "root",
})
export class HelpService {
  private helpTopics: HelpTopic[] = [
    // Getting Started
    {
      id: "registration",
      title: "Registration & Profile Setup",
      category: "Getting Started",
      description: "Create your EliteLeads account and set up your profile",
      content: `
        <h3>How to Register</h3>
        <ol>
          <li>Click "Sign Up" on the landing page</li>
          <li>Enter your email and password</li>
          <li>Verify your email address</li>
          <li>Complete your profile with company name and phone</li>
        </ol>
      `,
      keywords: ["register", "signup", "account", "profile"],
      icon: "pi pi-user",
    },
    {
      id: "team-invitation",
      title: "Invite Team Members",
      category: "Getting Started",
      description: "Add team members to your EliteLeads account",
      content: `
        <h3>How to Invite Team Members</h3>
        <ol>
          <li>Go to Settings > Team Members</li>
          <li>Click "Invite Member"</li>
          <li>Enter their email address</li>
          <li>Select their role (Sales Rep, Manager, Admin)</li>
          <li>Send invitation</li>
        </ol>
      `,
      keywords: ["team", "invite", "member", "user"],
      icon: "pi pi-users",
    },
    // Lead Management
    {
      id: "import-leads",
      title: "Import Leads",
      category: "Lead Management",
      description: "Add leads to your account via CSV upload or API",
      content: `
        <h3>How to Import Leads</h3>
        <p>EliteLeads supports bulk lead import via CSV file.</p>
        <ol>
          <li>Go to Data Integration > Bulk Import</li>
          <li>Download the CSV template</li>
          <li>Fill in your lead data</li>
          <li>Upload the file</li>
          <li>Map columns to lead fields</li>
          <li>Review and confirm import</li>
        </ol>
      `,
      keywords: ["import", "upload", "csv", "bulk", "leads"],
      icon: "pi pi-upload",
    },
    {
      id: "pipeline-management",
      title: "Manage Your Pipeline",
      category: "Lead Management",
      description: "Organize leads through stages and track progress",
      content: `
        <h3>Pipeline Stages</h3>
        <p>The default pipeline includes these stages:</p>
        <ul>
          <li><strong>New</strong> - Recently added leads</li>
          <li><strong>Contacted</strong> - Initial contact made</li>
          <li><strong>Qualified</strong> - Meets requirements</li>
          <li><strong>Proposal</strong> - Proposal sent</li>
          <li><strong>Negotiation</strong> - Terms discussed</li>
          <li><strong>Won</strong> - Deal closed</li>
          <li><strong>Lost</strong> - Deal lost</li>
        </ul>
      `,
      keywords: ["pipeline", "stage", "kanban", "workflow"],
      icon: "pi pi-sitemap",
    },
    // Campaigns
    {
      id: "create-campaign",
      title: "Create a Campaign",
      category: "Campaigns",
      description: "Launch marketing or sales campaigns",
      content: `
        <h3>How to Create a Campaign</h3>
        <ol>
          <li>Go to Leads > Campaigns</li>
          <li>Click "New Campaign"</li>
          <li>Enter campaign name and description</li>
          <li>Set campaign type (Email, Phone, etc.)</li>
          <li>Add leads to campaign</li>
          <li>Launch campaign</li>
        </ol>
      `,
      keywords: ["campaign", "create", "launch", "marketing"],
      icon: "pi pi-send",
    },
    // Marketplace
    {
      id: "browse-marketplace",
      title: "Browse the Marketplace",
      category: "Marketplace",
      description: "Find and purchase high-quality leads",
      content: `
        <h3>How to Browse Leads</h3>
        <ol>
          <li>Go to Marketplace</li>
          <li>Filter by industry, location, company size</li>
          <li>View lead preview</li>
          <li>Check pricing and credits required</li>
          <li>Click "Purchase" to add to your account</li>
        </ol>
      `,
      keywords: ["marketplace", "purchase", "browse", "leads"],
      icon: "pi pi-shopping-cart",
    },
    // Reports & Analytics
    {
      id: "view-insights",
      title: "View Insights & Reports",
      category: "Reports",
      description: "Track performance metrics and analytics",
      content: `
        <h3>Available Reports</h3>
        <ul>
          <li><strong>Dashboard</strong> - Overview of key metrics</li>
          <li><strong>Lead Velocity</strong> - How fast leads move through pipeline</li>
          <li><strong>Conversion Rates</strong> - Win/loss analysis</li>
          <li><strong>Performance by Source</strong> - Which sources perform best</li>
        </ul>
      `,
      keywords: ["insights", "reports", "analytics", "dashboard"],
      icon: "pi pi-chart-bar",
    },
  ];

  getTopics(): HelpTopic[] {
    return this.helpTopics;
  }

  getTopicById(id: string): HelpTopic | undefined {
    return this.helpTopics.find((t) => t.id === id);
  }

  getTopicsByCategory(category: string): HelpTopic[] {
    return this.helpTopics.filter((t) => t.category === category);
  }

  getCategories(): string[] {
    return Array.from(new Set(this.helpTopics.map((t) => t.category)));
  }

  searchTopics(searchTerm: string): HelpTopic[] {
    const term = searchTerm.toLowerCase();
    return this.helpTopics.filter(
      (topic) =>
        topic.title.toLowerCase().includes(term) ||
        topic.description.toLowerCase().includes(term) ||
        topic.keywords.some((k) => k.toLowerCase().includes(term)),
    );
  }
}
```

### Step 4.2: Create HelpComponent

```typescript
// frontend/eliteleads-ui/src/app/features/help/help.component.ts

import { Component, OnInit } from "@angular/core";
import { CommonModule } from "@angular/common";
import { RouterModule, ActivatedRoute } from "@angular/router";
import { FormsModule } from "@angular/forms";
import { InputTextModule } from "primeng/inputtext";
import { CardModule } from "primeng/card";
import { AccordionModule } from "primeng/accordion";
import { HelpService, HelpTopic } from "../../shared/services/help.service";

@Component({
  selector: "app-help",
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    FormsModule,
    InputTextModule,
    CardModule,
    AccordionModule,
  ],
  templateUrl: "./help.component.html",
  styleUrls: ["./help.component.scss"],
})
export class HelpComponent implements OnInit {
  allTopics: HelpTopic[] = [];
  filteredTopics: HelpTopic[] = [];
  categories: string[] = [];
  selectedCategory: string = "";
  searchTerm: string = "";
  selectedTopic: HelpTopic | null = null;

  constructor(
    private helpService: HelpService,
    private route: ActivatedRoute,
  ) {}

  ngOnInit(): void {
    this.allTopics = this.helpService.getTopics();
    this.categories = this.helpService.getCategories();
    this.filteredTopics = this.allTopics;

    // Check if topic ID is in route
    this.route.queryParams.subscribe((params) => {
      if (params["topic"]) {
        this.selectedTopic =
          this.helpService.getTopicById(params["topic"]) || null;
      }
    });
  }

  filterByCategory(category: string): void {
    this.selectedCategory = category;
    if (category) {
      this.filteredTopics = this.helpService.getTopicsByCategory(category);
    } else {
      this.filteredTopics = this.allTopics;
    }
  }

  onSearch(): void {
    if (this.searchTerm.trim()) {
      this.filteredTopics = this.helpService.searchTopics(this.searchTerm);
      this.selectedCategory = "";
    } else {
      this.filteredTopics = this.allTopics;
    }
  }

  selectTopic(topic: HelpTopic): void {
    this.selectedTopic = topic;
  }

  closeTopic(): void {
    this.selectedTopic = null;
  }
}
```

### Step 4.3: Create HelpComponent Template

```html
<!-- frontend/eliteleads-ui/src/app/features/help/help.component.html -->

<div class="help-container">
  <div class="help-header">
    <h1>Help & Documentation</h1>
    <p>Find answers and learn how to use EliteLeads</p>
  </div>

  <!-- Search Box -->
  <div class="help-search">
    <span class="p-input-icon-left">
      <i class="pi pi-search"></i>
      <input
        pInputText
        type="text"
        placeholder="Search help topics..."
        [(ngModel)]="searchTerm"
        (keyup)="onSearch()"
        class="search-input"
      />
    </span>
  </div>

  <!-- Main Content -->
  <div class="help-content">
    <!-- Categories Sidebar -->
    <div class="help-sidebar">
      <h3>Categories</h3>
      <div class="category-list">
        <button
          *ngFor="let cat of categories"
          (click)="filterByCategory(cat)"
          [class.active]="selectedCategory === cat"
          class="category-btn"
        >
          {{ cat }}
        </button>
        <button
          *ngIf="selectedCategory"
          (click)="filterByCategory('')"
          class="category-btn clear-btn"
        >
          Clear Filter
        </button>
      </div>
    </div>

    <!-- Main Panel -->
    <div class="help-main">
      <!-- Topic List or Detail View -->
      <div *ngIf="!selectedTopic" class="topics-list">
        <p-card *ngFor="let topic of filteredTopics" class="topic-card">
          <ng-template pTemplate="header">
            <div class="topic-header">
              <i [class]="topic.icon" class="topic-icon"></i>
              <h3>{{ topic.title }}</h3>
            </div>
          </ng-template>
          <p>{{ topic.description }}</p>
          <button
            type="button"
            pButton
            label="Read More"
            icon="pi pi-arrow-right"
            (click)="selectTopic(topic)"
            class="read-more-btn"
          ></button>
        </p-card>

        <div *ngIf="filteredTopics.length === 0" class="no-results">
          <p>No topics found. Try a different search or category.</p>
        </div>
      </div>

      <!-- Topic Detail -->
      <div *ngIf="selectedTopic" class="topic-detail">
        <button
          pButton
          type="button"
          label="Back"
          icon="pi pi-arrow-left"
          (click)="closeTopic()"
          class="back-btn"
        ></button>

        <p-card>
          <ng-template pTemplate="header">
            <div class="detail-header">
              <i [class]="selectedTopic.icon" class="detail-icon"></i>
              <div>
                <h2>{{ selectedTopic.title }}</h2>
                <p class="category-badge">{{ selectedTopic.category }}</p>
              </div>
            </div>
          </ng-template>

          <div class="topic-content" [innerHTML]="selectedTopic.content"></div>
        </p-card>
      </div>
    </div>
  </div>
</div>
```

### Step 4.4: Create HelpComponent Styles

```scss
// frontend/eliteleads-ui/src/app/features/help/help.component.scss

.help-container {
  padding: 24px;
  max-width: 1200px;
  margin: 0 auto;
}

.help-header {
  margin-bottom: 32px;
  text-align: center;

  h1 {
    font-size: 32px;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0 0 8px 0;
  }

  p {
    color: var(--text-secondary);
    font-size: 16px;
    margin: 0;
  }
}

.help-search {
  display: flex;
  justify-content: center;
  margin-bottom: 32px;

  .search-input {
    width: 100%;
    max-width: 500px;
    padding: 12px 16px;
    font-size: 16px;
  }
}

.help-content {
  display: grid;
  grid-template-columns: 250px 1fr;
  gap: 32px;
}

.help-sidebar {
  h3 {
    font-size: 16px;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0 0 16px 0;
  }
}

.category-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.category-btn {
  padding: 12px 16px;
  border: 1px solid var(--border);

  color: var(--text-primary);
  border-radius: 6px;
  cursor: pointer;
  text-align: left;
  transition: all 0.3s ease;

  &:hover {
    border-color: var(--color-blue);
    background: var(--color-blue);
    color: white;
  }

  &.active {
    background: var(--color-blue);
    color: white;
    border-color: var(--color-blue);
  }

  &.clear-btn {
    margin-top: 12px;
    border-top: 1px solid var(--border);
    padding-top: 20px;
  }
}

.help-main {
  min-height: 400px;
}

.topics-list {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
  gap: 20px;
}

.topic-card {
  cursor: pointer;
  transition: all 0.3s ease;

  &:hover {
    transform: translateY(-4px);
    box-shadow: var(--shadow-lg);
  }
}

.topic-header {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 16px;

  .topic-icon {
    font-size: 24px;
    color: var(--color-blue);
  }

  h3 {
    font-size: 16px;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0;
  }
}

.read-more-btn {
  margin-top: 12px;
  background: var(--color-blue) !important;
  color: white !important;
}

.no-results {
  text-align: center;
  padding: 40px 20px;
  color: var(--text-secondary);
}

.topic-detail {
  animation: slideIn 0.3s ease;
}

.back-btn {
  margin-bottom: 20px;
}

.detail-header {
  display: flex;
  align-items: center;
  gap: 16px;
  padding: 20px;

  .detail-icon {
    font-size: 40px;
    color: var(--color-blue);
  }

  h2 {
    font-size: 24px;
    font-weight: 700;
    color: var(--text-primary);
    margin: 0 0 8px 0;
  }

  .category-badge {
    background: var(--color-blue);
    color: white;
    padding: 4px 12px;
    border-radius: 12px;
    font-size: 12px;
    font-weight: 600;
    display: inline-block;
    margin: 0;
  }
}

.topic-content {
  font-size: 15px;
  line-height: 1.8;
  color: var(--text-secondary);

  h3 {
    color: var(--text-primary);
    margin-top: 20px;
    margin-bottom: 12px;
  }

  ol,
  ul {
    margin: 16px 0;
    padding-left: 24px;
  }

  li {
    margin-bottom: 8px;
  }

  p {
    margin: 12px 0;
  }
}

@keyframes slideIn {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@media (max-width: 768px) {
  .help-content {
    grid-template-columns: 1fr;
  }

  .help-sidebar {
    position: sticky;
    top: 0;
    z-index: 10;

    padding: 16px;
    border-radius: 8px;
  }

  .topics-list {
    grid-template-columns: 1fr;
  }
}
```

### Step 4.5: Add Help Route

```typescript
// frontend/eliteleads-ui/src/app/app.routes.ts (add to authenticated routes)

{
  path: 'help',
  component: HelpComponent,
  canActivate: [AuthGuard],
  data: { breadcrumbs: [{ label: 'Help' }] }
}
```

### Step 4.6: Add Help Link to Navigation

```html
<!-- Update layout navigation to include Help link -->

<a routerLink="/help" routerLinkActive="active">
  <i class="pi pi-question-circle"></i>
  Help & Documentation
</a>
```

### Step 4.7: Test Help Pages

- [ ] Help page loads with search box and categories
- [ ] Search functionality filters topics
- [ ] Category filter works
- [ ] Clicking "Read More" shows topic detail
- [ ] Back button returns to topic list
- [ ] Topic content displays with proper formatting
- [ ] Responsive on mobile
- [ ] Breadcrumb shows on help page
- [ ] Help link visible in navigation

### Step 4.8: Commit

```bash
git add frontend/eliteleads-ui/src/app/shared/services/help.service.ts
git add frontend/eliteleads-ui/src/app/features/help/
git add frontend/eliteleads-ui/src/app/layout/layout.component.*
git add frontend/eliteleads-ui/src/app/app.routes.ts
git commit -m "feat: add comprehensive user guide and help documentation"
```

---

## Success Criteria

| Feature        | Tests                           | Status     |
| -------------- | ------------------------------- | ---------- |
| Breadcrumbs    | Navigation, styling, responsive | ⏳ Pending |
| Lead Filters   | Search, filters, responsive     | ⏳ Pending |
| Super Admin UI | PrimeNG components, styling     | ⏳ Pending |
| Help Pages     | Search, categories, responsive  | ⏳ Pending |

---

## Implementation Timeline

- **Task 1 (Breadcrumbs):** 1 day - Foundation
- **Task 2 (Lead Filters):** 2-3 days - High impact
- **Task 3 (Super Admin):** 2-3 days - Visual consistency
- **Task 4 (Help Pages):** 2-3 days - User onboarding

**Total:** ~8-10 days for all Tier 2 features

---

Plan complete and saved to `docs/superpowers/plans/2026-04-26-tier-2-ux-improvements.md`.

## Execution Options

**1. Subagent-Driven (recommended)** - I dispatch a fresh subagent per task, review between tasks, fast iteration

**2. Inline Execution** - Execute tasks in this session using executing-plans, batch execution with checkpoints

**Which approach?**
