import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, CurrencyPipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { CdkDragDrop, DragDropModule, moveItemInArray, transferArrayItem } from '@angular/cdk/drag-drop';
import { CardModule } from 'primeng/card';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ButtonModule } from 'primeng/button';
import { MessageService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { AcquiredLeadResponseDto, PipelineStageResponseDto } from '../../../../core/models/workflow.model';

export interface KanbanColumn {
  stageId: number | null;
  stageName: string;
  color: string;
  isWon: boolean;
  isLost: boolean;
  leads: AcquiredLeadResponseDto[];
}

@Component({
  selector: 'app-pipeline-kanban',
  standalone: true,
  imports: [
    CommonModule,
    DragDropModule,
    CardModule,
    SkeletonModule,
    TagModule,
    ToastModule,
    ButtonModule,
    RouterLink,
    CurrencyPipe,
  ],
  providers: [MessageService],
  templateUrl: './pipeline-kanban.component.html',
  styleUrl: './pipeline-kanban.component.scss',
})
export class PipelineKanbanComponent implements OnInit, OnDestroy {
  columns: KanbanColumn[] = [];
  connectedLists: string[] = [];
  loading = true;
  moving = false;
  collapsed: boolean[] = [];
  getAvatarGradient = getAvatarGradient;
  getInitials = getInitials;
  private readonly COLUMN_CAPACITY = 10;
  private destroy$ = new Subject<void>();

  constructor(
    private workflowService: WorkflowService,
    private router: Router,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadBoard();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadBoard(): void {
    this.loading = true;
    let stages: PipelineStageResponseDto[] = [];
    let leads: AcquiredLeadResponseDto[] = [];
    let stagesLoaded = false;
    let leadsLoaded = false;

    const tryBuild = () => {
      if (stagesLoaded && leadsLoaded) {
        this.buildColumns(stages, leads);
        this.loading = false;
      }
    };

    this.workflowService.getPipelineStages()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          stages = res.data ?? [];
          stagesLoaded = true;
          tryBuild();
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load pipeline stages' });
          this.loading = false;
        },
      });

    this.workflowService.getAcquiredLeads(1, 200)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          leads = res.data?.items ?? [];
          leadsLoaded = true;
          tryBuild();
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load acquired leads' });
          this.loading = false;
        },
      });
  }

  buildColumns(stages: PipelineStageResponseDto[], leads: AcquiredLeadResponseDto[]): void {
    const sorted = [...stages].sort((a, b) => a.displayOrder - b.displayOrder);

    this.columns = [
      {
        stageId: null,
        stageName: 'Unassigned',
        color: '#94a3b8',
        isWon: false,
        isLost: false,
        leads: leads.filter(l => l.pipelineStageId == null),
      },
      ...sorted.map(s => ({
        stageId: s.stageId,
        stageName: s.stageName,
        color: s.color || '#6366f1',
        isWon: s.isWon,
        isLost: s.isLost,
        leads: leads.filter(l => l.pipelineStageId === s.stageId),
      })),
    ];
    this.connectedLists = this.columns.map((_, i) => `column-${i}`);
    this.collapsed = this.columns.map(() => false);
  }

  get totalLeads(): number {
    return this.columns.reduce((s, c) => s + c.leads.length, 0);
  }

  get totalValue(): number {
    return this.columns.reduce((s, c) => s + this.getTotalValue(c), 0);
  }

  getTotalValue(col: KanbanColumn): number {
    return col.leads.reduce((s: number, l: AcquiredLeadResponseDto) => s + (l.estimatedValue ?? 0), 0);
  }

  getProgressPercent(col: KanbanColumn): number {
    return Math.min(col.leads.length / this.COLUMN_CAPACITY, 1) * 100;
  }

  toggleCollapse(index: number): void {
    this.collapsed[index] = !this.collapsed[index];
  }

  onDrop(event: CdkDragDrop<AcquiredLeadResponseDto[]>, targetColumn: KanbanColumn): void {
    if (event.previousContainer === event.container) {
      moveItemInArray(event.container.data, event.previousIndex, event.currentIndex);
      return;
    }

    const lead = event.previousContainer.data[event.previousIndex];
    const targetStageId = targetColumn.stageId;

    if (targetStageId == null) {
      this.messageService.add({ severity: 'warn', summary: 'Cannot Move', detail: 'Cannot move lead to Unassigned via drag. Use Lead Detail.' });
      return;
    }

    // Optimistic UI update
    transferArrayItem(
      event.previousContainer.data,
      event.container.data,
      event.previousIndex,
      event.currentIndex
    );

    const prevStageId = lead.pipelineStageId;
    lead.pipelineStageId = targetStageId;
    lead.pipelineStageName = targetColumn.stageName;

    this.moving = true;
    this.workflowService.moveToStage(lead.acquisitionId, targetStageId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (!res.success) {
            this.revertMove(event, lead, prevStageId);
            this.messageService.add({ severity: 'error', summary: 'Move Failed', detail: res.message || 'Could not update stage' });
          }
          this.moving = false;
        },
        error: () => {
          this.revertMove(event, lead, prevStageId);
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to move lead to new stage' });
          this.moving = false;
        },
      });
  }

  private revertMove(
    event: CdkDragDrop<AcquiredLeadResponseDto[]>,
    lead: AcquiredLeadResponseDto,
    prevStageId: number | undefined
  ): void {
    const targetArr = event.container.data;
    const sourceArr = event.previousContainer.data;
    const movedIndex = targetArr.indexOf(lead);
    if (movedIndex > -1) {
      targetArr.splice(movedIndex, 1);
      sourceArr.splice(event.previousIndex, 0, lead);
      lead.pipelineStageId = prevStageId;
    }
  }

  openLead(lead: AcquiredLeadResponseDto): void {
    this.router.navigate(['/leads/leads', lead.acquisitionId]);
  }
}
