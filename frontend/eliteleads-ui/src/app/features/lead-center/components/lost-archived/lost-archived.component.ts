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
import { PaginatorModule } from 'primeng/paginator';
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
    PaginatorModule,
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
  totalRecords = 0;
  readonly pageSize = 50;
  private currentPage = 1;
  private allStages: PipelineStageResponseDto[] = [];
  private destroy$ = new Subject<void>();

  constructor(
    private workflowService: WorkflowService,
    private router: Router,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.workflowService.getPipelineStages()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          this.allStages = res.data ?? [];
          this.wonLostStageIds = new Set(
            this.allStages.filter(s => s.isWon || s.isLost).map(s => s.stageId)
          );
          this.stageWonIds = new Set(
            this.allStages.filter(s => s.isWon).map(s => s.stageId)
          );
          this.loadPage(1);
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load stages' });
          this.loading = false;
        },
      });
  }

  loadPage(page: number): void {
    this.loading = true;
    this.currentPage = page;
    this.workflowService.getAcquiredLeads(page, this.pageSize)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          const items = res.data?.items ?? [];
          this.totalRecords = res.data?.totalCount ?? 0;
          this.leads = items.filter(
            l => l.pipelineStageId != null && this.wonLostStageIds.has(l.pipelineStageId)
          );
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
          this.loading = false;
        },
      });
  }

  onPageChange(event: any): void {
    const page = Math.floor(event.first / event.rows) + 1;
    this.loadPage(page);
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
