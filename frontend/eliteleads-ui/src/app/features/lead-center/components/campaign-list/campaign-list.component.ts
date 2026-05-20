import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService, ConfirmationService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { CampaignService } from '../../../../core/services/campaign.service';
import {
  CampaignResponseDto,
  CreateCampaignDto,
  UpdateCampaignDto
} from '../../../../core/models/campaign.model';
import { CampaignQuickViewComponent } from '../../../../shared/components/campaign-quick-view/campaign-quick-view.component';

@Component({
  selector: 'app-campaign-list',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    TableModule, ButtonModule, DialogModule, ConfirmDialogModule,
    InputTextModule, TextareaModule, DatePickerModule, SelectModule,
    TagModule, ToastModule, SkeletonModule, TooltipModule,
    CampaignQuickViewComponent
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './campaign-list.component.html',
  styleUrl: './campaign-list.component.scss'
})
export class CampaignListComponent implements OnInit, OnDestroy {
  campaigns: CampaignResponseDto[] = [];
  loading = true;
  totalRecords = 0;
  readonly pageSize = 20;

  showDialog = false;
  editing = false;
  saving = false;
  editingId: number | null = null;
  form: {
    name: string;
    description: string;
    startDate: Date | null;
    endDate: Date | null;
    status: CampaignResponseDto['status'];
  } = { name: '', description: '', startDate: null, endDate: null, status: 'Draft' };

  readonly statusOptions = [
    { label: 'Draft', value: 'Draft' },
    { label: 'Active', value: 'Active' },
    { label: 'Paused', value: 'Paused' },
    { label: 'Completed', value: 'Completed' }
  ];

  private destroy$ = new Subject<void>();

  constructor(
    private campaignService: CampaignService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadCampaigns(1);
  }

  loadCampaigns(page: number): void {
    this.loading = true;
    this.campaignService.getCampaigns(page, this.pageSize)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            this.campaigns = res.data.items;
            this.totalRecords = res.data.totalCount;
          }
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load campaigns' });
          this.loading = false;
        }
      });
  }

  onPageChange(event: any): void {
    const page = (event.first ?? 0) / (event.rows ?? this.pageSize) + 1;
    this.loadCampaigns(page);
  }

  openCreate(): void {
    this.editing = false;
    this.editingId = null;
    this.form = { name: '', description: '', startDate: null, endDate: null, status: 'Draft' };
    this.showDialog = true;
  }

  openEdit(campaign: CampaignResponseDto, event: Event): void {
    event.stopPropagation();
    this.editing = true;
    this.editingId = campaign.campaignId;
    this.form = {
      name: campaign.name,
      description: campaign.description ?? '',
      startDate: campaign.startDate ? new Date(campaign.startDate) : null,
      endDate: campaign.endDate ? new Date(campaign.endDate) : null,
      status: campaign.status
    };
    this.showDialog = true;
  }

  save(): void {
    if (!this.form.name.trim()) return;
    this.saving = true;

    const base: CreateCampaignDto = {
      name: this.form.name.trim(),
      description: this.form.description.trim() || undefined,
      startDate: this.form.startDate?.toISOString(),
      endDate: this.form.endDate?.toISOString()
    };

    const call = this.editing && this.editingId != null
      ? this.campaignService.updateCampaign(this.editingId, { ...base, status: this.form.status } as UpdateCampaignDto)
      : this.campaignService.createCampaign(base);

    call.pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        if (res.success) {
          this.showDialog = false;
          this.loadCampaigns(1);
        } else {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Save failed' });
        }
        this.saving = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Save failed' });
        this.saving = false;
      }
    });
  }

  confirmDelete(campaign: CampaignResponseDto, event: Event): void {
    event.stopPropagation();
    this.confirmationService.confirm({
      message: `Delete campaign "${campaign.name}"? This cannot be undone.`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => this.deleteCampaign(campaign)
    });
  }

  private deleteCampaign(campaign: CampaignResponseDto): void {
    this.campaignService.deleteCampaign(campaign.campaignId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            this.campaigns = this.campaigns.filter(c => c.campaignId !== campaign.campaignId);
            this.totalRecords--;
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Delete failed' });
          }
        },
        error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Delete failed' })
      });
  }

  getStatusSeverity(status: string): 'success' | 'warn' | 'info' | 'secondary' {
    switch (status) {
      case 'Active': return 'success';
      case 'Paused': return 'warn';
      case 'Completed': return 'info';
      default: return 'secondary';
    }
  }

  viewCampaign(id: number): void {
    this.router.navigate(['/leads/campaigns', id]);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
