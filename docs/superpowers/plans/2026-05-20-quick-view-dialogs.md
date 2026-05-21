# Quick-View Overlay Dialogs — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add single-click overlay panels throughout the app so users can view lead info, team member details, campaign progress, and scheduled tasks without navigating away, and add inline quick-note creation on any lead.

**Architecture:** All components are pure Angular frontend. Use PrimeNG `Popover` (`p-popover`, the v18+ replacement for OverlayPanel) for compact info cards and PrimeNG `Drawer` (`p-drawer`) for richer side-panel views (lead detail, task list). Place reusable components in `shared/components/`. Wire into the leads table first; reuse elsewhere later.

**Tech Stack:** Angular 19, PrimeNG 18+, RxJS, existing `WorkflowService`, `LeadService`, `CampaignService`

---

## Components to Build

| Component | Trigger | Content | PrimeNG widget |
|---|---|---|---|
| `LeadQuickViewComponent` | Click lead name in any table | Name, email, phone, company, status, rating, score, quick-action buttons | `p-drawer` (side panel, 400px) |
| `MemberQuickViewComponent` | Click owner name in any table | Avatar initials, name, email, role, open lead count, active task count | `p-popover` (compact card) |
| `CampaignQuickViewComponent` | Click campaign name in campaign list | Status badge, lead count, task completion %, date range | `p-popover` (compact card) |
| `NoteQuickAddComponent` | "Add Note" action button on lead row | Text area + Save, shows last 3 notes | `p-drawer` (side panel, 400px) |
| `TaskQuickViewComponent` | Click task count badge on lead row | List of tasks: title, due date, priority badge, complete button | `p-drawer` (side panel, 400px) |

---

## File Map

| File | Action |
|---|---|
| `frontend/.../shared/components/lead-quick-view/lead-quick-view.component.{ts,html,scss}` | Create |
| `frontend/.../shared/components/member-quick-view/member-quick-view.component.{ts,html,scss}` | Create |
| `frontend/.../shared/components/campaign-quick-view/campaign-quick-view.component.{ts,html,scss}` | Create |
| `frontend/.../shared/components/note-quick-add/note-quick-add.component.{ts,html,scss}` | Create |
| `frontend/.../shared/components/task-quick-view/task-quick-view.component.{ts,html,scss}` | Create |
| `frontend/.../features/leads/components/lead-list/lead-list.component.html` | Modify — add click handlers and embed quick-view components |
| `frontend/.../features/leads/components/lead-list/lead-list.component.ts` | Modify — import quick-view components |
| `frontend/.../features/lead-center/components/campaign-list/campaign-list.component.html` | Modify — embed CampaignQuickViewComponent |
| `frontend/.../features/lead-center/components/campaign-list/campaign-list.component.ts` | Modify — import CampaignQuickViewComponent |

Base path: `frontend/eliteleads-ui/src/app/`

---

## Task 1: LeadQuickViewComponent (Drawer)

**Files:**
- Create: `shared/components/lead-quick-view/lead-quick-view.component.ts`
- Create: `shared/components/lead-quick-view/lead-quick-view.component.html`
- Create: `shared/components/lead-quick-view/lead-quick-view.component.scss`

- [ ] **Step 1: Create the component TS**

```typescript
// shared/components/lead-quick-view/lead-quick-view.component.ts
import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { DrawerModule } from 'primeng/drawer';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { DividerModule } from 'primeng/divider';
import { LeadService } from '../../../core/services/lead.service';
import { Lead } from '../../../core/models/lead.model';

@Component({
  selector: 'app-lead-quick-view',
  standalone: true,
  imports: [CommonModule, RouterModule, DrawerModule, ButtonModule, TagModule, SkeletonModule, DividerModule],
  templateUrl: './lead-quick-view.component.html',
  styleUrls: ['./lead-quick-view.component.scss']
})
export class LeadQuickViewComponent implements OnChanges {
  @Input() leadId: number | null = null;
  @Input() visible = false;
  @Output() visibleChange = new EventEmitter<boolean>();
  @Output() editRequested = new EventEmitter<number>();

  lead: Lead | null = null;
  loading = false;

  constructor(private leadService: LeadService) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['leadId'] && this.leadId && this.visible) {
      this.loadLead();
    }
    if (changes['visible'] && this.visible && this.leadId) {
      this.loadLead();
    }
  }

  private loadLead(): void {
    this.loading = true;
    this.lead = null;
    this.leadService.getById(this.leadId!).subscribe({
      next: (res) => { this.lead = res.data ?? null; this.loading = false; },
      error: ()  => { this.loading = false; }
    });
  }

  close(): void {
    this.visible = false;
    this.visibleChange.emit(false);
  }

  getStatusSeverity(status?: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status?.toLowerCase()) {
      case 'new': return 'info';
      case 'contacted': return 'warn';
      case 'qualified': return 'success';
      case 'lost': return 'danger';
      default: return 'secondary';
    }
  }

  getRatingSeverity(rating?: string): 'danger' | 'warn' | 'info' | 'secondary' {
    if (rating === 'Hot') return 'danger';
    if (rating === 'Warm') return 'warn';
    if (rating === 'Cold') return 'info';
    return 'secondary';
  }
}
```

> **Note:** This requires `LeadService.getById(id)` to exist. Check `core/services/lead.service.ts` — if only `search()` exists, add `getById(id: number): Observable<ApiResponse<Lead>>` that calls `GET /api/leads/{id}`.

- [ ] **Step 2: Create the HTML template**

```html
<!-- shared/components/lead-quick-view/lead-quick-view.component.html -->
<p-drawer
  [(visible)]="visible"
  (onHide)="close()"
  position="right"
  [style]="{ width: '420px' }"
  [modal]="true"
>
  <ng-template #header>
    <span class="font-semibold text-lg">Lead Details</span>
  </ng-template>

  @if (loading) {
    <div class="p-4 flex flex-column gap-3">
      <p-skeleton height="1.5rem" width="60%" />
      <p-skeleton height="1rem" width="80%" />
      <p-skeleton height="1rem" width="70%" />
      <p-skeleton height="1rem" width="50%" />
    </div>
  } @else if (lead) {
    <div class="quick-view-body">

      <!-- Header: name + status -->
      <div class="qv-header">
        <div class="qv-avatar">{{ (lead.firstName?.[0] ?? '') + (lead.lastName?.[0] ?? '') }}</div>
        <div class="qv-name-block">
          <h3 class="qv-name">{{ lead.firstName }} {{ lead.lastName }}</h3>
          <div class="qv-meta">{{ lead.title || '—' }}{{ lead.title && lead.companyName ? ' · ' : '' }}{{ lead.companyName || '' }}</div>
        </div>
      </div>

      <div class="qv-badges">
        @if (lead.statusName) {
          <p-tag [value]="lead.statusName" [severity]="getStatusSeverity(lead.statusName)" />
        }
        @if (lead.leadRating) {
          <p-tag [value]="lead.leadRating" [severity]="getRatingSeverity(lead.leadRating)" />
        }
        @if (lead.leadScore != null) {
          <p-tag [value]="'Score: ' + lead.leadScore" severity="secondary" />
        }
      </div>

      <p-divider />

      <!-- Contact info -->
      <div class="qv-section">
        <div class="qv-row">
          <i class="pi pi-envelope qv-icon"></i>
          <span>{{ lead.email || '—' }}</span>
        </div>
        <div class="qv-row">
          <i class="pi pi-phone qv-icon"></i>
          <span>{{ lead.phone || lead.mobilePhone || '—' }}</span>
        </div>
        <div class="qv-row">
          <i class="pi pi-map-marker qv-icon"></i>
          <span>{{ [lead.city, lead.country].filter(Boolean).join(', ') || '—' }}</span>
        </div>
        @if (lead.linkedInUrl) {
          <div class="qv-row">
            <i class="pi pi-linkedin qv-icon"></i>
            <a [href]="lead.linkedInUrl" target="_blank" rel="noopener">LinkedIn</a>
          </div>
        }
      </div>

      <p-divider />

      <!-- Owner + Source -->
      <div class="qv-section">
        <div class="qv-row">
          <i class="pi pi-user qv-icon"></i>
          <span>Owner: <strong>{{ lead.ownerName || '—' }}</strong></span>
        </div>
        <div class="qv-row">
          <i class="pi pi-tag qv-icon"></i>
          <span>Source: <strong>{{ lead.sourceName || '—' }}</strong></span>
        </div>
        <div class="qv-row">
          <i class="pi pi-calendar qv-icon"></i>
          <span>Added: {{ lead.createdAt | date:'mediumDate' }}</span>
        </div>
      </div>

      @if (lead.notes) {
        <p-divider />
        <div class="qv-section">
          <div class="qv-label">Notes</div>
          <p class="qv-notes">{{ lead.notes }}</p>
        </div>
      }

      <!-- Actions -->
      <div class="qv-actions">
        <p-button
          label="View Full Profile"
          icon="pi pi-external-link"
          [routerLink]="['/leads', lead.leadId]"
          styleClass="w-full"
          (onClick)="close()"
        />
        <p-button
          label="Edit Lead"
          icon="pi pi-pencil"
          severity="secondary"
          [outlined]="true"
          styleClass="w-full"
          (onClick)="editRequested.emit(lead.leadId); close()"
        />
      </div>
    </div>
  }
</p-drawer>
```

- [ ] **Step 3: Create minimal SCSS**

```scss
/* shared/components/lead-quick-view/lead-quick-view.component.scss */
.quick-view-body { padding: 1rem; display: flex; flex-direction: column; gap: 0.25rem; }
.qv-header { display: flex; align-items: center; gap: 1rem; margin-bottom: 0.75rem; }
.qv-avatar {
  width: 48px; height: 48px; border-radius: 50%;
  background: var(--p-primary-color); color: white;
  display: flex; align-items: center; justify-content: center;
  font-weight: 600; font-size: 1.1rem; flex-shrink: 0;
}
.qv-name { margin: 0; font-size: 1.05rem; font-weight: 600; }
.qv-meta { font-size: 0.85rem; color: var(--p-text-muted-color); margin-top: 2px; }
.qv-badges { display: flex; gap: 0.5rem; flex-wrap: wrap; margin-bottom: 0.5rem; }
.qv-section { display: flex; flex-direction: column; gap: 0.5rem; padding: 0.25rem 0; }
.qv-row { display: flex; align-items: center; gap: 0.5rem; font-size: 0.9rem; }
.qv-icon { color: var(--p-text-muted-color); width: 16px; }
.qv-label { font-size: 0.8rem; font-weight: 600; color: var(--p-text-muted-color); text-transform: uppercase; letter-spacing: 0.05em; margin-bottom: 0.25rem; }
.qv-notes { font-size: 0.9rem; line-height: 1.5; color: var(--p-text-color); margin: 0; }
.qv-actions { display: flex; flex-direction: column; gap: 0.5rem; margin-top: 1rem; }
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/components/lead-quick-view/
git commit -m "feat: add LeadQuickViewComponent drawer"
```

---

## Task 2: MemberQuickViewComponent (Popover)

**Files:**
- Create: `shared/components/member-quick-view/member-quick-view.component.{ts,html,scss}`

- [ ] **Step 1: Create component TS**

```typescript
// shared/components/member-quick-view/member-quick-view.component.ts
import { Component, Input, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PopoverModule } from 'primeng/popover';
import { Popover } from 'primeng/popover';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../environments/environment';

interface MemberSummary {
  id: number;
  fullName: string;
  email: string;
  roleName?: string;
  openLeadCount?: number;
  activeTaskCount?: number;
}

@Component({
  selector: 'app-member-quick-view',
  standalone: true,
  imports: [CommonModule, PopoverModule, ButtonModule, SkeletonModule],
  templateUrl: './member-quick-view.component.html',
  styleUrls: ['./member-quick-view.component.scss']
})
export class MemberQuickViewComponent {
  @ViewChild('op') overlayPanel!: Popover;

  member: MemberSummary | null = null;
  loading = false;

  constructor(private http: HttpClient) {}

  show(event: Event, userId: number): void {
    this.member = null;
    this.loading = true;
    this.overlayPanel.show(event);
    this.http.get<any>(`${environment.apiUrl}/users/${userId}`).subscribe({
      next: (res) => { this.member = res.data; this.loading = false; },
      error: ()  => { this.loading = false; }
    });
  }

  getInitials(name?: string): string {
    if (!name) return '?';
    return name.split(' ').map(p => p[0]).join('').toUpperCase().slice(0, 2);
  }
}
```

- [ ] **Step 2: Create HTML**

```html
<!-- shared/components/member-quick-view/member-quick-view.component.html -->
<p-popover #op>
  <div class="mq-card">
    @if (loading) {
      <p-skeleton shape="circle" size="40px" />
      <div style="flex:1">
        <p-skeleton height="1rem" width="120px" />
        <p-skeleton height="0.8rem" width="160px" styleClass="mt-2" />
      </div>
    } @else if (member) {
      <div class="mq-avatar">{{ getInitials(member.fullName) }}</div>
      <div class="mq-info">
        <div class="mq-name">{{ member.fullName }}</div>
        <div class="mq-email">{{ member.email }}</div>
        @if (member.roleName) { <div class="mq-role">{{ member.roleName }}</div> }
        <div class="mq-stats">
          <span><i class="pi pi-users"></i> {{ member.openLeadCount ?? '—' }} leads</span>
          <span><i class="pi pi-check-circle"></i> {{ member.activeTaskCount ?? '—' }} tasks</span>
        </div>
      </div>
    }
  </div>
</p-popover>
```

- [ ] **Step 3: Create SCSS**

```scss
/* shared/components/member-quick-view/member-quick-view.component.scss */
.mq-card { display: flex; align-items: flex-start; gap: 0.75rem; min-width: 220px; padding: 0.25rem; }
.mq-avatar {
  width: 40px; height: 40px; border-radius: 50%; flex-shrink: 0;
  background: var(--p-primary-color); color: white;
  display: flex; align-items: center; justify-content: center;
  font-weight: 600; font-size: 0.9rem;
}
.mq-name { font-weight: 600; font-size: 0.9rem; }
.mq-email { font-size: 0.8rem; color: var(--p-text-muted-color); }
.mq-role { font-size: 0.75rem; color: var(--p-primary-color); margin-top: 2px; }
.mq-stats { display: flex; gap: 0.75rem; margin-top: 0.5rem; font-size: 0.8rem; color: var(--p-text-muted-color);
  span { display: flex; align-items: center; gap: 0.25rem; }
}
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/components/member-quick-view/
git commit -m "feat: add MemberQuickViewComponent popover"
```

---

## Task 3: CampaignQuickViewComponent (Popover)

**Files:**
- Create: `shared/components/campaign-quick-view/campaign-quick-view.component.{ts,html,scss}`

- [ ] **Step 1: Create component TS**

```typescript
// shared/components/campaign-quick-view/campaign-quick-view.component.ts
import { Component, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PopoverModule } from 'primeng/popover';
import { Popover } from 'primeng/popover';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { ProgressBarModule } from 'primeng/progressbar';
import { CampaignService } from '../../../core/services/campaign.service';

@Component({
  selector: 'app-campaign-quick-view',
  standalone: true,
  imports: [CommonModule, PopoverModule, TagModule, SkeletonModule, ProgressBarModule],
  templateUrl: './campaign-quick-view.component.html',
  styleUrls: ['./campaign-quick-view.component.scss']
})
export class CampaignQuickViewComponent {
  @ViewChild('op') overlayPanel!: Popover;

  campaign: any = null;
  progress: any = null;
  loading = false;

  constructor(private campaignService: CampaignService) {}

  show(event: Event, campaignId: number): void {
    this.campaign = null; this.progress = null; this.loading = true;
    this.overlayPanel.show(event);
    this.campaignService.getById(campaignId).subscribe({
      next: (res) => {
        this.campaign = res.data;
        this.campaignService.getProgress(campaignId).subscribe({
          next: (pRes) => { this.progress = pRes.data; this.loading = false; },
          error: () => { this.loading = false; }
        });
      },
      error: () => { this.loading = false; }
    });
  }

  get taskPercent(): number {
    if (!this.progress?.totalTasks) return 0;
    return Math.round((this.progress.completedTasks / this.progress.totalTasks) * 100);
  }

  getStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'secondary' {
    if (status === 'Active') return 'success';
    if (status === 'Paused') return 'warn';
    if (status === 'Completed') return 'info';
    return 'secondary';
  }
}
```

- [ ] **Step 2: Create HTML**

```html
<!-- shared/components/campaign-quick-view/campaign-quick-view.component.html -->
<p-popover #op>
  <div class="cq-card">
    @if (loading) {
      <p-skeleton height="1rem" width="140px" />
      <p-skeleton height="0.8rem" width="100px" styleClass="mt-2" />
      <p-skeleton height="8px" width="100%" styleClass="mt-3" />
    } @else if (campaign) {
      <div class="cq-header">
        <span class="cq-name">{{ campaign.name }}</span>
        <p-tag [value]="campaign.status" [severity]="getStatusSeverity(campaign.status)" />
      </div>
      @if (campaign.description) {
        <p class="cq-desc">{{ campaign.description }}</p>
      }
      <div class="cq-stats">
        <div class="cq-stat"><span class="cq-val">{{ progress?.totalLeads ?? '—' }}</span><span class="cq-lbl">Leads</span></div>
        <div class="cq-stat"><span class="cq-val">{{ progress?.wonLeads ?? '—' }}</span><span class="cq-lbl">Won</span></div>
        <div class="cq-stat"><span class="cq-val">{{ progress?.totalTasks ?? '—' }}</span><span class="cq-lbl">Tasks</span></div>
      </div>
      @if (progress?.totalTasks) {
        <div class="cq-progress-label">Task completion {{ taskPercent }}%</div>
        <p-progressBar [value]="taskPercent" [showValue]="false" styleClass="cq-bar" />
      }
      @if (campaign.startDate || campaign.endDate) {
        <div class="cq-dates">
          {{ campaign.startDate | date:'mediumDate' }} – {{ campaign.endDate ? (campaign.endDate | date:'mediumDate') : 'ongoing' }}
        </div>
      }
    }
  </div>
</p-popover>
```

- [ ] **Step 3: Create SCSS**

```scss
/* shared/components/campaign-quick-view/campaign-quick-view.component.scss */
.cq-card { min-width: 260px; padding: 0.25rem; }
.cq-header { display: flex; align-items: center; justify-content: space-between; gap: 0.5rem; margin-bottom: 0.5rem; }
.cq-name { font-weight: 600; font-size: 0.95rem; }
.cq-desc { font-size: 0.82rem; color: var(--p-text-muted-color); margin: 0 0 0.75rem; line-height: 1.4; }
.cq-stats { display: flex; gap: 1.5rem; margin-bottom: 0.75rem; }
.cq-stat { display: flex; flex-direction: column; align-items: center; }
.cq-val { font-weight: 700; font-size: 1.1rem; }
.cq-lbl { font-size: 0.75rem; color: var(--p-text-muted-color); }
.cq-progress-label { font-size: 0.78rem; color: var(--p-text-muted-color); margin-bottom: 0.25rem; }
.cq-bar { height: 6px; }
.cq-dates { font-size: 0.78rem; color: var(--p-text-muted-color); margin-top: 0.5rem; }
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/components/campaign-quick-view/
git commit -m "feat: add CampaignQuickViewComponent popover"
```

---

## Task 4: NoteQuickAddComponent (Drawer)

**Files:**
- Create: `shared/components/note-quick-add/note-quick-add.component.{ts,html,scss}`

- [ ] **Step 1: Create component TS**

```typescript
// shared/components/note-quick-add/note-quick-add.component.ts
import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DrawerModule } from 'primeng/drawer';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { DividerModule } from 'primeng/divider';
import { LeadService } from '../../../core/services/lead.service';

@Component({
  selector: 'app-note-quick-add',
  standalone: true,
  imports: [CommonModule, FormsModule, DrawerModule, ButtonModule, TextareaModule, MessageModule, SkeletonModule, DividerModule],
  templateUrl: './note-quick-add.component.html',
  styleUrls: ['./note-quick-add.component.scss']
})
export class NoteQuickAddComponent implements OnChanges {
  @Input() leadId: number | null = null;
  @Input() leadName = '';
  @Input() visible = false;
  @Output() visibleChange = new EventEmitter<boolean>();
  @Output() noteSaved = new EventEmitter<void>();

  noteText = '';
  saving = false;
  errorMsg = '';
  currentNote = '';
  loading = false;

  constructor(private leadService: LeadService) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['visible'] && this.visible && this.leadId) {
      this.noteText = '';
      this.errorMsg = '';
      this.loadCurrentNote();
    }
  }

  private loadCurrentNote(): void {
    this.loading = true;
    this.leadService.getById(this.leadId!).subscribe({
      next: (res) => { this.currentNote = res.data?.notes ?? ''; this.loading = false; },
      error: () => { this.loading = false; }
    });
  }

  save(): void {
    if (!this.noteText.trim()) return;
    this.saving = true;
    this.errorMsg = '';
    // Append new note to existing notes (prepend with timestamp)
    const timestamp = new Date().toLocaleString('en-US', { dateStyle: 'short', timeStyle: 'short' });
    const combined = `[${timestamp}] ${this.noteText.trim()}${this.currentNote ? '\n\n' + this.currentNote : ''}`;
    this.leadService.updateNotes(this.leadId!, combined).subscribe({
      next: () => {
        this.saving = false;
        this.noteText = '';
        this.noteSaved.emit();
        this.close();
      },
      error: () => {
        this.saving = false;
        this.errorMsg = 'Failed to save note. Please try again.';
      }
    });
  }

  close(): void {
    this.visible = false;
    this.visibleChange.emit(false);
  }
}
```

> **Note:** `LeadService.updateNotes(leadId, notes)` — if this method doesn't exist, add it: it calls `PATCH /api/leads/{id}/notes` with body `{ notes }`. If the endpoint doesn't exist on the backend, add it to `LeadsController` as a PATCH that updates only the `Notes` field via `LeadService.UpdateNotesAsync`.

- [ ] **Step 2: Create HTML**

```html
<!-- shared/components/note-quick-add/note-quick-add.component.html -->
<p-drawer
  [(visible)]="visible"
  (onHide)="close()"
  position="right"
  [style]="{ width: '380px' }"
  [modal]="true"
>
  <ng-template #header>
    <span class="font-semibold">Add Note — {{ leadName }}</span>
  </ng-template>

  <div class="note-body">
    @if (errorMsg) {
      <p-message severity="error" [text]="errorMsg" styleClass="w-full mb-3" />
    }

    <div class="field">
      <label>New Note</label>
      <textarea
        pTextarea
        [(ngModel)]="noteText"
        [rows]="5"
        placeholder="Type your note here..."
        class="w-full"
      ></textarea>
    </div>

    <p-button
      label="Save Note"
      icon="pi pi-save"
      styleClass="w-full"
      [loading]="saving"
      [disabled]="!noteText.trim()"
      (onClick)="save()"
    />

    @if (currentNote) {
      <p-divider />
      <div class="existing-notes-label">Previous notes</div>
      <pre class="existing-notes">{{ currentNote }}</pre>
    } @else if (loading) {
      <p-skeleton height="4rem" styleClass="mt-3" />
    }
  </div>
</p-drawer>
```

- [ ] **Step 3: Create SCSS**

```scss
/* shared/components/note-quick-add/note-quick-add.component.scss */
.note-body { padding: 1rem; display: flex; flex-direction: column; gap: 0.75rem; }
.existing-notes-label { font-size: 0.78rem; font-weight: 600; color: var(--p-text-muted-color); text-transform: uppercase; letter-spacing: 0.05em; }
.existing-notes { font-size: 0.85rem; white-space: pre-wrap; line-height: 1.5; color: var(--p-text-color); background: var(--p-surface-100); padding: 0.75rem; border-radius: 6px; margin: 0; }
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/components/note-quick-add/
git commit -m "feat: add NoteQuickAddComponent drawer"
```

---

## Task 5: Wire Quick-View Components into Lead List Table

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.html`

- [ ] **Step 1: Add imports and state to lead-list.component.ts**

Add imports at the top:
```typescript
import { LeadQuickViewComponent } from '../../../../shared/components/lead-quick-view/lead-quick-view.component';
import { MemberQuickViewComponent } from '../../../../shared/components/member-quick-view/member-quick-view.component';
import { NoteQuickAddComponent } from '../../../../shared/components/note-quick-add/note-quick-add.component';
```

Add to the `imports` array of `@Component`:
```typescript
LeadQuickViewComponent, MemberQuickViewComponent, NoteQuickAddComponent
```

Add to the class body:
```typescript
// Quick-view state
quickViewLeadId: number | null = null;
quickViewLeadVisible = false;
memberPopoverUserId: number | null = null;
noteLeadId: number | null = null;
noteLeadName = '';
noteVisible = false;

openLeadQuickView(leadId: number): void {
  this.quickViewLeadId = leadId;
  this.quickViewLeadVisible = true;
}

openNotePanel(lead: Lead): void {
  this.noteLeadId = lead.leadId;
  this.noteLeadName = `${lead.firstName} ${lead.lastName}`;
  this.noteVisible = true;
}
```

- [ ] **Step 2: Update the table HTML**

Replace the `<td>` for Name and Owner columns, and add the quick-view components before the closing `</div>` of `page-wrapper`:

Name cell (make it a clickable link):
```html
<td>
  <a class="lead-name-link" (click)="openLeadQuickView(lead.leadId)">
    {{ lead.firstName }} {{ lead.lastName }}
  </a>
</td>
```

Owner cell (clickable to show member popover):
```html
<td>
  <a class="owner-link" (click)="memberQV.show($event, lead.ownerId)" *ngIf="lead.ownerId">
    {{ lead.ownerName || '—' }}
  </a>
  <span *ngIf="!lead.ownerId">—</span>
</td>
```

Actions cell — add a Note button alongside Delete:
```html
<td>
  <p-button icon="pi pi-comment" severity="info" [rounded]="true" [text]="true" (onClick)="openNotePanel(lead)" pTooltip="Add Note" />
  <p-button icon="pi pi-trash" severity="danger" [rounded]="true" [text]="true" (onClick)="confirmDelete(lead)" pTooltip="Delete Lead" />
</td>
```

After the closing `</div>` of the main card, add the components:
```html
<!-- Quick-view components -->
<app-lead-quick-view
  [(visible)]="quickViewLeadVisible"
  [leadId]="quickViewLeadId"
  (editRequested)="openCreateDialog()"
/>

<app-member-quick-view #memberQV />

<app-note-quick-add
  [(visible)]="noteVisible"
  [leadId]="noteLeadId"
  [leadName]="noteLeadName"
  (noteSaved)="loadLeads()"
/>
```

Add minimal CSS for the clickable links (in `lead-list.component.scss`):
```scss
.lead-name-link, .owner-link {
  color: var(--p-primary-color);
  cursor: pointer;
  text-decoration: none;
  &:hover { text-decoration: underline; }
}
```

- [ ] **Step 3: Verify TypeScript compiles**

```powershell
cd frontend/eliteleads-ui && npx tsc --noEmit 2>&1 | head -30
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/leads/components/lead-list/
git commit -m "feat: wire quick-view panels into leads table (lead detail, member, note)"
```

---

## Task 6: Wire CampaignQuickView into Campaign List

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/campaign-list.component.html`

- [ ] **Step 1: Import CampaignQuickViewComponent**

In `campaign-list.component.ts`, add:
```typescript
import { CampaignQuickViewComponent } from '../../../../shared/components/campaign-quick-view/campaign-quick-view.component';
```
Add `CampaignQuickViewComponent` to the `imports` array.

- [ ] **Step 2: Make campaign name clickable**

In the campaign table template, find the campaign name cell and replace the static text with:
```html
<td>
  <a class="campaign-name-link" (click)="campaignQV.show($event, campaign.campaignId)">
    {{ campaign.name }}
  </a>
</td>
```

Add after the table:
```html
<app-campaign-quick-view #campaignQV />
```

Add to component SCSS:
```scss
.campaign-name-link { color: var(--p-primary-color); cursor: pointer; &:hover { text-decoration: underline; } }
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/campaign-list/
git commit -m "feat: add campaign quick-view popover to campaign list"
```

---

## Task 7: Backend — Add updateNotes endpoint if missing

**Files:**
- Check: `EliteLeads.API/Controllers/LeadsController.cs`
- Check: `EliteLeads.Application/Interfaces/ILeadService.cs`
- Check: `EliteLeads.Application/Services/LeadService.cs`

- [ ] **Step 1: Check if PATCH /api/leads/{id}/notes exists**

Search for existing notes endpoint:
```powershell
grep -n "notes\|Notes\|PATCH" D:\Projects\EliteLeads\EliteLeads.API\Controllers\LeadsController.cs
```

If it doesn't exist, add to `LeadsController.cs`:
```csharp
[HttpPatch("{id:long}/notes")]
public async Task<IActionResult> UpdateNotes(long id, [FromBody] UpdateNotesDto dto)
{
    var userId = GetCurrentUserId();
    var result = await _leadService.UpdateNotesAsync(id, dto.Notes, userId);
    return result.Success ? Ok(result) : NotFound(result);
}
```

Add `UpdateNotesDto` to `LeadDto.cs`:
```csharp
public class UpdateNotesDto
{
    public string? Notes { get; set; }
}
```

Add to `ILeadService.cs`:
```csharp
Task<ApiResponse<bool>> UpdateNotesAsync(long leadId, string? notes, long requestingUserId);
```

Implement in `LeadService.cs`:
```csharp
public async Task<ApiResponse<bool>> UpdateNotesAsync(long leadId, string? notes, long requestingUserId)
{
    var agencyId = await _userService.GetAgencyIdAsync(requestingUserId);
    var lead = await _context.Leads
        .FirstOrDefaultAsync(l => l.LeadId == leadId && l.AgencyId == agencyId && l.IsDeleted != true);
    if (lead == null) return ApiResponse<bool>.Fail("Lead not found");
    lead.Notes = notes;
    lead.UpdatedAt = DateTime.UtcNow;
    await _context.SaveChangesAsync();
    return ApiResponse<bool>.Ok(true, "Notes updated");
}
```

- [ ] **Step 2: Build and verify**

```powershell
dotnet build EliteLeads.API
```
Expected: Build succeeded.

- [ ] **Step 3: Add updateNotes to Angular LeadService**

In `frontend/.../core/services/lead.service.ts`, add:
```typescript
updateNotes(leadId: number, notes: string): Observable<ApiResponse<boolean>> {
  return this.http.patch<ApiResponse<boolean>>(`${this.apiUrl}/${leadId}/notes`, { notes });
}
```

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.API/Controllers/LeadsController.cs EliteLeads.Application/DTOs/LeadDto.cs \
  EliteLeads.Application/Interfaces/ILeadService.cs EliteLeads.Application/Services/LeadService.cs \
  frontend/eliteleads-ui/src/app/core/services/lead.service.ts
git commit -m "feat: add PATCH /api/leads/{id}/notes endpoint and Angular service method"
```

---

## Task 8: Manual Verification

- [ ] **Start dev server and API**

```powershell
# Terminal 1
dotnet run --project EliteLeads.API

# Terminal 2
cd frontend/eliteleads-ui && ng serve
```

- [ ] **Verification checklist**

1. Open `/leads` → click a lead name → drawer slides in from right showing lead details
2. Drawer shows: avatar initials, name, title/company, status badge, rating badge, score
3. Drawer shows: email, phone, location, owner, source, created date
4. Click "View Full Profile" → navigates to lead detail page
5. Click owner name in table → member popover appears with name, email, role
6. Click "Add Note" (comment icon) → note drawer opens, type note, click Save → success, drawer closes
7. Reopen note drawer for same lead → previous note appears in "Previous notes" section
8. In `/leads/campaigns` → click campaign name → popover shows status, lead count, task %, date range
9. Test all popovers dismiss on click-outside
