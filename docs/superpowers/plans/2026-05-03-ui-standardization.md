# UI Standardization Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace inconsistent layout wrappers, missing padding, and ad-hoc card usage across all 36 authenticated screens with a single composable layout system.

**Architecture:** CSS-only approach — new utility classes added to global `styles.scss`, each screen's HTML updated to use the standard structure, component-scoped SCSS wrapper classes removed. No new Angular components.

**Tech Stack:** Angular 18 standalone, PrimeNG 20, SCSS, CSS custom properties (`--el-*` tokens already defined in `variables.css`).

---

## HTML Pattern Reference

Every screen uses one of these six shells. Read this section before implementing any task.

### Pattern A — List/table screen
```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Screen Title</span>
        <span class="subtitle">Optional subtitle</span>  <!-- omit if none -->
      </div>
      <div class="app-card-actions">
        <!-- existing action buttons unchanged -->
      </div>
    </div>
    <!-- optional: filter/search row -->
    <div class="card-toolbar">
      <!-- existing filter inputs/dropdowns unchanged -->
    </div>
    <div class="app-card-body--flush">
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
          <!-- existing table content unchanged -->
        </p-table>
      </div>
    </div>
  </div>
</div>
```

### Pattern B — Dashboard (stats + optional charts + table)
```html
<div class="page-wrapper">
  <!-- card 1: stats + charts -->
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Screen Title</span></div>
      <!-- actions if any -->
    </div>
    <div class="app-card-body">
      <div class="stats-grid">
        <!-- stat tiles (see stat-tile pattern below) -->
      </div>
      <div class="charts-grid">  <!-- omit if no charts -->
        <!-- chart panels -->
      </div>
    </div>
  </div>
  <!-- card 2: data table -->
  <div class="app-card mt-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Section Title</span></div>
    </div>
    <div class="app-card-body--flush">
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
          <!-- existing table content unchanged -->
        </p-table>
      </div>
    </div>
  </div>
</div>
```

**Stat tile pattern** (replaces existing stat/summary card markup):
```html
<div class="stat-tile">
  <div class="stat-label">LABEL TEXT</div>
  <div class="stat-value">{{ value }}</div>
  <div class="stat-sub">optional sub text</div>  <!-- omit if none -->
</div>
```

**Chart panel pattern** (wraps existing `p-chart`):
```html
<div class="chart-panel">
  <div class="chart-label">Chart Title</div>
  <p-chart type="..." [data]="..." [options]="..." height="260px" />
</div>
```

### Pattern C — Single card with internal sections
```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Screen Title</span></div>
      <div class="app-card-actions"><!-- actions --></div>
    </div>
    <div class="card-section">
      <div class="card-section-header">
        <span class="section-title">SECTION NAME</span>
        <div><!-- section action button if any --></div>
      </div>
      <!-- section content (table, form, etc.) -->
    </div>
    <div class="card-section">
      <div class="card-section-header">
        <span class="section-title">SECTION 2</span>
      </div>
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
        </p-table>
      </div>
    </div>
  </div>
</div>
```

### Pattern D — Tabbed card
```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Screen Title</span>
      </div>
      <div class="app-card-actions"><!-- actions / back button --></div>
    </div>
    <div class="app-card-body--flush">
      <p-tabs>
        <!-- existing tab content unchanged -->
      </p-tabs>
    </div>
  </div>
</div>
```

### Pattern E — Split panel
```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Screen Title</span></div>
    </div>
    <div class="app-card-body--flush">
      <div class="split-panel">
        <div class="split-panel__list">
          <!-- left panel content unchanged -->
        </div>
        <div class="split-panel__detail">
          <!-- right panel content unchanged -->
        </div>
      </div>
    </div>
  </div>
</div>
```

### Pattern F — Custom body (kanban / listing rows)
```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Screen Title</span></div>
      <div class="app-card-actions"><!-- actions --></div>
    </div>
    <div class="app-card-body--flush">
      <!-- existing custom content (kanban board, listing rows) unchanged -->
    </div>
  </div>
</div>
```

---

## File Map

**Modified once:**
- `frontend/eliteleads-ui/src/styles.scss`

**Pattern A (HTML + component SCSS):**
- `features/leads/components/lead-list/lead-list.component.{html,scss}`
- `features/lead-center/components/unassigned-pool/unassigned-pool.component.{html,scss}`
- `features/lead-center/components/lost-archived/lost-archived.component.{html,scss}`
- `features/lead-center/components/task-scheduler/task-scheduler.component.{html,scss}`
- `features/lead-center/components/campaign-list/campaign-list.component.{html,scss}`
- `features/companies/components/company-list/company-list.component.{html,scss}`
- `features/admin/components/user-list/user-list.component.{html,scss}`
- `features/admin/components/lookup-list/lookup-list.component.{html,scss}`
- `features/super-admin/components/masking-config/masking-config.component.{html,scss}`
- `features/super-admin/components/marketplace-config/marketplace-config.component.{html,scss}`
- `features/super-admin/components/subscription-plans/subscription-plans.component.{html,scss}`
- `features/super-admin/components/agency-list/agency-list.component.{html,scss}`
- `features/inventory/components/inventory-logs/inventory-logs.component.{html,scss}`

**Pattern B (HTML + component SCSS):**
- `features/dashboard/components/dashboard/dashboard.component.{html,scss}`
- `features/agencies/components/agency-dashboard/agency-dashboard.component.{html,scss}`
- `features/admin/components/admin-dashboard/admin-dashboard.component.{html,scss}`
- `features/insights/components/agency-performance/agency-performance.component.{html,scss}`
- `features/insights/components/lead-velocity/lead-velocity.component.{html,scss}`
- `features/insights/components/conversion-reports/conversion-reports.component.{html,scss}`
- `features/super-admin/components/platform-overview/platform-overview.component.{html,scss}`

**Pattern C (HTML + component SCSS):**
- `features/data/components/api-config/api-config.component.{html,scss}`
- `features/data/components/webhook-monitor/webhook-monitor.component.{html,scss}`
- `features/data/components/source-mapping/source-mapping.component.{html,scss}`

**Pattern D (HTML + component SCSS):**
- `features/lead-center/components/campaign-detail/campaign-detail.component.{html,scss}`
- `features/lead-center/components/lead-detail/lead-detail.component.{html,scss}`
- `features/data/components/bulk-import/bulk-import.component.{html,scss}`
- `features/admin/components/role-screens/role-screens.component.{html,scss}`
- `features/admin/components/profile/profile.component.{html,scss}`
- `features/super-admin/components/agency-detail/agency-detail.component.{html,scss}`

**Pattern E (HTML + component SCSS):**
- `features/admin/components/user-permissions/user-permissions.component.{html,scss}`
- `features/help/help.component.{html,scss}`

**Pattern F (HTML + component SCSS):**
- `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.{html,scss}`
- `features/inventory/components/live-listings/live-listings.component.{html,scss}`

All paths are relative to `frontend/eliteleads-ui/src/app/`.

---

## Task 1: Add global utility classes to styles.scss

**Files:**
- Modify: `frontend/eliteleads-ui/src/styles.scss`

- [ ] **Step 1: Append all layout utility classes after the existing `.table-responsive` block**

Open `frontend/eliteleads-ui/src/styles.scss`. After the final `}` of the `@media (max-width: 576px)` block at the end of the file, append:

```scss
// ── Page wrapper ──────────────────────────────────────────────────────────
.page-wrapper {
  max-width: 1400px;
  margin: 0 auto;
  padding: 1.5rem;

  @media (max-width: 768px) { padding: 1rem; }
  @media (max-width: 576px) { padding: 0.75rem; }
}

// ── App card shell ────────────────────────────────────────────────────────
.app-card {
  border-radius: 12px;
  background: var(--surface-card);
  border: 1px solid var(--el-content-border);
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.06);
  overflow: hidden;
}

.mt-card { margin-top: 1.25rem; }

// ── Card header ───────────────────────────────────────────────────────────
.app-card-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.125rem 1.5rem;
  border-bottom: 1px solid var(--el-content-border);
  flex-wrap: wrap;
  background: var(--surface-card);
}

.app-card-title {
  display: flex;
  flex-direction: column;
  gap: 0.125rem;

  .title {
    font-size: 1rem;
    font-weight: 600;
    color: var(--el-content-text);
    margin: 0;
    line-height: 1.4;
  }

  .subtitle {
    font-size: 0.8125rem;
    color: var(--text-color-secondary);
  }
}

.app-card-actions {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-shrink: 0;
  flex-wrap: wrap;
}

// ── Card body ─────────────────────────────────────────────────────────────
.app-card-body {
  padding: 1.5rem;
}

.app-card-body--flush {
  padding: 0;
}

// ── Card toolbar (filter row between header and flush table) ──────────────
.card-toolbar {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-wrap: wrap;
  padding: 0.875rem 1.5rem;
  background: var(--surface-ground);
  border-bottom: 1px solid var(--el-content-border);
}

// ── Card section (internal grouping divider) ──────────────────────────────
.card-section {
  padding: 1.25rem 1.5rem;
  border-top: 1px solid var(--el-content-border);

  &:first-of-type { border-top: none; }
}

.card-section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 1rem;

  .section-title {
    font-size: 0.75rem;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.06em;
    color: var(--text-color-secondary);
  }
}

// ── Stats grid ────────────────────────────────────────────────────────────
.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: 1rem;
}

.stat-tile {
  background: var(--surface-ground);
  border: 1px solid var(--el-content-border);
  border-radius: 8px;
  padding: 1rem 1.25rem;

  .stat-label {
    font-size: 0.7rem;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.06em;
    color: var(--text-color-secondary);
    margin-bottom: 0.375rem;
  }

  .stat-value {
    font-size: 1.75rem;
    font-weight: 700;
    color: var(--el-content-text);
    line-height: 1.2;
  }

  .stat-sub {
    font-size: 0.75rem;
    color: var(--text-color-secondary);
    margin-top: 0.25rem;
  }
}

// ── Charts grid ───────────────────────────────────────────────────────────
.charts-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1.25rem;
  margin-top: 1.25rem;

  @media (max-width: 768px) { grid-template-columns: 1fr; }
}

.chart-panel {
  .chart-label {
    font-size: 0.8125rem;
    font-weight: 600;
    color: var(--text-color-secondary);
    margin-bottom: 0.5rem;
  }
}

// ── Form grid (2-col inside dialogs/forms) ────────────────────────────────
.form-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1rem;

  @media (max-width: 576px) { grid-template-columns: 1fr; }

  .field-full { grid-column: 1 / -1; }
}

// ── Split panel ───────────────────────────────────────────────────────────
.split-panel {
  display: flex;
  min-height: 500px;

  &__list {
    width: 280px;
    flex-shrink: 0;
    border-right: 1px solid var(--el-content-border);
    overflow-y: auto;
  }

  &__detail {
    flex: 1;
    padding: 1.5rem;
    overflow-y: auto;
  }

  @media (max-width: 768px) {
    flex-direction: column;

    &__list {
      width: 100%;
      border-right: none;
      border-bottom: 1px solid var(--el-content-border);
    }
  }
}
```

- [ ] **Step 2: Build to verify no SCSS errors**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```
Expected: empty output.

- [ ] **Step 3: Commit**

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/styles.scss
git commit -m "feat: add layout utility classes — page-wrapper, app-card, stats-grid, split-panel"
```

---

## Task 2: Pattern A — Lead Center list screens

**Files:**
- Modify: `features/leads/components/lead-list/lead-list.component.{html,scss}`
- Modify: `features/lead-center/components/unassigned-pool/unassigned-pool.component.{html,scss}`
- Modify: `features/lead-center/components/lost-archived/lost-archived.component.{html,scss}`
- Modify: `features/lead-center/components/task-scheduler/task-scheduler.component.{html,scss}`
- Modify: `features/lead-center/components/campaign-list/campaign-list.component.{html,scss}`

All paths under `frontend/eliteleads-ui/src/app/`.

**For each screen:** read the current HTML, then apply Pattern A from the reference section above. Specific notes per screen:

- [ ] **Step 1: Update lead-list.component.html**

Current outer wrapper: `<div class="leads-page">` containing `<div class="page-header">` (with `<h2>Leads</h2>` + export/import/new buttons), then `<app-lead-filters>`, then `.table-responsive` with p-table.

Apply Pattern A:
```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Leads</span>
      </div>
      <div class="app-card-actions">
        <!-- move the export, import, new-lead buttons here unchanged -->
      </div>
    </div>
    <div class="card-toolbar">
      <app-lead-filters ... />
    </div>
    <div class="app-card-body--flush">
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
          <!-- existing table content unchanged -->
        </p-table>
      </div>
    </div>
  </div>
  <!-- dialogs stay outside the card, at the bottom of the template -->
</div>
```

In `lead-list.component.scss`: delete the `.leads-page` rule and the `.page-header` rule (they are now replaced by global classes).

- [ ] **Step 2: Update unassigned-pool.component.html**

Current wrapper: `<div class="unassigned-page">` → `<div class="page-header">` with title + subtitle → p-table (no table-responsive).

Apply Pattern A. The subtitle "Leads that have been acquired but not yet added to a pipeline stage" (or similar) goes into `.subtitle` inside `.app-card-title`. Add `.table-responsive` wrapper around the p-table (it was missing). Add `styleClass="p-datatable-sm p-datatable-striped"` to p-table.

In `unassigned-pool.component.scss`: delete `.unassigned-page` and any `.page-header` overrides.

- [ ] **Step 3: Update lost-archived.component.html**

Current wrapper: `<div class="archived-page">` → `<div class="page-header">` with title + subtitle → p-table (no table-responsive).

Apply Pattern A. Add `.table-responsive` wrapper. Add `styleClass="p-datatable-sm p-datatable-striped"` to p-table.

In `lost-archived.component.scss`: delete `.archived-page` and any `.page-header` overrides.

- [ ] **Step 4: Update task-scheduler.component.html**

Current wrapper: `<div class="card">` → h2 in flex row → filter section with 2 dropdowns → p-table.

Apply Pattern A. The filter section (Status dropdown, Priority dropdown, Clear button) becomes `.card-toolbar`. The existing `.card` div becomes the `.app-card` shell (add both classes or replace `.card` with `.app-card` — **keep `.card` class** on the element so PrimeNG's surface variables still apply, and add `app-card` as a second class: `class="card app-card"`). Add `styleClass="p-datatable-sm p-datatable-striped"` to p-table if not present.

In `task-scheduler.component.scss`: delete any custom header flex rule that was positioning the h2 and buttons.

- [ ] **Step 5: Update campaign-list.component.html**

Current wrapper: `<div class="card">` → h2 in flex header with Tailwind-like classes → p-table.

Apply Pattern A. Change outer div to `class="card app-card"` (keep `.card` for PrimeNG surfaces). Move title to `.app-card-header`. Add `.table-responsive` wrapper around p-table. Add `styleClass="p-datatable-sm p-datatable-striped"` if not present.

In `campaign-list.component.scss`: delete any custom header layout rules.

- [ ] **Step 6: Build to verify**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```
Expected: empty output.

- [ ] **Step 7: Commit**

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/leads/ frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/ frontend/eliteleads-ui/src/app/features/lead-center/components/lost-archived/ frontend/eliteleads-ui/src/app/features/lead-center/components/task-scheduler/ frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/
git commit -m "feat: standardize lead center list screens to Pattern A layout"
```

---

## Task 3: Pattern A — Admin & company list screens

**Files:**
- Modify: `features/companies/components/company-list/company-list.component.{html,scss}`
- Modify: `features/admin/components/user-list/user-list.component.{html,scss}`
- Modify: `features/admin/components/lookup-list/lookup-list.component.{html,scss}`

- [ ] **Step 1: Update company-list.component.html**

Current wrapper: `<div class="companies-page">` → `<div class="page-header">` (title "Companies" + "New Company" button) → `.filters` section (search input + search button) → p-table (10 columns).

Apply Pattern A. `.filters` section becomes `.card-toolbar`. Add `.table-responsive` around p-table if missing. Add `styleClass="p-datatable-sm p-datatable-striped"`.

In `company-list.component.scss`: delete `.companies-page`, `.page-header` override, `.filters` layout rules (now handled globally by `.card-toolbar`).

- [ ] **Step 2: Update user-list.component.html**

Current wrapper: `<div class="user-list-page">` → `<div class="page-header">` (title "Users" + description text + "Add User" button) → optional agency filter dropdown (super admin only) → p-table.

Apply Pattern A. The description text goes in `.subtitle`. The agency filter `@if (isSuperAdmin)` dropdown goes into `.card-toolbar`. Add `.table-responsive`. Add `styleClass="p-datatable-sm p-datatable-striped"`.

In `user-list.component.scss`: delete `.user-list-page` and any `.page-header` overrides.

- [ ] **Step 3: Update lookup-list.component.html**

Current wrapper: `<div class="lookup-page">` → `<div class="page-header">` (title "Lookup Management" + "New Lookup" button) → type filter dropdown → p-table.

Apply Pattern A. Type filter dropdown goes into `.card-toolbar`. Add `.table-responsive`. Add `styleClass="p-datatable-sm p-datatable-striped"`.

In `lookup-list.component.scss`: delete `.lookup-page` and any `.page-header` overrides.

- [ ] **Step 4: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/companies/ frontend/eliteleads-ui/src/app/features/admin/components/user-list/ frontend/eliteleads-ui/src/app/features/admin/components/lookup-list/
git commit -m "feat: standardize admin and company list screens to Pattern A layout"
```

---

## Task 4: Pattern A — Super Admin & Inventory screens

**Files:**
- Modify: `features/super-admin/components/masking-config/masking-config.component.{html,scss}`
- Modify: `features/super-admin/components/marketplace-config/marketplace-config.component.{html,scss}`
- Modify: `features/super-admin/components/subscription-plans/subscription-plans.component.{html,scss}`
- Modify: `features/super-admin/components/agency-list/agency-list.component.{html,scss}`
- Modify: `features/inventory/components/inventory-logs/inventory-logs.component.{html,scss}`

- [ ] **Step 1: Update masking-config.component.html**

Current wrapper: `<div class="sa-page">` → `<div class="page-header">` → `.table-responsive` > p-table.

Apply Pattern A. Replace `sa-page` wrapper with `page-wrapper`. Move title into `.app-card-header`. Keep existing `.table-responsive` and p-table. Add `styleClass="p-datatable-sm p-datatable-striped"` to p-table if missing.

In `masking-config.component.scss`: delete `.sa-page` rule.

- [ ] **Step 2: Update marketplace-config.component.html**

Current wrapper: `<div class="sa-page">` → `<div class="page-header">` (title + description) → content.

Apply Pattern A. Description text → `.subtitle`. Same treatment as masking-config.

In `marketplace-config.component.scss`: delete `.sa-page` rule.

- [ ] **Step 3: Update subscription-plans.component.html**

Current wrapper: `<div class="sa-page">` → `<div class="page-header">` → `.table-responsive` > p-table.

Apply Pattern A. Same treatment. The native `<select>` inside the edit dialog — replace with `<p-select>` to match the rest of the app's form patterns.

In `subscription-plans.component.scss`: delete `.sa-page` rule.

- [ ] **Step 4: Update agency-list.component.html (super-admin)**

Current wrapper: `<div class="sa-page">` → `<div class="page-header">` → `.table-responsive` > p-table.

Apply Pattern A. Same treatment.

In `agency-list.component.scss`: delete `.sa-page` rule.

- [ ] **Step 5: Update inventory-logs.component.html**

Current wrapper: `<div class="inventory-logs">` → custom `.logs-toolbar` (search input + type filter chips) → custom `.log-row` elements → p-paginator.

This screen uses custom row layout instead of p-table. Apply Pattern A structure but keep custom body:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Inventory Logs</span>
      </div>
    </div>
    <div class="card-toolbar">
      <!-- move existing search input and type-chips here unchanged -->
    </div>
    <div class="app-card-body--flush">
      <!-- existing .log-row elements unchanged -->
      <!-- existing p-paginator unchanged -->
    </div>
  </div>
</div>
```

In `inventory-logs.component.scss`: delete `.inventory-logs` outer wrapper rule. Keep `.log-row`, `.log-content` rules. Delete `.logs-toolbar` rule (replaced by `.card-toolbar`).

- [ ] **Step 6: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/super-admin/components/masking-config/ frontend/eliteleads-ui/src/app/features/super-admin/components/marketplace-config/ frontend/eliteleads-ui/src/app/features/super-admin/components/subscription-plans/ frontend/eliteleads-ui/src/app/features/super-admin/components/agency-list/ frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/
git commit -m "feat: standardize super admin and inventory list screens to Pattern A layout"
```

---

## Task 5: Pattern B — Core dashboard screens

**Files:**
- Modify: `features/dashboard/components/dashboard/dashboard.component.{html,scss}`
- Modify: `features/agencies/components/agency-dashboard/agency-dashboard.component.{html,scss}`
- Modify: `features/admin/components/admin-dashboard/admin-dashboard.component.{html,scss}`

- [ ] **Step 1: Update dashboard.component.html**

Current wrapper: `<div class="dashboard">` → summary cards (`.summary-card` divs) → chart section → recent leads table.

Apply Pattern B:
- Replace outer `div.dashboard` with `div.page-wrapper`
- Card 1 (stats + charts): wrap summary cards in `.stats-grid` using `.stat-tile` markup; wrap chart section in `.charts-grid` with `.chart-panel` wrappers
- Card 2 (recent leads): `app-card mt-card` with header "Recent Leads" and flush table body

**stat-tile mapping** — for each existing summary card (Total Leads, Companies, Active Users, New This Month), replace current markup with:
```html
<div class="stat-tile">
  <div class="stat-label">TOTAL LEADS</div>
  <div class="stat-value">{{ stats?.totalLeads ?? 0 }}</div>
</div>
```
Use the same binding expressions that were in the existing cards.

In `dashboard.component.scss`: delete `.dashboard`, `.summary-card`, `.summary-cards` rules (replaced by global `.stat-tile`/`.stats-grid`). Keep chart-specific rules if any.

- [ ] **Step 2: Update agency-dashboard.component.html**

Current wrapper: `<div class="agency-dashboard">` → `<div class="page-header">` (agency name + subtitle) → `.summary-cards` (5 stat cards: Members, Acquired, Won, Campaigns, Credits) → `.main-content` (campaigns + members sections).

Apply Pattern B:
- Card 1: stats grid (5 stat tiles for the summary cards) + campaign progress section below in `.app-card-body`
- Card 2: members table with `mt-card`

The campaigns section currently uses custom campaign cards. Keep them as-is inside `.app-card-body`, just remove the outer custom wrapper. The members `p-table` goes into card 2 with flush body.

In `agency-dashboard.component.scss`: delete `.agency-dashboard`, `.summary-cards`, `.summary-card`, `.main-content` rules.

- [ ] **Step 3: Update admin-dashboard.component.html**

Current wrapper: `<div class="admin-dashboard">` → `<div class="page-header">` → `.stat-grid` (4 stat cards) → `.dashboard-grid` (role breakdown + recently added) → `.quick-actions` (4 action cards).

Apply Pattern B structure:
- Card 1: stats grid (4 stat tiles) in `.app-card-body`
- Card 2 (`mt-card`): two-column `.charts-grid` layout — left panel is role breakdown, right panel is recently added users. Both are custom content (not p-chart), so use `.chart-panel` wrapper for consistent sizing.
- Card 3 (`mt-card`): quick actions — keep existing `.action-card` links inside `.app-card-body`

In `admin-dashboard.component.scss`: delete `.admin-dashboard`, `.stat-grid`, `.stat-card` (outer), `.dashboard-grid`, `.quick-actions` outer rules. Keep `.action-card`, `.stat-icon` inner styling.

- [ ] **Step 4: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/dashboard/ frontend/eliteleads-ui/src/app/features/agencies/ frontend/eliteleads-ui/src/app/features/admin/components/admin-dashboard/
git commit -m "feat: standardize core dashboard screens to Pattern B layout"
```

---

## Task 6: Pattern B — Insights + Super Admin Overview

**Files:**
- Modify: `features/insights/components/agency-performance/agency-performance.component.{html,scss}`
- Modify: `features/insights/components/lead-velocity/lead-velocity.component.{html,scss}`
- Modify: `features/insights/components/conversion-reports/conversion-reports.component.{html,scss}`
- Modify: `features/super-admin/components/platform-overview/platform-overview.component.{html,scss}`

- [ ] **Step 1: Update agency-performance.component.html**

Current wrapper: `<div class="insights-page">` → toolbar row (date preset buttons) → KPI cards → charts → member leaderboard table.

Apply Pattern B. The date preset toolbar becomes `.card-toolbar` inside card 1's header area — place it between `.app-card-header` and `.app-card-body`:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Agency Performance</span></div>
    </div>
    <div class="card-toolbar">
      <!-- date preset buttons unchanged -->
    </div>
    <div class="app-card-body">
      <div class="stats-grid">
        <!-- 4 KPI tiles using .stat-tile markup -->
      </div>
      <div class="charts-grid" style="margin-top:1.25rem">
        <div class="chart-panel">
          <div class="chart-label">Lead Intake Trend</div>
          <p-chart ... height="260px" />
        </div>
        <div class="chart-panel">
          <div class="chart-label">Credit Spend</div>
          <p-chart ... height="260px" />
        </div>
      </div>
    </div>
  </div>
  <div class="app-card mt-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Member Leaderboard</span></div>
    </div>
    <div class="app-card-body--flush">
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
          <!-- existing table content unchanged -->
        </p-table>
      </div>
    </div>
  </div>
</div>
```

Replace existing KPI card markup with `.stat-tile` (keeping same bindings). Remove `height="220px"` inline chart attributes and use `height="260px"` consistently.

In `agency-performance.component.scss`: delete `.insights-page` rule and any `.kpi-card` outer rules.

- [ ] **Step 2: Update lead-velocity.component.html**

Current wrapper: `<div class="insights-page">` → toolbar → funnel chart → 2-column charts.

Apply same Pattern B as agency-performance. No table card needed (no leaderboard table). Single card with toolbar + body containing charts:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Lead Velocity</span></div>
    </div>
    <div class="card-toolbar"><!-- date presets --></div>
    <div class="app-card-body">
      <div class="chart-panel" style="margin-bottom:1.25rem">
        <div class="chart-label">Stage Funnel</div>
        <p-chart ... height="260px" />
      </div>
      <div class="charts-grid">
        <div class="chart-panel">
          <div class="chart-label">Avg Days in Stage</div>
          <p-chart ... height="260px" />
        </div>
        <div class="chart-panel">
          <div class="chart-label">Pipeline Throughput</div>
          <p-chart ... height="260px" />
        </div>
      </div>
    </div>
  </div>
</div>
```

In `lead-velocity.component.scss`: delete `.insights-page` rule.

- [ ] **Step 3: Update conversion-reports.component.html**

Current wrapper: `<div class="insights-page">` → toolbar → charts → campaign conversions table → KPI cards.

Apply Pattern B. Reorder to match the standard: stats first, then charts, then table.

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Conversion Reports</span></div>
    </div>
    <div class="card-toolbar"><!-- date presets --></div>
    <div class="app-card-body">
      <div class="stats-grid">
        <!-- 4 KPI tiles: Credits Spent, Leads Acquired, Leads Won, Cost Per Win -->
      </div>
      <div class="charts-grid" style="margin-top:1.25rem">
        <!-- Win/Loss Trend chart (full width — use field-full equivalent) -->
      </div>
      <div class="charts-grid">
        <div class="chart-panel">
          <div class="chart-label">Win Rate by Source</div>
          <p-chart ... height="260px" />
        </div>
        <div class="chart-panel">
          <div class="chart-label">Win Rate by Member</div>
          <p-chart ... height="260px" />
        </div>
      </div>
    </div>
  </div>
  <div class="app-card mt-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">Campaign Conversions</span></div>
    </div>
    <div class="app-card-body--flush">
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
          <!-- existing table unchanged -->
        </p-table>
      </div>
    </div>
  </div>
</div>
```

For the full-width Win/Loss Trend chart, place it in a single `.chart-panel` directly in `.app-card-body` (not in `.charts-grid`).

In `conversion-reports.component.scss`: delete `.insights-page` rule.

- [ ] **Step 4: Update platform-overview.component.html**

Current wrapper: `<div class="sa-page">` → `<div class="sa-page-header">` (title + description) → `.stat-cards` grid (5 cards).

Apply Pattern B — but this screen has only stats, no table. Use a single card:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Platform Overview</span>
        <span class="subtitle">System-wide platform metrics</span>
      </div>
    </div>
    <div class="app-card-body">
      <div class="stats-grid">
        <!-- 5 stat tiles: Total Agencies, Total Users, MAU, Lead Pool, Credits -->
      </div>
    </div>
  </div>
</div>
```

Replace existing stat card markup with `.stat-tile`. Keep the same binding expressions.

In `platform-overview.component.scss`: delete `.sa-page`, `.sa-page-header`, `.stat-cards`, `.stat-card` outer rules.

- [ ] **Step 5: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/insights/ frontend/eliteleads-ui/src/app/features/super-admin/components/platform-overview/
git commit -m "feat: standardize insights and platform overview to Pattern B layout"
```

---

## Task 7: Pattern C — Sectioned card screens

**Files:**
- Modify: `features/data/components/api-config/api-config.component.{html,scss}`
- Modify: `features/data/components/webhook-monitor/webhook-monitor.component.{html,scss}`
- Modify: `features/data/components/source-mapping/source-mapping.component.{html,scss}`

- [ ] **Step 1: Update api-config.component.html**

Current wrapper: `<div class="card">` → `<h5 class="card-title">API Configuration</h5>` → API Keys section header + table → `<p-divider>` → Credentials section header + table.

Apply Pattern C. Replace the `<p-divider>` between sections with `.card-section` boundary:

```html
<div class="page-wrapper">
  <div class="card app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">API Configuration</span></div>
    </div>
    <div class="card-section">
      <div class="card-section-header">
        <span class="section-title">API KEYS</span>
        <p-button label="Generate Key" ... />
      </div>
      <!-- loading/empty/table content unchanged -->
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
          <!-- unchanged -->
        </p-table>
      </div>
    </div>
    <div class="card-section">
      <div class="card-section-header">
        <span class="section-title">CREDENTIALS</span>
        <p-button label="Add Credential" ... />
      </div>
      <div class="table-responsive">
        <p-table styleClass="p-datatable-sm p-datatable-striped" ...>
          <!-- unchanged -->
        </p-table>
      </div>
    </div>
  </div>
</div>
```

Remove the `<p-divider>`. In `api-config.component.scss`: delete `.card-title`, `.section`, `.section-header` custom rules.

Update dialog widths: change `[style]="{width: '500px'}"` to `[style]="{ width: 'min(560px, 95vw)' }"`.

- [ ] **Step 2: Update webhook-monitor.component.html**

Current wrapper: `<div class="card">` → title → endpoints table → `<p-divider>` → event log table.

Apply Pattern C same as api-config. Two `.card-section` blocks: "CONFIGURED ENDPOINTS" and "EVENT LOG". The expandable rows in the event log table stay unchanged — just wrap the table in `.table-responsive` and add `styleClass`.

Update dialog: `[style]="{width: '600px'}"` → `[style]="{ width: 'min(680px, 95vw)' }"`.

In `webhook-monitor.component.scss`: delete `.card-title`, section layout rules.

- [ ] **Step 3: Update source-mapping.component.html**

Current wrapper: `<div class="card">` → source mappings section → detection rules section (shown when mapping selected) → optional test panel.

Apply Pattern C with two `.card-section` blocks: "SOURCE MAPPINGS" and "DETECTION RULES". The test panel (if present) can be a third section or remain within the detection rules section.

Update both dialogs to `min(680px, 95vw)` (they were 560px and 700px — use 680px for both).

In `source-mapping.component.scss`: delete section layout custom rules.

- [ ] **Step 4: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/data/
git commit -m "feat: standardize data management screens to Pattern C layout"
```

---

## Task 8: Pattern D — Tabbed screens

**Files:**
- Modify: `features/lead-center/components/campaign-detail/campaign-detail.component.{html,scss}`
- Modify: `features/lead-center/components/lead-detail/lead-detail.component.{html,scss}`
- Modify: `features/data/components/bulk-import/bulk-import.component.{html,scss}`
- Modify: `features/admin/components/role-screens/role-screens.component.{html,scss}`
- Modify: `features/admin/components/profile/profile.component.{html,scss}`
- Modify: `features/super-admin/components/agency-detail/agency-detail.component.{html,scss}`

- [ ] **Step 1: Update campaign-detail.component.html**

Current wrapper: `<div class="card">` → flex header (back button + title + status tag) → p-tabs.

Apply Pattern D. The back button goes in `.app-card-actions` (right side), or add it to the left of `.app-card-title` as a plain icon button. Campaign name is the `.title`. Status tag stays next to the title. p-tabs moves into `.app-card-body--flush`.

```html
<div class="page-wrapper">
  <div class="card app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">{{ campaign?.name }}</span>
        <p-tag [value]="campaign?.status" ... />  <!-- keep tag near title -->
      </div>
      <div class="app-card-actions">
        <p-button icon="pi pi-arrow-left" label="Back" [text]="true" (click)="goBack()" />
      </div>
    </div>
    <div class="app-card-body--flush">
      <p-tabs><!-- unchanged --></p-tabs>
    </div>
  </div>
</div>
```

In `campaign-detail.component.scss`: delete outer card header layout rules.

- [ ] **Step 2: Update lead-detail.component.html**

Current wrapper: `<div class="lead-detail">` → `<div class="page-header">` (back button + lead name + stage tag) → p-tabs.

Apply Pattern D. Same back-button pattern as campaign-detail. Lead name → `.title`, stage tag stays in `.app-card-title`.

In `lead-detail.component.scss`: delete `.lead-detail`, `.page-header` override rules.

- [ ] **Step 3: Update bulk-import.component.html**

Current wrapper: `<div class="card">` → custom `.page-header` with icon + title + tab buttons → tab content (steps, history).

Apply Pattern D. The icon + title go in `.app-card-title`. The tab-switching buttons (Upload / History) move into `.app-card-actions`. The main tab content (p-steps + file upload + history table) stays in `.app-card-body--flush`.

In `bulk-import.component.scss`: delete custom `.page-header` rules inside this component.

- [ ] **Step 4: Update role-screens.component.html**

Current wrapper: `<div class="card">` → h2 + role selector + Save button in flex row → permission sections.

Apply Pattern D — but this screen has no p-tabs. Use Pattern A instead (no toolbar needed):

```html
<div class="page-wrapper">
  <div class="card app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Role Permissions</span>
      </div>
      <div class="app-card-actions">
        <p-select ... />  <!-- role selector -->
        <p-button label="Save Changes" ... />
      </div>
    </div>
    <div class="app-card-body">
      <!-- existing permission sections unchanged -->
    </div>
  </div>
</div>
```

In `role-screens.component.scss`: delete outer header layout rules.

- [ ] **Step 5: Update profile.component.html**

Current wrapper: `<div class="profile-page">` → profile grid with p-cards.

Read the actual file to understand its structure, then apply Pattern D (tabbed) or Pattern A depending on whether p-tabs is present. Wrap in `.page-wrapper` + `.app-card`. If no tabs, use `.app-card-body` with the existing card grid inside.

In `profile.component.scss`: delete `.profile-page` outer rule.

- [ ] **Step 6: Update agency-detail.component.html (super-admin)**

Current wrapper: `<div class="sa-page">` → `<div class="sa-page-header">` (back button + agency name) → detail content.

Apply Pattern D. Back button in `.app-card-actions`. Agency name in `.title`. Detail content in `.app-card-body--flush` (if tabbed) or `.app-card-body`.

In `agency-detail.component.scss`: delete `.sa-page` and `.sa-page-header` rules.

- [ ] **Step 7: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-detail/ frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/ frontend/eliteleads-ui/src/app/features/data/components/bulk-import/ frontend/eliteleads-ui/src/app/features/admin/components/role-screens/ frontend/eliteleads-ui/src/app/features/admin/components/profile/ frontend/eliteleads-ui/src/app/features/super-admin/components/agency-detail/
git commit -m "feat: standardize tabbed screens to Pattern D layout"
```

---

## Task 9: Pattern E — Split panel screens

**Files:**
- Modify: `features/admin/components/user-permissions/user-permissions.component.{html,scss}`
- Modify: `features/help/help.component.{html,scss}`

- [ ] **Step 1: Update user-permissions.component.html**

Current wrapper: `<div class="flex gap-4 h-full">` → left `<div class="card w-80">` (user list) → right `<div class="card flex-1">` (permission editor).

Apply Pattern E:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title"><span class="title">User Permissions</span></div>
    </div>
    <div class="app-card-body--flush">
      <div class="split-panel">
        <div class="split-panel__list">
          <!-- existing user list content unchanged (search + user items) -->
        </div>
        <div class="split-panel__detail">
          <!-- existing permission editor content unchanged -->
        </div>
      </div>
    </div>
  </div>
</div>
```

Remove the inner `.card` divs on both panels — the outer `.app-card` is the card now. The `split-panel__detail` has its own `1.5rem` padding from the global class.

In `user-permissions.component.scss`: delete the outer flex wrapper rules (`.flex`, `.gap-4`, `.h-full` if scoped). Keep inner permission item colour rules (`.bg-green-50` etc. — these are fine as component styles or PrimeNG utilities).

- [ ] **Step 2: Update help.component.html**

Current wrapper: `<div class="help-container">` → `<div class="help-header">` (title + subtitle) → `<div class="help-search">` → `<div class="help-content">` (`.help-sidebar` + `.help-main`).

Apply Pattern E. The help search goes in `.card-toolbar`. Sidebar = `split-panel__list`. Main content = `split-panel__detail`:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Help & Documentation</span>
        <span class="subtitle">Browse topics or search for answers</span>
      </div>
    </div>
    <div class="card-toolbar">
      <!-- existing search input unchanged -->
    </div>
    <div class="app-card-body--flush">
      <div class="split-panel">
        <div class="split-panel__list">
          <!-- existing category buttons unchanged -->
        </div>
        <div class="split-panel__detail">
          <!-- existing topics/detail content unchanged -->
        </div>
      </div>
    </div>
  </div>
</div>
```

In `help.component.scss`: delete `.help-container`, `.help-header`, `.help-search`, `.help-content`, `.help-sidebar`, `.help-main` rules. Keep `.topic-card`, `.help-icon` and other inner styling.

- [ ] **Step 3: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/admin/components/user-permissions/ frontend/eliteleads-ui/src/app/features/help/
git commit -m "feat: standardize user-permissions and help to Pattern E split-panel layout"
```

---

## Task 10: Pattern F — Custom layout screens

**Files:**
- Modify: `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.{html,scss}`
- Modify: `features/inventory/components/live-listings/live-listings.component.{html,scss}`

- [ ] **Step 1: Update pipeline-kanban.component.html**

Current wrapper: `<div class="kanban-page">` → `<div class="page-header">` (title "Pipeline") → kanban board.

Apply Pattern F:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Pipeline</span>
      </div>
      <!-- add any existing action buttons here -->
    </div>
    <div class="app-card-body--flush">
      <!-- existing kanban board markup unchanged -->
    </div>
  </div>
</div>
```

The kanban board's horizontal overflow needs to work inside the card. In `pipeline-kanban.component.scss`:
- Delete `.kanban-page` outer rule
- On the kanban board container (`.kanban-board` or similar), ensure `overflow-x: auto` is set so columns scroll horizontally within the card on small screens

- [ ] **Step 2: Update live-listings.component.html**

Current wrapper: `<div class="live-listings">` → `<div class="listings-toolbar">` (search + filter button + credit badge) → filter chips → lead rows → p-paginator.

Apply Pattern F:

```html
<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Live Listings</span>
      </div>
      <div class="app-card-actions">
        <!-- credit balance badge -->
      </div>
    </div>
    <div class="card-toolbar">
      <!-- search input + Advanced Filter button -->
      <!-- filter chips row (active filters) -->
    </div>
    <div class="app-card-body--flush">
      <!-- existing .lead-row elements unchanged -->
      <!-- existing p-paginator unchanged -->
    </div>
  </div>
</div>
```

In `live-listings.component.scss`: delete `.live-listings` and `.listings-toolbar` outer rules. Keep `.lead-row`, `.lead-info`, avatar rules.

- [ ] **Step 3: Build and commit**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npx ng build --configuration=development 2>&1 | grep "ERROR"
```

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/ frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/
git commit -m "feat: standardize kanban and live listings to Pattern F layout"
```

---

## Task 11: Final verification

- [ ] **Step 1: Full Angular build — zero errors**

```bash
cd "D:/Projects/EliteLeads/frontend/eliteleads-ui"
npm run build -- --configuration=development 2>&1 | tail -5
```
Expected: `Application bundle generation complete.` with 0 errors.

- [ ] **Step 2: Check for leftover old wrapper classes**

```bash
grep -rn "leads-page\|unassigned-page\|archived-page\|companies-page\|user-list-page\|lookup-page\|sa-page\|insights-page\|kanban-page\|live-listings\|inventory-logs\|agency-dashboard\|admin-dashboard\|lead-detail\|help-container\|profile-page" "D:/Projects/EliteLeads/frontend/eliteleads-ui/src/app/features" --include="*.html" --include="*.scss"
```
Expected: no matches (or only matches inside `.scss` rules that have already been deleted — if any remain, delete them).

- [ ] **Step 3: Check for remaining hardcoded dialog pixel widths**

```bash
grep -rn "width: '[0-9]*px'" "D:/Projects/EliteLeads/frontend/eliteleads-ui/src/app/features" --include="*.html"
```
Expected: no matches. If any remain, replace with `width: 'min(560px, 95vw)'` (or `min(680px, 95vw)` for large dialogs).

- [ ] **Step 4: Final commit if any cleanup needed**

```bash
cd "D:/Projects/EliteLeads"
git add frontend/eliteleads-ui/src/
git commit -m "fix: remove remaining old wrapper classes and hardcoded dialog widths"
```
(Skip if nothing changed.)
