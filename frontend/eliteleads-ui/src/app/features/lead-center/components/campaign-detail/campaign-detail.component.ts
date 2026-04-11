import { Component, OnInit, OnDestroy } from '@angular/core';
import { DatePipe, Location } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { CampaignService } from '../../../../core/services/campaign.service';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { CampaignResponseDto, CampaignProgressDto } from '../../../../core/models/campaign.model';
import { AcquiredLeadResponseDto } from '../../../../core/models/workflow.model';

@Component({
  selector: 'app-campaign-detail',
  standalone: true,
  imports: [
    FormsModule, DatePipe,
    TabsModule, CardModule, TableModule, ButtonModule,
    TagModule, SelectModule, DialogModule, ToastModule, SkeletonModule, TooltipModule
  ],
  providers: [MessageService],
  templateUrl: './campaign-detail.component.html',
  styleUrl: './campaign-detail.component.scss'
})
export class CampaignDetailComponent implements OnInit, OnDestroy {
  campaign: CampaignResponseDto | null = null;
  progress: CampaignProgressDto | null = null;
  campaignLeads: AcquiredLeadResponseDto[] = [];
  availableLeads: AcquiredLeadResponseDto[] = [];

  loading = true;
  progressLoading = true;
  leadsLoading = false;
  leadsLoaded = false;
  addingLead = false;

  showAddLeadDialog = false;
  selectedLeadToAdd: AcquiredLeadResponseDto | null = null;

  readonly statusOptions = [
    { label: 'Draft', value: 'Draft' },
    { label: 'Active', value: 'Active' },
    { label: 'Paused', value: 'Paused' },
    { label: 'Completed', value: 'Completed' }
  ];

  private campaignId!: number;
  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private location: Location,
    private campaignService: CampaignService,
    private workflowService: WorkflowService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.campaignId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadCampaign();
    this.loadProgress();
  }

  loadCampaign(): void {
    this.loading = true;
    this.campaignService.getCampaign(this.campaignId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) this.campaign = res.data;
          else this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Campaign not found' });
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load campaign' });
          this.loading = false;
        }
      });
  }

  loadProgress(): void {
    this.progressLoading = true;
    this.campaignService.getProgress(this.campaignId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) this.progress = res.data;
          this.progressLoading = false;
        },
        error: () => {
          this.progressLoading = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load campaign progress' });
        }
      });
  }

  onTabChange(index: string | number | undefined): void {
    if (index == null) return;
    if (Number(index) === 1 && !this.leadsLoaded) {
      this.loadLeads();
    }
  }

  private loadLeads(onComplete?: () => void): void {
    this.leadsLoading = true;
    // Fetches up to 500 leads for client-side filtering. Sufficient for most agencies; revisit if scale requires server-side filtering.
    this.workflowService.getAcquiredLeads(1, 500)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            const all = res.data.items;
            this.campaignLeads = all.filter(l => l.campaignId === this.campaignId);
            this.availableLeads = all.filter(l => l.campaignId === undefined);
            this.leadsLoaded = true;
          }
          this.leadsLoading = false;
          onComplete?.();
        },
        error: () => {
          this.leadsLoading = false;
          this.leadsLoaded = true;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
          // Don't open dialog on error
        }
      });
  }

  onStatusChange(): void {
    if (!this.campaign) return;
    const previousStatus = this.campaign.status;
    this.campaignService.updateCampaign(this.campaignId, { status: this.campaign.status })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (!res.success) {
            this.campaign!.status = previousStatus;
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Update failed' });
          }
        },
        error: () => {
          this.campaign!.status = previousStatus;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed' });
        }
      });
  }

  openAddLeadDialog(): void {
    this.selectedLeadToAdd = null;
    if (this.leadsLoaded) {
      this.showAddLeadDialog = true;
    } else {
      this.loadLeads(() => {
        this.showAddLeadDialog = true;
      });
    }
  }

  confirmAddLead(): void {
    if (!this.selectedLeadToAdd) return;
    this.addingLead = true;
    const leadToAdd = this.selectedLeadToAdd;
    this.campaignService.addLead(this.campaignId, leadToAdd.acquisitionId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            this.campaignLeads = [...this.campaignLeads, { ...leadToAdd, campaignId: this.campaignId }];
            this.availableLeads = this.availableLeads.filter(l => l.acquisitionId !== leadToAdd.acquisitionId);
            this.showAddLeadDialog = false;
            this.loadProgress();
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Failed to add lead' });
          }
          this.addingLead = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to add lead' });
          this.addingLead = false;
        }
      });
  }

  removeLead(lead: AcquiredLeadResponseDto): void {
    this.campaignService.removeLead(this.campaignId, lead.acquisitionId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            this.campaignLeads = this.campaignLeads.filter(l => l.acquisitionId !== lead.acquisitionId);
            this.availableLeads = [...this.availableLeads, { ...lead, campaignId: undefined }];
            this.loadProgress();
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Failed to remove lead' });
          }
        },
        error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to remove lead' })
      });
  }

  viewLead(acquisitionId: number): void {
    this.router.navigate(['/leads/leads', acquisitionId]);
  }

  goBack(): void {
    this.location.back();
  }

  getStatusSeverity(status: string): 'success' | 'warn' | 'info' | 'secondary' {
    switch (status) {
      case 'Active': return 'success';
      case 'Paused': return 'warn';
      case 'Completed': return 'info';
      default: return 'secondary';
    }
  }

  getLeadFullName(lead: AcquiredLeadResponseDto): string {
    return [lead.firstName, lead.lastName].filter(Boolean).join(' ') || '(No name)';
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
