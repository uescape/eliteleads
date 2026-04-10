import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { MessageService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { AcquiredLeadResponseDto, PipelineStageResponseDto } from '../../../../core/models/workflow.model';

@Component({
  selector: 'app-lost-archived',
  standalone: true,
  imports: [
    CommonModule,
    TableModule,
    ButtonModule,
    TagModule,
    SkeletonModule,
    ToastModule,
    TooltipModule,
  ],
  providers: [MessageService],
  templateUrl: './lost-archived.component.html',
  styleUrl: './lost-archived.component.scss',
})
export class LostArchivedComponent implements OnInit, OnDestroy {
  leads: AcquiredLeadResponseDto[] = [];
  wonLostStageIds = new Set<number>();
  private stageWonIds = new Set<number>();
  loading = true;
  private destroy$ = new Subject<void>();

  constructor(
    private workflowService: WorkflowService,
    private router: Router,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    let stages: PipelineStageResponseDto[] = [];
    let allLeads: AcquiredLeadResponseDto[] = [];
    let stagesLoaded = false;
    let leadsLoaded = false;

    const tryFilter = () => {
      if (stagesLoaded && leadsLoaded) {
        this.wonLostStageIds = new Set(
          stages.filter(s => s.isWon || s.isLost).map(s => s.stageId)
        );
        this.stageWonIds = new Set(
          stages.filter(s => s.isWon).map(s => s.stageId)
        );
        this.leads = allLeads.filter(
          l => l.pipelineStageId != null && this.wonLostStageIds.has(l.pipelineStageId)
        );
        this.loading = false;
      }
    };

    this.workflowService.getPipelineStages()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          stages = res.data ?? [];
          stagesLoaded = true;
          tryFilter();
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load stages' });
          this.loading = false;
        },
      });

    this.workflowService.getAcquiredLeads(1, 200)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          allLeads = res.data?.items ?? [];
          leadsLoaded = true;
          tryFilter();
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
          this.loading = false;
        },
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  getStageSeverity(lead: AcquiredLeadResponseDto): 'success' | 'danger' | 'secondary' {
    if (lead.pipelineStageId == null) return 'secondary';
    if (this.stageWonIds.has(lead.pipelineStageId)) return 'success';
    if (this.wonLostStageIds.has(lead.pipelineStageId)) return 'danger';
    return 'secondary';
  }

  viewLead(lead: AcquiredLeadResponseDto): void {
    this.router.navigate(['/leads/leads', lead.acquisitionId]);
  }
}
