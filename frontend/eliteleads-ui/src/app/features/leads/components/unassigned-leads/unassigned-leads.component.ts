import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';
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

  // Avatar helpers
  getAvatarGradient = getAvatarGradient;
  getInitials = getInitials;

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
