# Lead Center UI Overhaul — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Redesign all 4 Lead Center screens (Pipeline Kanban, Lead Detail, Lead Inbox, Unassigned Pool) with a modern SaaS aesthetic: indigo/violet accents, avatar gradient initials, score bars, rating chips, and a two-column Lead Detail layout.

**Architecture:** Frontend-only changes except Task 2, which extends `AcquiredLeadResponseDto` on the backend to expose `leadRating`, `leadScore`, `companyName`, and contact enrichment fields by joining through the `Lead` navigation. No new routes, no new services, no new dialog components.

**Tech Stack:** Angular 19 standalone components, PrimeNG v20, `@angular/cdk/drag-drop`, SCSS, ASP.NET Core 10 (.NET)

**Design spec:** `docs/superpowers/specs/2026-05-23-lead-center-ui-overhaul-design.md`

---

## File Map

| File | Action |
|---|---|
| `frontend/eliteleads-ui/src/app/core/utils/avatar.util.ts` | **Create** |
| `EliteLeads.Core/Entities/LeadAcquisition.cs` | **Modify** — add `Lead` navigation property |
| `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs` | **Modify** — configure FK relationship |
| `EliteLeads.Application/DTOs/WorkflowDto.cs` | **Modify** — add enrichment fields to DTO |
| `EliteLeads.Application/Services/LeadWorkflowService.cs` | **Modify** — include Lead in queries + map fields |
| `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts` | **Modify** — add enrichment fields to TS interface |
| `frontend/eliteleads-ui/src/styles.scss` | **Modify** — add shared chip + score-bar styles |
| `pipeline-kanban.component.ts` | **Modify** — add collapse state, computed totals, utility methods |
| `pipeline-kanban.component.html` | **Rewrite** — board header, enriched cards, hover actions, collapse |
| `pipeline-kanban.component.scss` | **Rewrite** — new card styles, collapsed column, progress bar |
| `lead-detail.component.ts` | **Modify** — add utility methods, activeTab binding, activity preload |
| `lead-detail.component.html` | **Rewrite** — two-column layout, sidebar, flat info grid |
| `lead-detail.component.scss` | **Rewrite** — sidebar, two-column flex, info-grid |
| `unassigned-leads.component.html` | **Rewrite** — new column set, avatar+name lead cell, score/rating |
| `unassigned-leads.component.scss` | **Modify** — score bar, chip, avatar row styles |
| `unassigned-pool.component.html` | **Rewrite** — new column set, avatar+name, score/rating, move button |
| `unassigned-pool.component.scss` | **Modify** — score bar, chip, avatar styles |

---

### Task 1: Create the shared avatar utility

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/utils/avatar.util.ts`

- [ ] **Step 1: Create the utility file**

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

export function getInitials(firstName?: string, lastName?: string): string {
  return `${(firstName?.[0] ?? '').toUpperCase()}${(lastName?.[0] ?? '').toUpperCase()}`;
}
```

- [ ] **Step 2: Build to verify**

Run from `frontend/eliteleads-ui`:
```
ng build --configuration development 2>&1 | tail -5
```
Expected: `Build at: ... - Hash: ...` (0 errors)

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/utils/avatar.util.ts
git commit -m "feat: add shared avatar gradient and initials utility"
```

---

### Task 2: Extend AcquiredLeadResponseDto with Lead enrichment fields (backend)

The Kanban, Lead Detail, and Unassigned Pool all use `AcquiredLeadResponseDto` which currently lacks `leadRating`, `leadScore`, `companyName`, and contact enrichment fields. These live on the linked `Lead` entity. This task adds a navigation property and maps the fields.

**Context:** `LeadAcquisition` has a nullable `LeadId` FK referencing `Lead`. No navigation exists yet. `Lead` has `LeadRating`, `LeadScore`, `CompanyName`, `MobilePhone`, `LinkedInUrl`, `City`, `State`, `Country`, `Industry`, `Department`, `Website`.

**Files:**
- Modify: `EliteLeads.Core/Entities/LeadAcquisition.cs`
- Modify: `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs`
- Modify: `EliteLeads.Application/DTOs/WorkflowDto.cs`
- Modify: `EliteLeads.Application/Services/LeadWorkflowService.cs`

- [ ] **Step 1: Add Lead navigation property to LeadAcquisition entity**

In `EliteLeads.Core/Entities/LeadAcquisition.cs`, add this line after `public long? LeadId { get; set; }`:

```csharp
public virtual Lead? Lead { get; set; }
```

The full file should now contain both:
```csharp
public long? LeadId { get; set; }
public virtual Lead? Lead { get; set; }
```

- [ ] **Step 2: Configure the EF relationship in DbContext**

In `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs`, inside the `builder.Entity<LeadAcquisition>(entity =>` block, add after the existing `entity.HasIndex` lines and before the closing `});`:

```csharp
entity.HasOne(d => d.Lead)
    .WithMany()
    .HasForeignKey(d => d.LeadId)
    .IsRequired(false)
    .OnDelete(DeleteBehavior.SetNull);
```

- [ ] **Step 3: Add enrichment fields to AcquiredLeadResponseDto**

In `EliteLeads.Application/DTOs/WorkflowDto.cs`, add to the `AcquiredLeadResponseDto` class, after the `Tags` property:

```csharp
// Lead enrichment — populated from linked Lead record via LeadId
public string? LeadRating { get; set; }    // Cold | Warm | Hot
public int? LeadScore { get; set; }
public string? CompanyName { get; set; }
public string? SourceName { get; set; }
public string? MobilePhone { get; set; }
public string? LinkedInUrl { get; set; }
public string? City { get; set; }
public string? State { get; set; }
public string? Country { get; set; }
public string? Industry { get; set; }
public string? Department { get; set; }
public string? Website { get; set; }
```

- [ ] **Step 4: Add .Include(a => a.Lead) and .Include(a => a.Source) to GetAcquiredLeadsAsync**

In `EliteLeads.Application/Services/LeadWorkflowService.cs`, find `GetAcquiredLeadsAsync`. The `var query = user.AgencyId.HasValue ? ...` block currently includes Owner, PipelineStage, Tags. Update both branches to also include Lead and Source:

```csharp
var query = user.AgencyId.HasValue
    ? _context.LeadAcquisitions
        .Include(a => a.Lead)
        .Include(a => a.Owner)
        .Include(a => a.PipelineStage)
        .Include(a => a.Source)
        .Include(a => a.Tags).ThenInclude(t => t.Tag)
        .Where(a => a.AgencyId == user.AgencyId && a.IsDeleted != true)
        .AsNoTracking()
    : _context.LeadAcquisitions
        .Include(a => a.Lead)
        .Include(a => a.Owner)
        .Include(a => a.PipelineStage)
        .Include(a => a.Source)
        .Include(a => a.Tags).ThenInclude(t => t.Tag)
        .Where(a => a.OwnerId == userId && a.IsDeleted != true)
        .AsNoTracking();
```

- [ ] **Step 5: Add .Include(a => a.Lead) and .Include(a => a.Source) to GetAcquiredLeadByIdAsync**

In the same file, find the `GetAcquiredLeadByIdAsync` query. Replace:

```csharp
var acquisition = await _context.LeadAcquisitions
    .Include(a => a.Owner)
    .Include(a => a.PipelineStage)
    .Include(a => a.Tags).ThenInclude(t => t.Tag)
    .AsNoTracking()
    .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);
```

With:

```csharp
var acquisition = await _context.LeadAcquisitions
    .Include(a => a.Lead)
    .Include(a => a.Owner)
    .Include(a => a.PipelineStage)
    .Include(a => a.Source)
    .Include(a => a.Tags).ThenInclude(t => t.Tag)
    .AsNoTracking()
    .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);
```

- [ ] **Step 6: Update MapToDto to map the new fields**

In `LeadWorkflowService.cs`, replace the entire `private static AcquiredLeadResponseDto MapToDto(LeadAcquisition a) => new()` block with:

```csharp
private static AcquiredLeadResponseDto MapToDto(LeadAcquisition a) => new()
{
    AcquisitionId = a.AcquisitionId,
    LeadId = a.LeadId,
    FirstName = a.FirstName,
    LastName = a.LastName,
    Email = a.Email,
    Phone = a.Phone,
    Title = a.Title,
    OwnerId = a.OwnerId,
    OwnerName = a.Owner?.FullName,
    AgencyId = a.AgencyId,
    PipelineStageId = a.PipelineStageId,
    PipelineStageName = a.PipelineStage?.StageName,
    CampaignId = a.CampaignId,
    AcquiredAt = a.AcquiredAt,
    EstimatedValue = a.EstimatedValue,
    Currency = a.Currency,
    ExpectedCloseDate = a.ExpectedCloseDate,
    Probability = a.Probability,
    WonAt = a.WonAt,
    LostAt = a.LostAt,
    LostReason = a.LostReason,
    LastContactedAt = a.LastContactedAt,
    NextFollowUpAt = a.NextFollowUpAt,
    // Lead enrichment
    LeadRating = a.Lead?.LeadRating,
    LeadScore = a.Lead?.LeadScore,
    CompanyName = a.Lead?.CompanyName,
    SourceName = a.Source?.Name,
    MobilePhone = a.Lead?.MobilePhone,
    LinkedInUrl = a.Lead?.LinkedInUrl,
    City = a.Lead?.City,
    State = a.Lead?.State,
    Country = a.Lead?.Country,
    Industry = a.Lead?.Industry,
    Department = a.Lead?.Department,
    Website = a.Lead?.Website,
    Tags = a.Tags.Select(t => new LeadTagDto
    {
        TagId = t.TagId,
        AgencyId = t.Tag.AgencyId,
        Name = t.Tag.Name,
        Color = t.Tag.Color
    }).ToList()
};
```

- [ ] **Step 7: Build the API**

Run from the solution root:
```
dotnet build EliteLeads.API
```
Expected: `Build succeeded. 0 Error(s)`

If you get "No navigation property 'Lead'" — verify `LeadAcquisition.cs` has the navigation property added in Step 1.
If you get "No navigation property 'Source'" — `Source` navigation already exists on `LeadAcquisition` (it is a `Lookup`). Check the existing entity file to confirm.

- [ ] **Step 8: Commit backend changes**

```bash
git add EliteLeads.Core/Entities/LeadAcquisition.cs
git add EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs
git add EliteLeads.Application/DTOs/WorkflowDto.cs
git add EliteLeads.Application/Services/LeadWorkflowService.cs
git commit -m "feat: extend AcquiredLeadResponseDto with leadRating, leadScore, company, contact enrichment"
```

---

### Task 3: Update the frontend TypeScript model

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts`

- [ ] **Step 1: Add enrichment fields to AcquiredLeadResponseDto interface**

In `workflow.model.ts`, the current interface ends with `tags: ...`. Add these fields before `tags`:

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
  // Deal fields
  estimatedValue?: number;
  currency?: string;
  expectedCloseDate?: string;
  probability?: number;
  wonAt?: string;
  lostAt?: string;
  lostReason?: string;
  lastContactedAt?: string;
  nextFollowUpAt?: string;
  // Lead enrichment
  leadRating?: 'Cold' | 'Warm' | 'Hot';
  leadScore?: number;
  companyName?: string;
  sourceName?: string;
  mobilePhone?: string;
  linkedInUrl?: string;
  city?: string;
  state?: string;
  country?: string;
  industry?: string;
  department?: string;
  website?: string;
  tags: import('./lead-tag.model').LeadTagModel[];
}
```

- [ ] **Step 2: Build to verify no TS errors**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/workflow.model.ts
git commit -m "feat: add enrichment fields to AcquiredLeadResponseDto TypeScript interface"
```

---

### Task 4: Add shared chip and score-bar SCSS

These classes are used in all 4 Lead Center screens and belong in the global stylesheet.

**Files:**
- Modify: `frontend/eliteleads-ui/src/styles.scss`

- [ ] **Step 1: Append the following block to the end of styles.scss**

```scss
// ── Lead Center shared: chips + score bars + row avatars ──────────────────

.chip {
  display: inline-flex;
  align-items: center;
  border-radius: 5px;
  padding: 2px 8px;
  font-size: 0.72rem;
  font-weight: 700;
  line-height: 1.4;
}

.chip-hot   { background: #fef3c7; color: #d97706; }
.chip-warm  { background: #fce7f3; color: #be185d; }
.chip-cold  { background: #eff6ff; color: #3b82f6; }
.chip-stage { background: #eef2ff; color: #6366f1; }

.score-bar-mini {
  flex: 1;
  height: 3px;
  background: var(--surface-ground);
  border-radius: 2px;
  overflow: hidden;

  .score-fill-mini {
    height: 100%;
    background: #6366f1;
    border-radius: 2px;
  }
}

.row-avatar {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.7rem;
  font-weight: 800;
  color: #fff;
  flex-shrink: 0;
}
```

- [ ] **Step 2: Build to verify**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/styles.scss
git commit -m "feat: add shared chip, score-bar, row-avatar styles to global stylesheet"
```

---

### Task 5: Kanban — TypeScript additions

Add collapse state, computed totals, utility method imports, and new action methods.

**Files:**
- Modify: `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.ts`

- [ ] **Step 1: Add imports at the top of pipeline-kanban.component.ts**

After the existing imports, add:
```typescript
import { RouterLink } from '@angular/router';
import { CurrencyPipe } from '@angular/common';
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';
```

- [ ] **Step 2: Add RouterLink and CurrencyPipe to the @Component imports array**

The `imports` array currently ends with CDK drag-drop modules. Add:
```typescript
imports: [
  // ... existing imports ...
  RouterLink,
  CurrencyPipe,
],
```

- [ ] **Step 3: Add class properties and methods**

Add the following to the class body (after the existing properties):

```typescript
collapsed: boolean[] = [];

getAvatarGradient = getAvatarGradient;
getInitials = getInitials;

get totalLeads(): number {
  return this.columns.reduce((sum, c) => sum + c.leads.length, 0);
}

get totalValue(): number {
  return this.columns.reduce((sum, c) => sum + this.getTotalValue(c), 0);
}

getTotalValue(col: KanbanColumn): number {
  return col.leads.reduce((sum, l) => sum + (l.estimatedValue ?? 0), 0);
}

getProgressPercent(col: KanbanColumn): number {
  return Math.min(col.leads.length / 10, 1) * 100;
}

toggleCollapse(index: number): void {
  this.collapsed[index] = !this.collapsed[index];
}
```

- [ ] **Step 4: Initialize collapsed array in buildColumns()**

Find the `buildColumns()` method. After `this.columns = ...` is assigned, add:

```typescript
this.collapsed = this.columns.map(() => false);
```

- [ ] **Step 5: Build to verify**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors

- [ ] **Step 6: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.ts
git commit -m "feat: add collapse state, computed totals, avatar utilities to KanbanComponent"
```

---

### Task 6: Kanban — HTML rewrite

**Files:**
- Modify: `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.html`

- [ ] **Step 1: Replace the entire HTML file with the following**

```html
<p-toast />

<div class="page-wrapper">
  <div class="app-card">

    <!-- Board header -->
    <div class="app-card-header board-header">
      <div>
        <div class="app-card-title"><span class="title">Pipeline</span></div>
        @if (!loading) {
          <div class="board-meta">
            {{ columns.length }} stages &middot; {{ totalLeads }} leads &middot;
            {{ totalValue | currency:'USD':'symbol':'1.0-0' }} total
          </div>
        }
      </div>
      <div class="app-card-actions">
        <p-button label="Add Lead" icon="pi pi-plus" [routerLink]="['/leads/inbox']" />
      </div>
    </div>

    <div class="app-card-body--flush">

      @if (loading) {
        <div class="kanban-loading">
          @for (i of [1, 2, 3, 4]; track i) {
            <p-skeleton width="295px" height="400px" borderRadius="12px" />
          }
        </div>
      } @else {
        <div class="kanban-board" cdkDropListGroup>
          @for (col of columns; track col.stageId ?? -1; let i = $index) {

            @if (collapsed[i]) {
              <!-- Collapsed column -->
              <div class="kanban-column kanban-column--collapsed" (click)="toggleCollapse(i)">
                <div class="collapsed-bar" [style.background]="col.color"></div>
                <div class="collapsed-content">
                  <span class="collapsed-label">{{ col.stageName }}</span>
                  <span class="collapsed-count">{{ col.leads.length }}</span>
                </div>
              </div>
            } @else {
              <!-- Expanded column -->
              <div class="kanban-column" [style.borderTopColor]="col.color">

                <!-- Column header -->
                <div class="column-header">
                  <div class="column-header-left">
                    <span class="column-name">{{ col.stageName }}</span>
                    <span class="column-count">{{ col.leads.length }}</span>
                  </div>
                  <div class="column-header-right">
                    <span class="column-value">{{ getTotalValue(col) | currency:'USD':'symbol':'1.0-0' }}</span>
                    <button class="collapse-btn" (click)="toggleCollapse(i); $event.stopPropagation()" title="Collapse">−</button>
                  </div>
                </div>

                <!-- Progress bar -->
                <div class="column-progress">
                  <div class="progress-fill" [style.width.%]="getProgressPercent(col)" [style.background]="col.color"></div>
                </div>

                <!-- Drop zone -->
                <div
                  class="column-drop-zone"
                  [id]="'column-' + i"
                  cdkDropList
                  [cdkDropListData]="col.leads"
                  [cdkDropListConnectedTo]="connectedLists"
                  [cdkDropListDisabled]="moving"
                  (cdkDropListDropped)="onDrop($event, col)"
                >
                  @for (lead of col.leads; track lead.acquisitionId) {
                    <div class="lead-card" cdkDrag (click)="openLead(lead)">
                      <div class="card-drag-handle" cdkDragHandle><i class="pi pi-bars"></i></div>
                      <div class="card-body">

                        <!-- Top row: avatar + name + hover actions -->
                        <div class="card-top-row">
                          <div class="card-avatar"
                            [style.background]="getAvatarGradient((lead.firstName ?? '') + (lead.lastName ?? ''))">
                            {{ getInitials(lead.firstName, lead.lastName) }}
                          </div>
                          <div class="card-name-block">
                            <div class="card-name">{{ lead.firstName }} {{ lead.lastName }}</div>
                            @if (lead.title) {
                              <div class="card-subtitle">{{ lead.title }}</div>
                            }
                          </div>
                          <div class="card-hover-actions">
                            <a [href]="'tel:' + lead.phone" class="hover-btn" title="Call"
                               (click)="$event.stopPropagation()">
                              <i class="pi pi-phone"></i>
                            </a>
                            <a [href]="'mailto:' + lead.email" class="hover-btn" title="Email"
                               (click)="$event.stopPropagation()">
                              <i class="pi pi-envelope"></i>
                            </a>
                            <button class="hover-btn" title="Open Lead"
                                    (click)="openLead(lead); $event.stopPropagation()">
                              <i class="pi pi-arrow-up-right"></i>
                            </button>
                          </div>
                        </div>

                        <!-- Company row -->
                        @if (lead.companyName) {
                          <div class="card-company">
                            <i class="pi pi-building"></i> {{ lead.companyName }}
                          </div>
                        }

                        <!-- Score + rating row -->
                        <div class="card-score-row">
                          <div class="score-bar-mini">
                            <div class="score-fill-mini" [style.width.%]="lead.leadScore ?? 0"></div>
                          </div>
                          <span class="score-num">{{ lead.leadScore ?? 0 }}</span>
                          <span [class]="'chip chip-' + (lead.leadRating ?? 'Cold').toLowerCase()">
                            {{ (lead.leadRating ?? 'Cold').toUpperCase() }}
                          </span>
                        </div>

                        <!-- Footer divider + owner + date -->
                        <div class="card-footer-divider"></div>
                        <div class="card-footer">
                          <div class="owner-pill">
                            <div class="owner-avatar-xs"
                              [style.background]="getAvatarGradient(lead.ownerName ?? '')">
                              {{ (lead.ownerName ?? '?')[0].toUpperCase() }}
                            </div>
                            <span class="owner-name">{{ lead.ownerName || '—' }}</span>
                          </div>
                          <span class="card-date">{{ lead.acquiredAt | date:'MMM d' }}</span>
                        </div>

                      </div>
                    </div>
                  }

                  @if (col.leads.length === 0) {
                    <div class="empty-column">Drop leads here</div>
                  }
                </div>

                <!-- Add lead button -->
                <a class="add-lead-btn" [routerLink]="['/leads/inbox']">
                  + Add lead to {{ col.stageName }}
                </a>

              </div>
            }

          }
        </div>
      }

    </div>
  </div>
</div>
```

- [ ] **Step 2: Build to verify no template errors**

```
ng build --configuration development 2>&1 | tail -10
```
Expected: 0 errors. If you see "Property 'X' does not exist on type 'AcquiredLeadResponseDto'", check that Task 3 (model update) is complete.

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.html
git commit -m "feat: rewrite Kanban HTML — board header, rich cards, hover actions, collapse"
```

---

### Task 7: Kanban — SCSS rewrite

**Files:**
- Modify: `features/lead-center/components/pipeline-kanban/pipeline-kanban.component.scss`

- [ ] **Step 1: Replace the entire SCSS file with the following**

```scss
.board-header {
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--el-content-border);
}

.board-meta {
  font-size: 0.78rem;
  color: var(--text-color-secondary);
  margin-top: 0.2rem;
}

.kanban-loading {
  display: flex;
  gap: 0.875rem;
  padding: 1rem;
  overflow-x: auto;
}

.kanban-board {
  display: flex;
  gap: 0.875rem;
  overflow-x: auto;
  align-items: flex-start;
  min-height: calc(100vh - 200px);
  padding: 1rem;
}

// ── Columns ────────────────────────────────────────────────────────────────

.kanban-column {
  width: 295px;
  flex-shrink: 0;
  border-radius: 10px;
  background: var(--surface-card);
  border-top: 3px solid transparent;
  box-shadow: 0 1px 3px rgba(0,0,0,0.07);
  display: flex;
  flex-direction: column;
}

.kanban-column--collapsed {
  width: 44px;
  cursor: pointer;
  display: flex;
  flex-direction: column;
  align-items: center;
  border-radius: 10px;
  background: var(--surface-card);
  box-shadow: 0 1px 3px rgba(0,0,0,0.07);
  overflow: hidden;
  transition: opacity 0.15s;

  &:hover { opacity: 0.85; }

  .collapsed-bar {
    width: 100%;
    height: 4px;
    flex-shrink: 0;
  }

  .collapsed-content {
    writing-mode: vertical-rl;
    text-orientation: mixed;
    transform: rotate(180deg);
    display: flex;
    align-items: center;
    gap: 0.5rem;
    padding: 0.75rem 0;
    flex: 1;
  }

  .collapsed-label {
    font-size: 0.78rem;
    font-weight: 700;
    color: var(--text-color);
  }

  .collapsed-count {
    background: var(--surface-ground);
    border-radius: 99px;
    padding: 0.1rem 0.4rem;
    font-size: 0.68rem;
    font-weight: 700;
    color: var(--text-color-secondary);
  }
}

.column-header {
  padding: 0.75rem 0.875rem 0.5rem;
  background: var(--surface-card);
  display: flex;
  align-items: center;
  justify-content: space-between;

  .column-header-left {
    display: flex;
    align-items: center;
    gap: 0.4rem;
  }

  .column-name {
    font-weight: 700;
    font-size: 0.82rem;
    color: var(--text-color);
  }

  .column-count {
    background: var(--surface-ground);
    border-radius: 99px;
    padding: 0.1rem 0.5rem;
    font-size: 0.72rem;
    font-weight: 700;
    color: var(--text-color-secondary);
  }

  .column-header-right {
    display: flex;
    align-items: center;
    gap: 0.4rem;
  }

  .column-value {
    font-size: 0.72rem;
    color: var(--text-color-secondary);
  }

  .collapse-btn {
    width: 22px;
    height: 22px;
    border-radius: 5px;
    border: 1px solid var(--el-content-border);
    background: transparent;
    color: var(--text-color-secondary);
    cursor: pointer;
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 1rem;
    line-height: 1;
    padding: 0;

    &:hover {
      background: var(--surface-ground);
      color: var(--text-color);
    }
  }
}

.column-progress {
  height: 2px;
  background: var(--surface-ground);

  .progress-fill {
    height: 100%;
    transition: width 0.4s ease;
  }
}

.column-drop-zone {
  flex: 1;
  min-height: 80px;
  padding: 0.6rem;
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  background: var(--surface-ground);
}

.add-lead-btn {
  display: block;
  text-align: center;
  padding: 0.55rem;
  font-size: 0.75rem;
  font-weight: 600;
  color: #6366f1;
  background: transparent;
  border: none;
  border-top: 1px dashed #c7d2fe;
  cursor: pointer;
  text-decoration: none;
  transition: background 0.15s;

  &:hover { background: #eef2ff; }
}

// ── Lead cards ─────────────────────────────────────────────────────────────

.lead-card {
  border-radius: 10px;
  border: 1px solid var(--el-content-border);
  background: var(--surface-card);
  display: flex;
  align-items: flex-start;
  gap: 0.4rem;
  padding: 0.65rem 0.65rem 0.65rem 0.5rem;
  cursor: pointer;
  transition: box-shadow 0.15s, transform 0.15s;
  position: relative;

  &:hover {
    box-shadow: 0 4px 12px rgba(0,0,0,0.1);
    transform: translateY(-1px);

    .card-hover-actions { opacity: 1; }
  }

  &.cdk-drag-placeholder {
    opacity: 0.3;
    border: 2px dashed #6366f1;
  }

  &.cdk-drag-animating {
    transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
  }
}

.card-drag-handle {
  cursor: grab;
  color: var(--text-color-secondary);
  padding-top: 4px;
  font-size: 0.72rem;
  flex-shrink: 0;

  &:active { cursor: grabbing; }
}

.card-body {
  flex: 1;
  min-width: 0;
}

.card-top-row {
  display: flex;
  align-items: flex-start;
  gap: 0.4rem;
}

.card-avatar {
  width: 28px;
  height: 28px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.62rem;
  font-weight: 800;
  color: #fff;
  flex-shrink: 0;
}

.card-name-block {
  flex: 1;
  min-width: 0;
}

.card-name {
  font-weight: 700;
  font-size: 0.85rem;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  color: var(--text-color);
}

.card-subtitle {
  font-size: 0.72rem;
  color: var(--text-color-secondary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  margin-top: 1px;
}

.card-hover-actions {
  display: flex;
  gap: 3px;
  opacity: 0;
  transition: opacity 0.15s;
  flex-shrink: 0;
}

.hover-btn {
  width: 22px;
  height: 22px;
  border-radius: 5px;
  border: none;
  background: var(--surface-ground);
  color: var(--text-color-secondary);
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.62rem;
  text-decoration: none;
  padding: 0;
  transition: background 0.15s, color 0.15s;

  &:hover {
    background: #6366f1;
    color: #fff;
  }
}

.card-company {
  font-size: 0.72rem;
  color: var(--text-color-secondary);
  margin-top: 0.3rem;
  display: flex;
  align-items: center;
  gap: 4px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;

  i { font-size: 0.65rem; }
}

.card-score-row {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  margin-top: 0.4rem;
}

.score-num {
  font-size: 0.72rem;
  font-weight: 700;
  color: #6366f1;
  flex-shrink: 0;
}

.card-footer-divider {
  height: 1px;
  background: var(--surface-ground);
  margin: 0.4rem 0;
}

.card-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.owner-pill {
  display: flex;
  align-items: center;
  gap: 0.3rem;
  min-width: 0;
  flex: 1;
}

.owner-avatar-xs {
  width: 16px;
  height: 16px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.48rem;
  font-weight: 800;
  color: #fff;
  flex-shrink: 0;
}

.owner-name {
  font-size: 0.72rem;
  color: var(--text-color-secondary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  max-width: 90px;
}

.card-date {
  font-size: 0.68rem;
  color: var(--text-color-secondary);
  flex-shrink: 0;
  margin-left: 0.3rem;
}

.empty-column {
  text-align: center;
  padding: 1.5rem 0.5rem;
  color: var(--text-color-secondary);
  font-size: 0.82rem;
  border: 2px dashed var(--el-content-border);
  border-radius: 8px;
}

.cdk-drop-list-dragging .lead-card:not(.cdk-drag-placeholder) {
  transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
}
```

- [ ] **Step 2: Build to verify**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/pipeline-kanban/pipeline-kanban.component.scss
git commit -m "feat: rewrite Kanban SCSS — rich cards, hover actions, collapse, progress bar"
```

---

### Task 8: Lead Detail — TypeScript additions

**Files:**
- Modify: `features/lead-center/components/lead-detail/lead-detail.component.ts`

- [ ] **Step 1: Add imports**

At the top of `lead-detail.component.ts`, add:
```typescript
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';
```

Remove `PanelModule` from the `imports` array in `@Component` since the Overview tab p-panels are being replaced:
```typescript
// Remove this from imports:
// PanelModule,
```

- [ ] **Step 2: Add class properties and methods**

Add the following to the class body after the existing properties:

```typescript
activeTab: number | string = 0;

getAvatarGradient = getAvatarGradient;
getInitials = getInitials;

switchToActivityTab(): void {
  this.activeTab = 2;
  if (!this.activitiesLoaded && !this.loadingActivities) {
    this.loadActivities();
  }
}

editLead(): void {
  this.activeTab = 1;
}

openReassignDialog(): void {
  this.activeTab = 1;
}

confirmArchive(): void {
  this.confirmationService.confirm({
    message: `Archive ${this.lead?.firstName} ${this.lead?.lastName}? This will move them to the Lost stage.`,
    header: 'Confirm Archive',
    icon: 'pi pi-exclamation-triangle',
    acceptLabel: 'Archive',
    rejectLabel: 'Cancel',
    accept: () => {
      const lostStage = this.stages.find(s => s.isLost);
      if (!lostStage || !this.lead) return;
      this.workflowService.moveToStage(this.acquisitionId, lostStage.stageId)
        .pipe(takeUntil(this.destroy$))
        .subscribe({
          next: (res) => {
            if (res.success) {
              this.messageService.add({ severity: 'info', summary: 'Archived', detail: 'Lead moved to Lost stage' });
              this.goBack();
            }
          }
        });
    }
  });
}
```

- [ ] **Step 3: Update onTabChange to use activeTab**

The current `onTabChange` method already exists. Also update `ngOnInit` to load activities immediately (so the Recent Activity preview on the Overview tab has data):

In `ngOnInit()`, after `this.loadLead(); this.loadStages(); this.loadUsers();`, add:
```typescript
this.loadActivities();
```

Set `activitiesLoaded = false` in the default property (it already defaults to false, no change needed).

- [ ] **Step 4: Build to verify**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts
git commit -m "feat: add sidebar utilities, activeTab binding, activity preload to LeadDetailComponent"
```

---

### Task 9: Lead Detail — HTML rewrite

**Files:**
- Modify: `features/lead-center/components/lead-detail/lead-detail.component.html`

- [ ] **Step 1: Replace the entire HTML file**

The two-column shell wraps `lead-sidebar` (256px) + `lead-main` (flex:1). The existing Pipeline & Tasks and Activity Log tabs are preserved verbatim. The Overview tab is restructured with flat info sections replacing collapsible p-panels.

```html
<p-toast />
<p-confirmDialog />

@if (loadingLead) {
  <div class="lead-detail-loading">
    <p-skeleton width="100%" height="3rem" styleClass="mb-3" />
    <p-skeleton width="100%" height="12rem" />
  </div>
}

@if (!loadingLead && lead) {
  <div class="page-wrapper">
    <div class="app-card lead-detail-shell">

      <!-- ── LEFT SIDEBAR ── -->
      <div class="lead-sidebar">

        <!-- Back link -->
        <button class="back-link" (click)="goBack()">
          <i class="pi pi-arrow-left"></i> Pipeline
        </button>

        <!-- Identity -->
        <div class="sidebar-identity">
          <div class="sidebar-avatar"
            [style.background]="getAvatarGradient((lead.firstName ?? '') + (lead.lastName ?? ''))">
            {{ getInitials(lead.firstName, lead.lastName) }}
          </div>
          <div class="sidebar-name">{{ lead.firstName }} {{ lead.lastName }}</div>
          @if (lead.title) { <div class="sidebar-title">{{ lead.title }}</div> }
          @if (lead.companyName) { <div class="sidebar-company">{{ lead.companyName }}</div> }
          <div class="sidebar-contact-btns">
            <a [href]="'tel:' + lead.phone" class="sidebar-btn sidebar-btn--primary">
              <i class="pi pi-phone"></i> Call
            </a>
            <a [href]="'mailto:' + lead.email" class="sidebar-btn">
              <i class="pi pi-envelope"></i> Email
            </a>
          </div>
        </div>

        <!-- Stats -->
        <div class="sidebar-stats">

          <div class="stat-row">
            <div class="stat-label">Lead Score</div>
            <div class="score-row">
              <div class="score-bar">
                <div class="score-fill" [style.width.%]="lead.leadScore ?? 0"></div>
              </div>
              <span class="score-num-sidebar">{{ lead.leadScore ?? 0 }}</span>
            </div>
          </div>

          <div class="stat-row">
            <div class="stat-label">Rating</div>
            <span [class]="'chip chip-' + (lead.leadRating ?? 'Cold').toLowerCase()">
              {{ (lead.leadRating ?? 'Cold').toUpperCase() }}
            </span>
          </div>

          <div class="stat-row">
            <div class="stat-label">Stage</div>
            @if (lead.pipelineStageName) {
              <span class="chip chip-stage">{{ lead.pipelineStageName }}</span>
            } @else {
              <span class="stat-value">Unassigned</span>
            }
          </div>

          <div class="stat-divider"></div>

          <div class="stat-row">
            <div class="stat-label">Owner</div>
            <div class="owner-row-sidebar">
              <div class="owner-avatar-sm"
                [style.background]="getAvatarGradient(lead.ownerName ?? '')">
                {{ (lead.ownerName ?? '?')[0].toUpperCase() }}
              </div>
              <span class="stat-value">{{ lead.ownerName || '—' }}</span>
            </div>
          </div>

          @if (lead.sourceName) {
            <div class="stat-row">
              <div class="stat-label">Source</div>
              <div class="stat-value">{{ lead.sourceName }}</div>
            </div>
          }

          <div class="stat-row">
            <div class="stat-label">Budget</div>
            <div class="stat-value">
              {{ lead.estimatedValue
                ? (lead.estimatedValue | currency:(lead.currency ?? 'USD'):'symbol':'1.0-0')
                : '—' }}
            </div>
          </div>

          <div class="stat-row">
            <div class="stat-label">Added</div>
            <div class="stat-value">{{ lead.acquiredAt | date:'mediumDate' }}</div>
          </div>

          <div class="stat-divider"></div>

          <div class="stat-row">
            <div class="stat-label">Status</div>
            @if (lead.pipelineStageName) {
              <span class="chip chip-stage">Active</span>
            } @else {
              <span class="stat-value">—</span>
            }
          </div>

        </div>
      </div>

      <!-- ── MAIN AREA ── -->
      <div class="lead-main">

        <!-- Main header bar -->
        <div class="lead-main-header">
          <div class="main-breadcrumb">
            Lead Center › Pipeline › <strong>{{ lead.firstName }} {{ lead.lastName }}</strong>
          </div>
          <div class="main-actions">
            <p-button label="Edit" icon="pi pi-pencil" [text]="true" severity="secondary" (onClick)="editLead()" />
            <p-button label="Reassign" icon="pi pi-users" [text]="true" severity="secondary" (onClick)="openReassignDialog()" />
            <p-button label="Archive" icon="pi pi-inbox" [text]="true" severity="danger" (onClick)="confirmArchive()" />
          </div>
        </div>

        <!-- Tabs -->
        <p-tabs [(value)]="activeTab" (valueChange)="onTabChange($event)">

          <!-- ── OVERVIEW TAB ── -->
          <p-tabpanel header="Overview" [value]="0">

            <!-- Contact Information -->
            <div class="info-section">
              <div class="info-section-title">Contact Information</div>
              <div class="info-grid">
                <div class="info-field">
                  <div class="info-label">Email</div>
                  @if (lead.email) {
                    <a [href]="'mailto:' + lead.email" class="info-value info-value--link">{{ lead.email }}</a>
                  } @else {
                    <div class="info-value">—</div>
                  }
                </div>
                <div class="info-field">
                  <div class="info-label">Phone</div>
                  <div class="info-value">{{ lead.phone || '—' }}</div>
                </div>
                <div class="info-field">
                  <div class="info-label">Mobile</div>
                  <div class="info-value">{{ lead.mobilePhone || '—' }}</div>
                </div>
                <div class="info-field">
                  <div class="info-label">LinkedIn</div>
                  @if (lead.linkedInUrl) {
                    <a [href]="lead.linkedInUrl" target="_blank" class="info-value info-value--link">
                      {{ lead.linkedInUrl }}
                    </a>
                  } @else {
                    <div class="info-value">—</div>
                  }
                </div>
                <div class="info-field">
                  <div class="info-label">City / State</div>
                  <div class="info-value">
                    {{ lead.city && lead.state ? lead.city + ', ' + lead.state : (lead.city || lead.state || '—') }}
                  </div>
                </div>
                <div class="info-field">
                  <div class="info-label">Country</div>
                  <div class="info-value">{{ lead.country || '—' }}</div>
                </div>
              </div>
            </div>

            <!-- Company -->
            <div class="info-section">
              <div class="info-section-title">Company</div>
              <div class="info-grid">
                <div class="info-field">
                  <div class="info-label">Company</div>
                  <div class="info-value">{{ lead.companyName || '—' }}</div>
                </div>
                <div class="info-field">
                  <div class="info-label">Industry</div>
                  <div class="info-value">{{ lead.industry || '—' }}</div>
                </div>
                <div class="info-field">
                  <div class="info-label">Department</div>
                  <div class="info-value">{{ lead.department || '—' }}</div>
                </div>
                <div class="info-field">
                  <div class="info-label">Website</div>
                  @if (lead.website) {
                    <a [href]="lead.website" target="_blank" class="info-value info-value--link">{{ lead.website }}</a>
                  } @else {
                    <div class="info-value">—</div>
                  }
                </div>
              </div>
            </div>

            <!-- Recent Activity preview -->
            <div class="info-section">
              <div class="info-section-title">Recent Activity</div>
              <div class="activity-preview-box">
                @if (loadingActivities) {
                  <p-skeleton width="100%" height="4rem" />
                } @else if (activities.length === 0) {
                  <div class="no-activity">No activity recorded yet.</div>
                } @else {
                  @for (activity of activities.slice(0, 3); track activity.activityId) {
                    <div class="activity-preview-item">
                      <div class="activity-dot"
                        [class.green]="activity.activityType === 'Assigned'"
                        [class.gray]="activity.activityType === 'Imported'"></div>
                      <div>
                        <div class="activity-text">
                          {{ activity.activityType }}
                          @if (activity.newValue) { → <strong>{{ activity.newValue }}</strong> }
                          @if (activity.userName) { by {{ activity.userName }} }
                        </div>
                        <div class="activity-time">{{ activity.createdAt | date:'short' }}</div>
                      </div>
                    </div>
                  }
                  @if (activities.length > 3) {
                    <button class="view-all-link" (click)="switchToActivityTab()">View all →</button>
                  }
                }
              </div>
            </div>

            <!-- Deal Info (editable) -->
            <div class="info-section">
              <div class="info-section-title">Deal Info</div>
              <div class="info-grid">
                <div class="info-field">
                  <div class="info-label">Estimated Value</div>
                  <input type="number" pInputText [(ngModel)]="dealForm.estimatedValue" class="w-full" />
                </div>
                <div class="info-field">
                  <div class="info-label">Currency</div>
                  <input type="text" pInputText [(ngModel)]="dealForm.currency" placeholder="USD" class="w-full" />
                </div>
                <div class="info-field">
                  <div class="info-label">Probability (%)</div>
                  <input type="number" pInputText [(ngModel)]="dealForm.probability" min="0" max="100" class="w-full" />
                </div>
                <div class="info-field">
                  <div class="info-label">Expected Close</div>
                  <p-datepicker [(ngModel)]="dealForm.expectedCloseDate" styleClass="w-full" dateFormat="mm/dd/yy" />
                </div>
                <div class="info-field">
                  <div class="info-label">Last Contacted</div>
                  <p-datepicker [(ngModel)]="dealForm.lastContactedAt" styleClass="w-full" dateFormat="mm/dd/yy" />
                </div>
                <div class="info-field">
                  <div class="info-label">Next Follow-up</div>
                  <p-datepicker [(ngModel)]="dealForm.nextFollowUpAt" styleClass="w-full" dateFormat="mm/dd/yy" />
                </div>
              </div>
              <div class="mt-3">
                <p-button label="Save Deal Info" icon="pi pi-save" (onClick)="saveDealInfo()" [loading]="savingDeal" />
              </div>
            </div>

            <!-- Tags -->
            <div class="info-section">
              <div class="info-section-title">Tags</div>
              <div class="tags-row mb-2">
                @for (tag of lead.tags; track tag.tagId) {
                  <p-chip [label]="tag.name"
                    [style]="{ 'background-color': tag.color || '#6366f1', 'color': '#fff' }" />
                }
                @if (!lead.tags || lead.tags.length === 0) {
                  <span class="text-color-secondary">No tags assigned</span>
                }
              </div>
              <p-multiSelect
                [options]="allAgencyTags"
                [(ngModel)]="selectedTagIds"
                optionLabel="name"
                optionValue="tagId"
                placeholder="Select tags to assign"
                styleClass="w-full mb-2"
              />
              <p-button label="Save Tags" icon="pi pi-save" (onClick)="saveTags()" />
            </div>

          </p-tabpanel>

          <!-- ── PIPELINE & TASKS TAB (unchanged) ── -->
          <p-tabpanel header="Pipeline &amp; Tasks" [value]="1">
            <div class="stage-row">
              <label class="stage-label">Pipeline Stage</label>
              <p-select
                [(ngModel)]="selectedStageId"
                [options]="stageOptions"
                placeholder="Select stage"
                (onChange)="onStageChange()"
              />
            </div>
            <div class="tasks-header">
              <h3>Tasks</h3>
              <p-button label="Add Task" icon="pi pi-plus" size="small" (onClick)="openTaskDialog()" />
            </div>
            @if (loadingTasks) {
              <p-skeleton width="100%" height="8rem" />
            } @else {
              <p-table [value]="tasks" styleClass="p-datatable-sm p-datatable-striped">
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
                    <td><p-tag [value]="task.priority" [severity]="getTaskPrioritySeverity(task.priority)" /></td>
                    <td>{{ task.dueDate ? (task.dueDate | date:'shortDate') : '—' }}</td>
                    <td><p-tag [value]="task.status" [severity]="getTaskStatusSeverity(task.status)" /></td>
                    <td>{{ task.assignedToName || '—' }}</td>
                    <td>
                      @if (task.status !== 'Done') {
                        <p-button icon="pi pi-check" severity="success" [rounded]="true" [text]="true"
                          pTooltip="Complete" (onClick)="completeTask(task)" />
                      }
                      <p-button icon="pi pi-trash" severity="danger" [rounded]="true" [text]="true"
                        pTooltip="Delete" (onClick)="confirmDeleteTask(task)" />
                    </td>
                  </tr>
                </ng-template>
                <ng-template #emptymessage>
                  <tr><td colspan="6" class="text-center">No tasks yet. Add one above.</td></tr>
                </ng-template>
              </p-table>
            }
          </p-tabpanel>

          <!-- ── ACTIVITY LOG TAB (unchanged) ── -->
          <p-tabpanel header="Activity Log" [value]="2">
            @if (loadingActivities) {
              <p-skeleton width="100%" height="10rem" />
            } @else {
              <p-table [value]="activities" styleClass="p-datatable-sm p-datatable-striped">
                <ng-template #header>
                  <tr>
                    <th>Type</th><th>Change</th><th>Notes</th><th>User</th><th>Date</th>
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
                      } @else { — }
                    </td>
                    <td>{{ activity.notes || '—' }}</td>
                    <td>{{ activity.userName || '—' }}</td>
                    <td>{{ activity.createdAt | date:'short' }}</td>
                  </tr>
                </ng-template>
                <ng-template #emptymessage>
                  <tr><td colspan="5" class="text-center">No activity recorded yet.</td></tr>
                </ng-template>
              </p-table>
            }
          </p-tabpanel>

        </p-tabs>
      </div><!-- /lead-main -->

    </div><!-- /lead-detail-shell -->
  </div>
}

<!-- Create Task Dialog (unchanged) -->
<p-dialog header="Add Task" [(visible)]="showTaskDialog" [modal]="true" [style]="{ width: 'min(560px, 95vw)' }">
  @if (taskError) { <div class="task-error">{{ taskError }}</div> }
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

- [ ] **Step 2: Build to verify**

```
ng build --configuration development 2>&1 | tail -10
```
Expected: 0 errors. Common issues:
- `Property 'mobilePhone' does not exist` → Task 3 (model update) must be complete first
- `Property 'activeTab' does not exist` → Task 8 (TS additions) must be complete first

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.html
git commit -m "feat: rewrite Lead Detail HTML — two-column layout, sidebar, flat info grid"
```

---

### Task 10: Lead Detail — SCSS rewrite

**Files:**
- Modify: `features/lead-center/components/lead-detail/lead-detail.component.scss`

- [ ] **Step 1: Replace the entire SCSS file**

```scss
// ── Shell ──────────────────────────────────────────────────────────────────

.lead-detail-loading {
  padding: 1.5rem;
}

.lead-detail-shell {
  display: flex;
  overflow: hidden;
  min-height: 0;
}

// ── Sidebar ────────────────────────────────────────────────────────────────

.lead-sidebar {
  width: 256px;
  flex-shrink: 0;
  border-right: 1px solid var(--el-content-border);
  background: var(--surface-ground);
  display: flex;
  flex-direction: column;
  overflow-y: auto;
}

.back-link {
  display: flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.75rem 1rem 0;
  font-size: 0.75rem;
  color: var(--text-color-secondary);
  background: transparent;
  border: none;
  cursor: pointer;
  text-align: left;
  transition: color 0.15s;

  &:hover { color: #6366f1; }
}

.sidebar-identity {
  padding: 0.75rem 1rem 1rem;
  text-align: center;
  border-bottom: 1px solid var(--el-content-border);
}

.sidebar-avatar {
  width: 64px;
  height: 64px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 1.3rem;
  font-weight: 800;
  color: #fff;
  margin: 0 auto 0.75rem;
  box-shadow: 0 4px 12px rgba(99,102,241,0.3);
}

.sidebar-name {
  font-size: 1rem;
  font-weight: 700;
  color: var(--text-color);
  margin-bottom: 2px;
}

.sidebar-title {
  font-size: 0.78rem;
  color: var(--text-color-secondary);
  margin-bottom: 2px;
}

.sidebar-company {
  font-size: 0.75rem;
  color: var(--text-color-secondary);
  margin-bottom: 0.75rem;
}

.sidebar-contact-btns {
  display: flex;
  gap: 0.4rem;
}

.sidebar-btn {
  flex: 1;
  padding: 0.4rem 0.25rem;
  border-radius: 7px;
  border: 1px solid var(--el-content-border);
  background: var(--surface-card);
  font-size: 0.72rem;
  font-weight: 600;
  color: #6366f1;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 4px;
  text-decoration: none;
  transition: background 0.15s, border-color 0.15s;

  &:hover {
    background: #eef2ff;
    border-color: #c7d2fe;
  }

  &--primary {
    background: #6366f1;
    color: #fff;
    border-color: #6366f1;

    &:hover { background: #5254cc; }
  }
}

.sidebar-stats {
  padding: 0.875rem 1rem;
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
  flex: 1;
}

.stat-row {
  display: flex;
  flex-direction: column;
  gap: 3px;
}

.stat-label {
  font-size: 0.65rem;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.05em;
  color: var(--text-color-secondary);
}

.stat-value {
  font-size: 0.82rem;
  color: var(--text-color);
  font-weight: 500;
}

.score-row {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.score-bar {
  flex: 1;
  height: 6px;
  background: var(--surface-ground);
  border-radius: 3px;
  overflow: hidden;

  .score-fill {
    height: 100%;
    border-radius: 3px;
    background: linear-gradient(90deg, #6366f1, #8b5cf6);
    transition: width 0.3s ease;
  }
}

.score-num-sidebar {
  font-size: 0.8rem;
  font-weight: 700;
  color: #6366f1;
  flex-shrink: 0;
}

.stat-divider {
  height: 1px;
  background: var(--el-content-border);
  margin: 0.25rem 0;
}

.owner-row-sidebar {
  display: flex;
  align-items: center;
  gap: 0.4rem;
}

.owner-avatar-sm {
  width: 22px;
  height: 22px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.55rem;
  font-weight: 800;
  color: #fff;
  flex-shrink: 0;
}

// ── Main area ──────────────────────────────────────────────────────────────

.lead-main {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-width: 0;
  overflow-y: auto;
}

.lead-main-header {
  padding: 0.75rem 1.25rem;
  border-bottom: 1px solid var(--el-content-border);
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-shrink: 0;
}

.main-breadcrumb {
  font-size: 0.75rem;
  color: var(--text-color-secondary);

  strong { color: var(--text-color); }
}

.main-actions {
  display: flex;
  gap: 0.25rem;
}

// ── Info sections ──────────────────────────────────────────────────────────

.info-section {
  padding: 1.25rem;
  border-bottom: 1px solid var(--el-content-border);

  &:last-child { border-bottom: none; }
}

.info-section-title {
  font-size: 0.72rem;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: var(--text-color-secondary);
  margin-bottom: 0.75rem;
}

.info-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.75rem 1.5rem;
}

.info-field {}

.info-label {
  font-size: 0.68rem;
  color: var(--text-color-secondary);
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.04em;
  margin-bottom: 2px;
}

.info-value {
  font-size: 0.82rem;
  color: var(--text-color);

  &--link {
    color: #6366f1;
    text-decoration: none;
    cursor: pointer;

    &:hover { text-decoration: underline; }
  }
}

// ── Activity preview ───────────────────────────────────────────────────────

.activity-preview-box {
  border: 1px solid var(--el-content-border);
  border-radius: 10px;
  padding: 0.875rem 1rem;
  background: var(--surface-ground);
}

.activity-preview-item {
  display: flex;
  gap: 0.6rem;
  align-items: flex-start;
  margin-bottom: 0.65rem;

  &:last-child { margin-bottom: 0; }
}

.activity-dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  background: #6366f1;
  flex-shrink: 0;
  margin-top: 4px;

  &.green { background: #10b981; }
  &.gray  { background: var(--text-color-secondary); }
}

.activity-text {
  font-size: 0.78rem;
  color: var(--text-color-secondary);
  line-height: 1.4;
}

.activity-time {
  font-size: 0.68rem;
  color: var(--text-color-secondary);
  margin-top: 1px;
}

.no-activity {
  font-size: 0.82rem;
  color: var(--text-color-secondary);
}

.view-all-link {
  display: inline-block;
  margin-top: 0.5rem;
  font-size: 0.75rem;
  color: #6366f1;
  cursor: pointer;
  background: transparent;
  border: none;
  padding: 0;
  font-weight: 600;

  &:hover { text-decoration: underline; }
}

// ── Pipeline & Tasks tab ───────────────────────────────────────────────────

.stage-row {
  display: flex;
  align-items: center;
  gap: 1rem;
  margin: 1.25rem 1.25rem 1rem;

  .stage-label {
    font-weight: 600;
    white-space: nowrap;
  }
}

.tasks-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 1.25rem;
  margin-bottom: 0.75rem;

  h3 { margin: 0; }
}

// ── Activity log change display ────────────────────────────────────────────

.change-old   { color: var(--red-400); }
.change-new   { color: var(--green-500); font-weight: 500; }
.change-arrow { margin: 0 0.4rem; color: var(--text-color-secondary); }

// ── Task error + form ──────────────────────────────────────────────────────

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

// ── Tags ───────────────────────────────────────────────────────────────────

.tags-row {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  align-items: center;
  min-height: 2rem;
}
```

- [ ] **Step 2: Build to verify**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.scss
git commit -m "feat: rewrite Lead Detail SCSS — two-column layout, sidebar, info-grid"
```

---

### Task 11: Lead Inbox — table redesign

The Lead Inbox (`unassigned-leads.component`) uses the `Lead` model which already has `leadRating`, `leadScore`, `companyName`. No backend changes needed.

**Files:**
- Modify: `features/leads/components/unassigned-leads/unassigned-leads.component.ts`
- Modify: `features/leads/components/unassigned-leads/unassigned-leads.component.html`
- Modify: `features/leads/components/unassigned-leads/unassigned-leads.component.scss`

- [ ] **Step 1: Add avatar utility import to unassigned-leads.component.ts**

At the top of the file:
```typescript
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';
```

Add to class body:
```typescript
getAvatarGradient = getAvatarGradient;
getInitials = getInitials;
```

- [ ] **Step 2: Replace the HTML file**

The bulk bar moves into the card header right side. New columns: checkbox · Lead (avatar+name+title) · Company · Score · Rating · Source · Added · Assign To.

```html
<p-toast />

<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Lead Inbox</span>
        @if (totalRecords > 0) {
          <p-badge [value]="totalRecords.toString()" severity="warn" />
        }
        <span class="inbox-subtitle">Imported leads with no owner — assign to move them into the pipeline</span>
      </div>

      <!-- Bulk assign bar (visible only when rows selected) -->
      @if (selectedLeads.length > 0) {
        <div class="app-card-actions bulk-bar">
          <span class="bulk-count">{{ selectedLeads.length }} selected</span>
          <p-select
            [options]="ownerOptions"
            [(ngModel)]="bulkOwnerId"
            optionLabel="label"
            optionValue="value"
            placeholder="Assign to owner..."
            [showClear]="true"
            [style]="{ 'min-width': '180px' }"
          />
          <p-button
            label="Assign All"
            icon="pi pi-user-plus"
            [loading]="assigning"
            [disabled]="!bulkOwnerId"
            (onClick)="assignBulk()"
          />
          <p-button
            label="Clear"
            severity="secondary"
            [outlined]="true"
            (onClick)="selectedLeads = []; bulkOwnerId = null"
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
            <th>Lead</th>
            <th>Company</th>
            <th style="width: 9rem">Score</th>
            <th style="width: 6rem">Rating</th>
            <th>Source</th>
            <th style="width: 7rem">Added</th>
            <th style="width: 18rem">Assign To</th>
          </tr>
        </ng-template>

        <ng-template #body let-lead>
          <tr>
            <td><p-tableCheckbox [value]="lead" /></td>
            <td>
              <div class="lead-cell">
                <div class="row-avatar" [style.background]="getAvatarGradient(lead.firstName + lead.lastName)">
                  {{ getInitials(lead.firstName, lead.lastName) }}
                </div>
                <div class="lead-cell-info">
                  <a class="lead-name-link" (click)="openQuickView(lead.leadId)">
                    {{ lead.firstName }} {{ lead.lastName }}
                  </a>
                  @if (lead.title) {
                    <div class="lead-job-title">{{ lead.title }}</div>
                  }
                </div>
              </div>
            </td>
            <td class="cell-muted">{{ lead.companyName || '—' }}</td>
            <td>
              <div class="score-cell">
                <div class="score-bar-mini" style="width: 48px">
                  <div class="score-fill-mini" [style.width.%]="lead.leadScore ?? 0"></div>
                </div>
                <span class="score-cell-num">{{ lead.leadScore ?? 0 }}</span>
              </div>
            </td>
            <td>
              @if (lead.leadRating) {
                <span [class]="'chip chip-' + lead.leadRating.toLowerCase()">{{ lead.leadRating.toUpperCase() }}</span>
              } @else { — }
            </td>
            <td class="cell-muted">{{ lead.sourceName || '—' }}</td>
            <td class="cell-muted">{{ lead.createdAt | date:'shortDate' }}</td>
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
            <td colspan="8">
              <div class="empty-state">
                <i class="pi pi-check-circle empty-icon empty-icon--green"></i>
                <div class="empty-heading">Inbox is clear</div>
                <div class="empty-sub">All imported leads have been assigned to a team member.</div>
              </div>
            </td>
          </tr>
        </ng-template>
      </p-table>
    </div>
  </div>
</div>

<app-lead-quick-view [(visible)]="quickViewVisible" [leadId]="quickViewLeadId" />
```

- [ ] **Step 3: Update the SCSS file**

Add to the existing `unassigned-leads.component.scss` (append — do not remove existing rules):

```scss
.inbox-subtitle {
  font-size: 0.78rem;
  color: var(--text-color-secondary);
  margin-left: 0.5rem;
}

.bulk-bar {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-wrap: wrap;
}

.bulk-count {
  font-size: 0.82rem;
  font-weight: 700;
  color: #6366f1;
  white-space: nowrap;
}

.lead-cell {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}

.lead-cell-info {
  min-width: 0;
}

.lead-job-title {
  font-size: 0.72rem;
  color: var(--text-color-secondary);
  margin-top: 1px;
}

.cell-muted {
  font-size: 0.82rem;
  color: var(--text-color-secondary);
}

.score-cell {
  display: flex;
  align-items: center;
  gap: 0.4rem;
}

.score-cell-num {
  font-size: 0.72rem;
  font-weight: 700;
  color: #6366f1;
  flex-shrink: 0;
}

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 2.5rem 1rem;
  gap: 0.5rem;
}

.empty-icon {
  font-size: 2.5rem;
  color: var(--text-color-secondary);

  &--green { color: var(--p-green-500, #22c55e); }
}

.empty-heading {
  font-size: 1rem;
  font-weight: 700;
  color: var(--text-color);
}

.empty-sub {
  font-size: 0.82rem;
  color: var(--text-color-secondary);
}

.row-assign {
  display: flex;
  align-items: center;
  gap: 0.35rem;
}
```

- [ ] **Step 4: Build to verify**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/unassigned-leads.component.ts
git add frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/unassigned-leads.component.html
git add frontend/eliteleads-ui/src/app/features/leads/components/unassigned-leads/unassigned-leads.component.scss
git commit -m "feat: redesign Lead Inbox table — avatar+name cell, score/rating columns, bulk bar in header"
```

---

### Task 12: Unassigned Pool — table redesign

**Files:**
- Modify: `features/lead-center/components/unassigned-pool/unassigned-pool.component.ts`
- Modify: `features/lead-center/components/unassigned-pool/unassigned-pool.component.html`
- Modify: `features/lead-center/components/unassigned-pool/unassigned-pool.component.scss`

- [ ] **Step 1: Add avatar utility import to unassigned-pool.component.ts**

At the top of the file:
```typescript
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';
```

Add to class body:
```typescript
getAvatarGradient = getAvatarGradient;
getInitials = getInitials;
```

- [ ] **Step 2: Replace the HTML file**

New columns: Lead (avatar+name+title+company) · Owner (avatar pill) · Score · Rating · Acquired · Move to Stage.

```html
<p-toast />

<div class="page-wrapper">
  <div class="app-card">
    <div class="app-card-header">
      <div class="app-card-title">
        <span class="title">Unassigned Pool</span>
        @if (leads.length > 0) {
          <span class="chip chip-stage pool-badge">{{ leads.length }} pending</span>
        }
        <span class="pool-subtitle">Leads acquired but not yet placed into a pipeline stage</span>
      </div>
    </div>

    <div class="app-card-body--flush">
      @if (loading) {
        <p-skeleton width="100%" height="12rem" />
      } @else {
        <p-table [value]="leads" styleClass="p-datatable-sm p-datatable-striped">
          <ng-template #header>
            <tr>
              <th>Lead</th>
              <th style="width: 12rem">Owner</th>
              <th style="width: 9rem">Score</th>
              <th style="width: 6rem">Rating</th>
              <th style="width: 8rem">Acquired</th>
              <th style="width: 20rem">Move to Stage</th>
            </tr>
          </ng-template>

          <ng-template #body let-lead>
            <tr>
              <td>
                <div class="lead-cell">
                  <div class="row-avatar" [style.background]="getAvatarGradient((lead.firstName ?? '') + (lead.lastName ?? ''))">
                    {{ getInitials(lead.firstName, lead.lastName) }}
                  </div>
                  <div class="lead-cell-info">
                    <a class="lead-name-link" (click)="viewLead(lead)">
                      {{ lead.firstName }} {{ lead.lastName }}
                    </a>
                    <div class="lead-sub">
                      {{ [lead.title, lead.companyName].filter(Boolean).join(' · ') || '—' }}
                    </div>
                  </div>
                </div>
              </td>
              <td>
                <div class="owner-cell">
                  <div class="owner-dot" [style.background]="getAvatarGradient(lead.ownerName ?? '')">
                    {{ (lead.ownerName ?? '?')[0].toUpperCase() }}
                  </div>
                  <span class="cell-muted">{{ lead.ownerName || '—' }}</span>
                </div>
              </td>
              <td>
                <div class="score-cell">
                  <div class="score-bar-mini" style="width: 48px">
                    <div class="score-fill-mini" [style.width.%]="lead.leadScore ?? 0"></div>
                  </div>
                  <span class="score-cell-num">{{ lead.leadScore ?? 0 }}</span>
                </div>
              </td>
              <td>
                @if (lead.leadRating) {
                  <span [class]="'chip chip-' + lead.leadRating.toLowerCase()">{{ lead.leadRating.toUpperCase() }}</span>
                } @else { — }
              </td>
              <td class="cell-muted">{{ lead.acquiredAt | date:'shortDate' }}</td>
              <td>
                <div class="stage-assign-row">
                  <p-select
                    [(ngModel)]="selectedStages[lead.acquisitionId]"
                    [options]="stageOptions"
                    placeholder="Pick stage"
                    [style]="{ 'min-width': '140px' }"
                  />
                  <p-button
                    label="Move →"
                    severity="primary"
                    size="small"
                    [disabled]="!selectedStages[lead.acquisitionId]"
                    (onClick)="assignStage(lead)"
                  />
                </div>
              </td>
            </tr>
          </ng-template>

          <ng-template #emptymessage>
            <tr>
              <td colspan="6">
                <div class="empty-state">
                  <i class="pi pi-send empty-icon empty-icon--indigo"></i>
                  <div class="empty-heading">Pool is empty</div>
                  <div class="empty-sub">All acquired leads have been placed into a pipeline stage.</div>
                </div>
              </td>
            </tr>
          </ng-template>
        </p-table>
      }
    </div>
  </div>
</div>
```

- [ ] **Step 3: Update the SCSS file**

Add to `unassigned-pool.component.scss`:

```scss
.pool-badge {
  margin-left: 0.4rem;
}

.pool-subtitle {
  font-size: 0.78rem;
  color: var(--text-color-secondary);
  margin-left: 0.5rem;
}

.lead-cell {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}

.lead-cell-info {
  min-width: 0;
}

.lead-sub {
  font-size: 0.72rem;
  color: var(--text-color-secondary);
  margin-top: 1px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  max-width: 180px;
}

.owner-cell {
  display: flex;
  align-items: center;
  gap: 0.4rem;
}

.owner-dot {
  width: 18px;
  height: 18px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.5rem;
  font-weight: 800;
  color: #fff;
  flex-shrink: 0;
}

.cell-muted {
  font-size: 0.82rem;
  color: var(--text-color-secondary);
}

.score-cell {
  display: flex;
  align-items: center;
  gap: 0.4rem;
}

.score-cell-num {
  font-size: 0.72rem;
  font-weight: 700;
  color: #6366f1;
  flex-shrink: 0;
}

.stage-assign-row {
  display: flex;
  align-items: center;
  gap: 0.4rem;
}

.lead-name-link {
  font-size: 0.85rem;
  font-weight: 600;
  color: var(--text-color);
  cursor: pointer;
  transition: color 0.15s;

  &:hover { color: #6366f1; }
}

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 2.5rem 1rem;
  gap: 0.5rem;
}

.empty-icon {
  font-size: 2.5rem;
  color: var(--text-color-secondary);

  &--indigo { color: #6366f1; }
}

.empty-heading {
  font-size: 1rem;
  font-weight: 700;
  color: var(--text-color);
}

.empty-sub {
  font-size: 0.82rem;
  color: var(--text-color-secondary);
}
```

- [ ] **Step 4: Build final check**

```
ng build --configuration development 2>&1 | tail -5
```
Expected: 0 errors. If you see `lead.companyName does not exist on type AcquiredLeadResponseDto`, Task 3 (model update) must be complete.

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.ts
git add frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.html
git add frontend/eliteleads-ui/src/app/features/lead-center/components/unassigned-pool/unassigned-pool.component.scss
git commit -m "feat: redesign Unassigned Pool table — avatar+name cell, score/rating, move button"
```

---

## Visual verification checklist

After all 12 tasks are complete, start both the API and dev server and manually verify:

```bash
# Terminal 1: API
dotnet run --project EliteLeads.API

# Terminal 2: Angular
cd frontend/eliteleads-ui && ng serve
```

- [ ] Kanban board shows the meta line (N stages · M leads · $Xk total)
- [ ] Kanban cards show avatar initials with gradient background
- [ ] Kanban cards show score bar + HOT/WARM/COLD chip
- [ ] Kanban card hover reveals 3 icon buttons (call, email, open)
- [ ] Collapse button shrinks column to 44px vertical bar; click to expand
- [ ] "Add lead to [Stage]" dashed button navigates to `/leads/inbox`
- [ ] Lead Detail shows 256px sidebar with avatar, score bar, rating chip, stage chip
- [ ] Lead Detail Overview tab shows flat Contact Info and Company info grids (no p-panels)
- [ ] Lead Detail Recent Activity preview shows last 3 items; "View all →" switches to Activity Log tab
- [ ] Lead Inbox table shows avatar+name+title in Lead column, score bar, rating chip
- [ ] Lead Inbox bulk bar appears in card header when rows are selected
- [ ] Unassigned Pool shows avatar+name+subtitle, score bar, rating chip, Move → button
- [ ] HOT chip is amber, WARM is pink, COLD is blue — in both light and dark mode

---

## Notes

**Data for Kanban cards:** `leadRating`, `leadScore`, and `companyName` on Kanban cards come from the linked `Lead` record via the navigation added in Task 2. Leads that were acquired without a linked Lead record (e.g., manually entered into the pipeline) will show `leadScore: 0` and `leadRating: 'Cold'` because the fields default to null/0. This is expected behavior.

**`Source.Name` field:** The `Source` navigation on `LeadAcquisition` is a `Lookup` entity. Verify the `Lookup` entity has a `Name` property (it maps to `Lookups` table). If the property is named differently (e.g. `Value`), update `a.Source?.Name` in `MapToDto` accordingly.

**No DB migration needed:** The `Lead` navigation property added to `LeadAcquisition` uses the existing `LeadId` foreign key column — no new database columns are introduced.
