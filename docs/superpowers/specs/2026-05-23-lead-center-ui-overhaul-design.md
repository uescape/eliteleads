# Lead Center UI Overhaul — Design Spec

**Date:** 2026-05-23
**Scope:** All 4 Lead Center screens — Pipeline Kanban, Lead Detail, Lead Inbox, Unassigned Pool
**Design direction:** Modern SaaS (clean whitespace, indigo/violet accents, subtle shadows — Linear/Notion aesthetic)
**Approach:** Full UX re-architecture — new two-column Lead Detail, enriched Kanban cards, inline hover actions, column collapse, cohesive design language across all screens

---

## Design System — Shared Tokens

All 4 screens use a consistent set of visual decisions. No new CSS variables are introduced — all values map to existing PrimeNG/Sakai tokens plus the `el-*` custom properties from the theme system.

| Element | Value |
|---|---|
| Primary accent | `#6366f1` (indigo-500) — already the app primary |
| Card background | `var(--surface-card)` |
| Section background | `var(--surface-ground)` (`#f8fafc` light / dark equivalent) |
| Border | `var(--el-content-border)` |
| Muted text | `var(--text-color-secondary)` |
| Card border-radius | `10px` (cards), `12px` (page-level shells) |
| Row hover | `var(--surface-hover)` |
| Selected row | `var(--highlight-bg)` |

### Avatar Gradient Palette

Lead avatars use a deterministic gradient derived from the lead's name initial. Six gradients cycling by index:

```
0: indigo   → violet   (#6366f1 → #8b5cf6)
1: pink     → rose     (#ec4899 → #f43f5e)
2: emerald  → green    (#10b981 → #059669)
3: amber    → orange   (#f59e0b → #d97706)
4: purple   → violet   (#8b5cf6 → #7c3aed)
5: cyan     → sky      (#06b6d4 → #0284c7)
```

A `getAvatarGradient(name: string): string` utility picks gradient index `(name.charCodeAt(0) % 6)` and returns a CSS `linear-gradient(135deg, ...)` string.

### Rating Chip Classes

```scss
.chip-hot  { background: #fef3c7; color: #d97706; }  // HOT
.chip-warm { background: #fce7f3; color: #be185d; }  // WARM
.chip-cold { background: #eff6ff; color: #3b82f6; }  // COLD
```

---

## Screen 1 — Pipeline Kanban

### Layout

- Outer shell: `.page-wrapper` → `.app-card` (existing primitives, unchanged)
- Board header bar: title ("Pipeline"), meta line ("N stages · M leads · $Xk total value"), right-side action button ("+ Add Lead" only — Filter/Sort are out of scope)
- Board body: horizontal-scroll flex container, `gap: 0.875rem`, `padding: 1rem`

### Column redesign

Each column (`width: 295px`, `flex-shrink: 0`) has:

1. **Column header** — `border-top: 3px solid <stage-color>`, white background
   - Left: stage name (bold, 0.82rem) + lead count pill
   - Right: deal value (muted, 0.72rem) + collapse toggle button (`−` / `+`)
2. **Progress bar** — 2px strip below header, filled % = `Math.min(col.leads.length / 10, 1) * 100`. Denominator is fixed at 10 (stages have no capacity field). Color matches stage color.
3. **Drop zone** — `background: var(--surface-ground)`, `padding: 0.6rem`, `gap: 0.5rem`
4. **"+ Add lead to [Stage]"** button — dashed indigo border, at the bottom of each column body. Clicking navigates to `/leads/inbox` (Lead Inbox) where the admin can assign an unassigned lead to a team member; no new dialog is required.

**Collapsed state:** Column shrinks to `width: 44px`. Shows a vertical colored bar, rotated stage name, and lead count. Click anywhere on the collapsed column to expand it. CDK drag-and-drop remains active on collapsed columns (drop zone still registered).

### Lead card redesign

```
┌─────────────────────────────────────────┐
│ ⠿  [Avatar]  Name (bold)          [···] │  ← hover reveals action buttons
│              Job Title                  │
│              🏢 Company Name            │
│              [Score bar ████░░] 72  HOT │
│  ─────────────────────────────────────  │
│  [JD] Owner Name               May 20  │
└─────────────────────────────────────────┘
```

- **Avatar:** 28px circle, gradient from `getAvatarGradient(name)`, initials (first + last initial)
- **Rating chip:** HOT / WARM / COLD using chip classes above
- **Score bar:** `height: 3px`, fills to `leadScore / 100`, color `#6366f1`
- **Owner pill:** 16px avatar + owner name at bottom, separated by a 1px `var(--surface-ground)` divider
- **Hover action buttons** (`opacity: 0` → `1` on `:hover`): three icon buttons (📞 Call, ✉ Email, 👤 Assign) positioned `absolute top-right`. Each is 22×22px, rounded, `background: var(--surface-ground)`. On button hover: `background: #6366f1; color: #fff`.
  - Call → `tel:` link using `lead.phone`
  - Email → `mailto:` link using `lead.email`
  - Assign → opens existing assign-owner dialog

### Component changes (`pipeline-kanban.component`)

- Add `collapsed: boolean` per column (default `false`) — stored in component state, not persisted
- Add `totalValue` computed per column: `col.leads.reduce((s, l) => s + (l.budget ?? 0), 0)`
- Add `getAvatarGradient(name)` utility method
- Add `getInitials(first, last)` utility method
- Card hover actions: three `(click.stop)` bound buttons inside the card, prevented from bubbling to `openLead()`

---

## Screen 2 — Lead Detail

### Layout — Two-column

```
┌──────────────────────────────────────────────────────────────────┐
│  ← Pipeline                    (breadcrumb in topbar area)       │
├────────────────────┬─────────────────────────────────────────────┤
│   SIDEBAR (256px)  │   MAIN (flex: 1)                            │
│   fixed position   │   Overview │ Pipeline & Tasks │ Activity Log│
│                    │   ─────────────────────────────────────────  │
│   [Avatar 64px]    │   Contact Information                        │
│   Name             │   2-column info grid (no collapsible panels) │
│   Title · Company  │                                              │
│   [Call] [Email]   │   Company                                    │
│   ──────────────   │   2-column info grid                         │
│   Lead Score bar   │                                              │
│   Rating chip      │   Recent Activity (preview — last 3 items)  │
│   Stage chip       │                                              │
│   ──────────────   │                                              │
│   Owner            │                                              │
│   Source           │                                              │
│   Budget           │                                              │
│   Added date       │                                              │
│   ──────────────   │                                              │
│   Status chip      │                                              │
└────────────────────┴─────────────────────────────────────────────┘
```

### Sidebar spec

- `width: 256px`, `flex-shrink: 0`, `border-right: 1px solid var(--el-content-border)`, `background: var(--surface-ground)`
- **Back link** (`← Pipeline`) at top — navigates `router.back()`, styled as muted text link
- **Avatar:** 64px, gradient, initials, `box-shadow: 0 4px 12px rgba(99,102,241,0.3)`
- **Call / Email buttons:** side-by-side, equal width. Call = primary (indigo fill), Email = ghost
- **Stats section:** `display: flex; flex-direction: column; gap: 0.75rem; overflow-y: auto; flex: 1`
  - Each stat: label (0.65rem, uppercase, muted) + value
  - Score: label + `score-bar` (6px height) + number
  - Rating: label + chip
  - Stage: label + indigo chip
  - Divider `1px`
  - Owner: label + 22px avatar pill + name
  - Source, Budget, Added: plain text values
  - Divider `1px`
  - Status: label + chip

### Main area spec

- **Header bar:** breadcrumb left (`Lead Center › Pipeline › Name`), action buttons right (Edit, Reassign, Archive). Archive styled with red hover state.
- **Tabs:** retain existing 3 tabs (Overview, Pipeline & Tasks, Activity Log). Tab bar uses `border-bottom: 2px solid #6366f1` on active tab.
- **Overview tab — replaces collapsible p-panels:**
  - "Contact Information" section: 2-column `info-grid` with Email, Phone, Mobile, LinkedIn, City/State, Country. Email and LinkedIn are `<a>` links.
  - "Company" section: Company (link to company detail), Industry, Department, Website
  - "Recent Activity" section: last 3 activity items in a light `var(--surface-ground)` box. Each item: colored dot + text + relative timestamp. "View all →" link navigates to the Activity Log tab.
- **Pipeline & Tasks tab** and **Activity Log tab:** content unchanged from current implementation.

### Component changes (`lead-detail.component`)

- Add `getAvatarGradient(name)` (shared utility — extract to `core/utils/avatar.util.ts`)
- Add `getInitials(firstName, lastName)` to same utility
- Remove `p-panel` imports and usage from Overview tab
- Add breadcrumb using router state or `ActivatedRoute` snapshot
- Sidebar `overflow-y: auto` on stats section — page scroll is in the main area only

---

## Screen 3 — Lead Inbox

### Layout changes

- Card header: left side has title + amber badge (`N unassigned`) + subtitle ("Imported leads with no owner — assign to move them into the pipeline")
- **Bulk bar moves into the card header** right side. It is hidden when `selectedLeads.length === 0` and shows when ≥ 1 row is selected: selected count (indigo bold) + owner `<p-select>` (min-width 180px) + "Assign All" primary button + "Clear" ghost button.

### Table column changes

Current columns: Name, Email, Phone, Company, Source, Created, Assign To

New columns: (checkbox) · Lead (avatar + name + title) · Company · Score · Rating · Source · Added · Assign To

- **Lead column:** 32px avatar (gradient initials) + name link + job title below
- **Company:** plain text, 0.82rem
- **Score:** mini 48px score bar + numeric score (same as Kanban card style)
- **Rating:** HOT/WARM/COLD chip
- **Source:** plain text
- **Added:** short date
- **Assign To:** `<p-select>` (min-width 140px) + ✓ icon button. Button is disabled when no owner selected. Button uses `severity="success"` styling.

### Empty state

When `totalRecords === 0`: centered layout with ✅ icon (2.5rem), "Inbox is clear" heading, "All imported leads have been assigned to a team member." subtext. Green icon color.

---

## Screen 4 — Unassigned Pool

### Layout changes

- Card header: title + indigo badge (`N pending`) + subtitle ("Leads acquired but not yet placed into a pipeline stage")
- No bulk selection (single-stage assignment per row is the intended workflow)

### Table column changes

Current columns: Name, Email, Owner, Acquired, Assign Stage, Actions

New columns: Lead (avatar + name + title + company below) · Owner (avatar pill) · Score · Rating · Acquired · Move to Stage

- **Lead column:** 32px avatar + name link + "Title · Company" subtitle below (combined into one line)
- **Owner:** 18px avatar dot + owner name
- **Score:** mini score bar + number
- **Rating:** chip
- **Acquired:** short date
- **Move to Stage:** `<p-select>` for stage + "Move →" primary button (disabled until stage selected)

### Empty state

When no leads: centered layout with 🎯 icon, "Pool is empty" heading, "All acquired leads have been placed into a pipeline stage." subtext.

---

## Shared Utility — `avatar.util.ts`

New file: `frontend/eliteleads-ui/src/app/core/utils/avatar.util.ts`

```typescript
const GRADIENTS = [
  'linear-gradient(135deg, #6366f1, #8b5cf6)',
  'linear-gradient(135deg, #ec4899, #f43f5e)',
  'linear-gradient(135deg, #10b981, #059669)',
  'linear-gradient(135deg, #f59e0b, #d97706)',
  'linear-gradient(135deg, #8b5cf6, #7c3aed)',
  'linear-gradient(135deg, #06b6d4, #0284c7)',
];

export function getAvatarGradient(name: string): string {
  const idx = name ? name.charCodeAt(0) % GRADIENTS.length : 0;
  return GRADIENTS[idx];
}

export function getInitials(firstName: string, lastName: string): string {
  return `${(firstName?.[0] ?? '').toUpperCase()}${(lastName?.[0] ?? '').toUpperCase()}`;
}
```

Both functions are used in all 4 components. Import from this single location.

---

## File Map

| File | Action |
|---|---|
| `core/utils/avatar.util.ts` | **Create** — `getAvatarGradient`, `getInitials` |
| `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.ts` | **Modify** — add `collapsed[]`, `totalValue()`, `getAvatarGradient`, `getInitials`, hover action handlers |
| `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.html` | **Rewrite** — board header bar, column header redesign, progress bar, rich cards, hover actions, collapse, add-lead-per-column, collapsed column |
| `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.scss` | **Rewrite** — new card styles, hover actions, collapsed column, progress bar, add-lead button |
| `features/lead-center/components/lead-detail/lead-detail.component.ts` | **Modify** — add `getAvatarGradient`, `getInitials`, recent activity preview slice |
| `features/lead-center/components/lead-detail/lead-detail.component.html` | **Rewrite** — two-column layout, sidebar, flat info grid replacing p-panels, breadcrumb, activity preview |
| `features/lead-center/components/lead-detail/lead-detail.component.scss` | **Rewrite** — sidebar, two-column flex layout, info-grid, chip styles |
| `features/leads/components/unassigned-leads/unassigned-leads.component.ts` | **Modify** — no logic changes; column order update only |
| `features/leads/components/unassigned-leads/unassigned-leads.component.html` | **Rewrite** — new column set, avatar+name lead cell, score bar, rating chip, bulk bar in header |
| `features/leads/components/unassigned-leads/unassigned-leads.component.scss` | **Modify** — add score-bar, chip, row-avatar, bulk-bar-in-header styles |
| `features/lead-center/components/unassigned-pool/unassigned-pool.component.ts` | **Modify** — add `getAvatarGradient`, `getInitials` |
| `features/lead-center/components/unassigned-pool/unassigned-pool.component.html` | **Rewrite** — new column set, avatar+name lead cell, owner pill, score bar, rating chip, "Move →" button |
| `features/lead-center/components/unassigned-pool/unassigned-pool.component.scss` | **Modify** — add shared table styles |

---

## Out of Scope

- Backend changes: none required. All new fields (budget, leadRating, leadScore, company) are already present in `LeadResponseDto` and `LeadAcquisitionDto`.
- The "Call" and "Email" hover actions on Kanban cards open `tel:` and `mailto:` links — no new API endpoints.
- The "Add lead to [Stage]" per-column button navigates to `/leads/inbox` — no new dialog component.
- Notification, campaign, and insights screens are not touched.
- Dark mode: all new styles use existing CSS custom properties — dark mode works automatically.
