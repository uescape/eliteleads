# UI Standardization — Authenticated Screens Design Spec

**Date:** 2026-05-03
**Scope:** All 36 authenticated (post-login) screens. Public pages (Landing, Pricing, Contact) and auth pages (Login, Register) are excluded.

---

## Goal

Replace the current inconsistent mix of custom wrappers, missing padding, inline styles, and ad-hoc card usage with a single, composable layout system. Every authenticated screen must feel like it belongs to the same product: consistent spacing, card-wrapped content, theme-adaptive colours, and responsive behaviour at all breakpoints.

---

## Layout Primitives (Global — `styles.scss`)

### 1. `.page-wrapper`
Outer container for every authenticated screen's content area.

```scss
.page-wrapper {
  max-width: 1400px;
  margin: 0 auto;
  padding: 1.5rem;

  @media (max-width: 768px) { padding: 1rem; }
  @media (max-width: 576px) { padding: 0.75rem; }
}
```

### 2. `.app-card`
Standard card shell. Applied to `div.card` (PrimeNG utility) or directly as a wrapper.

```scss
.app-card {
  border-radius: 12px;
  background: var(--surface-card);
  border: 1px solid var(--el-content-border);
  box-shadow: 0 1px 3px rgba(0,0,0,0.06);
  overflow: hidden;
}

.mt-card { margin-top: 1.25rem; }
```

### 3. `.app-card-header`
Title + action buttons row at the top of every card.

```scss
.app-card-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.125rem 1.5rem;
  border-bottom: 1px solid var(--el-content-border);
  flex-wrap: wrap;
}

.app-card-title {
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
    margin-top: 0.125rem;
  }
}

.app-card-actions {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-shrink: 0;
}
```

### 4. `.app-card-body`
Standard padded body. Variant `--flush` removes padding for edge-to-edge tables and tabs.

```scss
.app-card-body        { padding: 1.5rem; }
.app-card-body--flush { padding: 0; }
```

### 5. `.card-toolbar`
Filter/search row that sits between the card header and a flush table.

```scss
.card-toolbar {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-wrap: wrap;
  padding: 0.875rem 1.5rem;
  background: var(--surface-ground);
  border-bottom: 1px solid var(--el-content-border);
}
```

### 6. `.card-section`
Logical grouping divider inside a single card (used when one card holds multiple content groups).

```scss
.card-section {
  padding: 1.25rem 1.5rem;
  border-top: 1px solid var(--el-content-border);

  &:first-child { border-top: none; }
}

.card-section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 1rem;

  .section-title {
    font-size: 0.8rem;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.06em;
    color: var(--text-color-secondary);
  }
}
```

---

## Content Patterns

### Stats Grid
Used on dashboards, overviews, and report summary rows.

```scss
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
```

### Charts Grid
Two equal-width chart panels side by side, collapsing to single column on tablet.

```scss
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
```

### Form Grid
Two-column form layout inside dialogs and full-page forms.

```scss
.form-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1rem;

  @media (max-width: 576px) { grid-template-columns: 1fr; }

  .field-full { grid-column: 1 / -1; }
}
```

### Data Table Standard
All `p-table` instances use consistent classes and are always wrapped in `.table-responsive`.

- `styleClass="p-datatable-sm p-datatable-striped"` on every `p-table`
- Wrapped in `<div class="table-responsive">`
- Inside `.app-card-body--flush` so table runs edge-to-edge
- Pagination row has `padding: 0.5rem 1rem`

### Dialog Standard
All `p-dialog` instances use responsive width — no more fixed pixel values.

```html
[style]="{ width: 'min(560px, 95vw)' }"
```

Large dialogs (Source Mapping, Webhooks): `min(680px, 95vw)`.

---

## Screen Compositions

### Pattern A — Single card with header + body
Simple list or form screens with one content area.

```
page-wrapper
  └─ app-card
       ├─ app-card-header  (title + actions)
       └─ app-card-body--flush
            ├─ card-toolbar  (optional — filters/search)
            └─ table-responsive > p-table
```

**Screens using Pattern A:**
Lead List, Unassigned Pool, Lost & Archived, Task Scheduler, Campaigns List, Agency Directory, User Management, Config/Lookups, Masking Config, Marketplace Config, Subscription Plans, Super Admin Agencies, Inventory Logs.

---

### Pattern B — Stats card + table card
Dashboard-style screens with summary metrics above and a data table below.

```
page-wrapper
  ├─ app-card  (stats + optional charts)
  │    ├─ app-card-header  (title)
  │    └─ app-card-body
  │         ├─ stats-grid
  │         └─ charts-grid  (if charts present)
  └─ app-card mt-card  (data table)
       ├─ app-card-header  (section title + optional action)
       └─ app-card-body--flush
            └─ table-responsive > p-table
```

**Screens using Pattern B:**
Dashboard, Agency Performance, Lead Velocity, Conversion Reports, Agency Dashboard, Admin Dashboard, Super Admin Overview.

---

### Pattern C — Single card with internal sections
Screens with multiple logical groups that don't warrant separate cards.

```
page-wrapper
  └─ app-card
       ├─ app-card-header  (title + actions)
       ├─ card-section  (group 1)
       │    ├─ card-section-header
       │    └─ [content]
       └─ card-section  (group 2)
            ├─ card-section-header
            └─ table-responsive > p-table
```

**Screens using Pattern C:**
API Config (keys + credentials), Webhooks (endpoints + event log), Source Mapping (mappings + detection rules).

---

### Pattern D — Tabbed card
Screens where tabs divide content sections.

```
page-wrapper
  └─ app-card
       ├─ app-card-header  (title + actions)
       └─ app-card-body--flush
            └─ p-tabs  (edge-to-edge within card)
```

**Screens using Pattern D:**
Campaign Detail, Lead Detail, Bulk Import, RBAC, Profile, Agency Detail (Super Admin).

---

### Pattern E — Split panel
Two-panel screens with a narrow selector list on the left and a detail area on the right.

```
page-wrapper
  └─ app-card
       ├─ app-card-header  (title)
       └─ app-card-body--flush
            └─ split-panel
                 ├─ split-panel__list   (280px, border-right)
                 └─ split-panel__detail (flex: 1)
```

```scss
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
    &__list { width: 100%; border-right: none; border-bottom: 1px solid var(--el-content-border); }
  }
}
```

**Screens using Pattern E:**
User Permissions, Help.

---

### Pattern F — Kanban / custom layout
Screens that have non-standard content (kanban board, card grid). These still use `.page-wrapper` and an `.app-card-header` card at the top, but the body is custom.

```
page-wrapper
  └─ app-card
       ├─ app-card-header  (title + actions)
       └─ app-card-body--flush
            └─ [kanban-board / listing-rows / custom]
```

**Screens using Pattern F:**
Pipeline Kanban, Live Listings.

---

## Removed / Replaced

The following custom wrapper classes are deleted from component SCSS files as each screen is updated:

| Old class | Screen | Replaced by |
|-----------|--------|-------------|
| `.insights-page` | Agency Perf, Lead Velocity, Conversion | `.page-wrapper` |
| `.kanban-page` | Pipeline Kanban | `.page-wrapper` |
| `.live-listings` | Live Listings | `.page-wrapper` |
| `.inventory-logs` | Inventory Logs | `.page-wrapper` |
| `.help-container` | Help | `.page-wrapper` |
| `.page-content` (old) | Various | `.page-wrapper` (renamed) |
| `.page-header` (old) | Various | `.app-card-header` inside card |

---

## Responsive Breakpoints

| Breakpoint | Behaviour |
|------------|-----------|
| `> 1400px` | `.page-wrapper` max-width caps at 1400px, centered |
| `992px–1400px` | Full layout, normal padding |
| `768px–992px` | Charts grid collapses to 1 column; sidebar/split panels stack |
| `576px–768px` | `.page-wrapper` padding reduces to 1rem |
| `< 576px` | Padding reduces to 0.75rem; form grids go single-column; dialog max 95vw |

---

## Theme Adaptivity

All layout classes use CSS custom properties from the existing token system:

- Borders → `--el-content-border`
- Card background → `--surface-card`
- Body/ground → `--surface-ground`
- Text → `--el-content-text`, `--text-color-secondary`
- Primary accent → `--primary-color`

No hardcoded hex colours in layout CSS. Every card, border, and background switches automatically with `data-theme` and `data-accent`.

---

## Implementation Order

1. Add all utility classes to `styles.scss` (one commit)
2. Update screens in this order:
   - Pattern A screens (13 screens — largest group, most mechanical)
   - Pattern B screens (7 screens — dashboards)
   - Pattern C screens (3 screens — sectioned cards)
   - Pattern D screens (4 screens — tabbed)
   - Pattern E screens (2 screens — split panel)
   - Pattern F screens (3 screens — custom layout)
3. Remove old wrapper classes from component SCSS files
4. Final build verification
