import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { MessageService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { AcquiredLeadResponseDto, PipelineStageResponseDto } from '../../../../core/models/workflow.model';
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';

@Component({
  selector: 'app-unassigned-pool',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    SelectModule,
    SkeletonModule,
    ToastModule,
    TooltipModule,
  ],
  providers: [MessageService],
  templateUrl: './unassigned-pool.component.html',
  styleUrl: './unassigned-pool.component.scss',
})
export class UnassignedPoolComponent implements OnInit, OnDestroy {
  leads: AcquiredLeadResponseDto[] = [];
  stages: PipelineStageResponseDto[] = [];
  stageOptions: { label: string; value: number }[] = [];
  selectedStages: { [acquisitionId: number]: number | null } = {};
  loading = true;
  private destroy$ = new Subject<void>();

  getAvatarGradient = getAvatarGradient;
  getInitials = getInitials;

  constructor(
    private workflowService: WorkflowService,
    private router: Router,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadStages();
    this.loadUnassigned();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadStages(): void {
    this.workflowService.getPipelineStages()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success && res.data) {
            this.stages = res.data.filter(s => !s.isWon && !s.isLost);
            this.stageOptions = this.stages.map(s => ({ label: s.stageName, value: s.stageId }));
          }
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load pipeline stages' });
        },
      });
  }

  loadUnassigned(): void {
    this.loading = true;
    this.workflowService.getAcquiredLeads(1, 200)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          this.leads = (res.data?.items ?? []).filter(l => l.pipelineStageId == null);
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
          this.loading = false;
        },
      });
  }

  assignStage(lead: AcquiredLeadResponseDto): void {
    const stageId = this.selectedStages[lead.acquisitionId];
    if (!stageId) return;
    this.workflowService.moveToStage(lead.acquisitionId, stageId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success) {
            this.leads = this.leads.filter(l => l.acquisitionId !== lead.acquisitionId);
            this.messageService.add({ severity: 'success', summary: 'Stage Assigned', detail: `Moved to ${res.data?.pipelineStageName}` });
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message });
          }
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to assign stage' });
        },
      });
  }

  viewLead(lead: AcquiredLeadResponseDto): void {
    this.router.navigate(['/leads/leads', lead.acquisitionId]);
  }
}
