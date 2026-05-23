import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, Location } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { TabsModule } from 'primeng/tabs';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { PanelModule } from 'primeng/panel';
import { ChipModule } from 'primeng/chip';
import { MultiSelectModule } from 'primeng/multiselect';
import { MessageService, ConfirmationService } from 'primeng/api';
import { getAvatarGradient, getInitials } from '../../../../core/utils/avatar.util';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { UserService } from '../../../../core/services/user.service';
import { LeadTagService } from '../../../../core/services/lead-tag.service';
import {
  AcquiredLeadResponseDto,
  PipelineStageResponseDto,
  TaskResponseDto,
  CreateTaskDto,
  ActivityResponseDto,
  UpdateAcquiredLeadDto,
} from '../../../../core/models/workflow.model';
import { LeadTagModel, AssignTagsDto } from '../../../../core/models/lead-tag.model';
import { User } from '../../../../core/models/user.model';

@Component({
  selector: 'app-lead-detail',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TabsModule,
    CardModule,
    TableModule,
    ButtonModule,
    TagModule,
    SelectModule,
    DialogModule,
    TextareaModule,
    DatePickerModule,
    SkeletonModule,
    ToastModule,
    ConfirmDialogModule,
    InputTextModule,
    TooltipModule,
    PanelModule,
    ChipModule,
    MultiSelectModule,
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './lead-detail.component.html',
  styleUrl: './lead-detail.component.scss',
})
export class LeadDetailComponent implements OnInit, OnDestroy {
  private destroy$ = new Subject<void>();

  acquisitionId!: number;
  lead: AcquiredLeadResponseDto | null = null;
  stages: PipelineStageResponseDto[] = [];
  tasks: TaskResponseDto[] = [];
  activities: ActivityResponseDto[] = [];
  users: User[] = [];

  loadingLead = true;
  loadingTasks = false;
  loadingActivities = false;

  tasksLoaded = false;
  activitiesLoaded = false;

  selectedStageId: number | null = null;
  stageOptions: { label: string; value: number }[] = [];
  userOptions: { label: string; value: number }[] = [];

  showTaskDialog = false;
  taskError = '';
  newTask: CreateTaskDto = { title: '', priority: 'Medium', assignedToUserId: 0 };
  priorityOptions = [
    { label: 'Low', value: 'Low' },
    { label: 'Medium', value: 'Medium' },
    { label: 'High', value: 'High' },
    { label: 'Critical', value: 'Critical' },
  ];

  allAgencyTags: LeadTagModel[] = [];
  selectedTagIds: number[] = [];
  savingDeal = false;
  dealForm: UpdateAcquiredLeadDto = {};

  activeTab: number | string = 0;
  getAvatarGradient = getAvatarGradient;
  getInitials = getInitials;

  constructor(
    private route: ActivatedRoute,
    private location: Location,
    private workflowService: WorkflowService,
    private userService: UserService,
    private tagService: LeadTagService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService
  ) {}

  ngOnInit(): void {
    this.acquisitionId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadLead();
    this.loadStages();
    this.loadUsers();
    this.loadActivities();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadLead(): void {
    this.loadingLead = true;
    this.workflowService.getAcquiredLead(this.acquisitionId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success && res.data) {
            this.lead = res.data;
            this.selectedStageId = res.data.pipelineStageId ?? null;
            this.dealForm = {
              estimatedValue: res.data.estimatedValue,
              currency: res.data.currency,
              expectedCloseDate: res.data.expectedCloseDate,
              probability: res.data.probability,
              lostReason: res.data.lostReason,
              lastContactedAt: res.data.lastContactedAt,
              nextFollowUpAt: res.data.nextFollowUpAt,
            };
            this.selectedTagIds = (res.data.tags || []).map((t: LeadTagModel) => t.tagId);
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Lead not found' });
          }
          this.loadTags();
          this.loadingLead = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load lead' });
          this.loadingLead = false;
        },
      });
  }

  loadStages(): void {
    this.workflowService.getPipelineStages()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success && res.data) {
            this.stages = res.data;
            this.stageOptions = res.data.map((s) => ({ label: s.stageName, value: s.stageId }));
          }
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load pipeline stages' });
        },
      });
  }

  loadUsers(): void {
    this.userService.getAll()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success && res.data) {
            this.users = res.data;
            this.userOptions = res.data.map((u) => ({
              label: u.fullName,
              value: u.id,
            }));
          }
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load users' });
        },
      });
  }

  loadTasks(): void {
    this.loadingTasks = true;
    this.workflowService.getTasks(this.acquisitionId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          this.tasks = res.data ?? [];
          this.tasksLoaded = true;
          this.loadingTasks = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load tasks' });
          this.loadingTasks = false;
        },
      });
  }

  loadActivities(): void {
    this.loadingActivities = true;
    this.workflowService.getActivities(this.acquisitionId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          this.activities = res.data ?? [];
          this.activitiesLoaded = true;
          this.loadingActivities = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load activities' });
          this.loadingActivities = false;
        },
      });
  }

  onTabChange(index: string | number | undefined): void {
    const tabIndex = Number(index);
    if (tabIndex === 1 && !this.tasksLoaded && !this.loadingTasks) {
      this.loadTasks();
    }
    if (tabIndex === 2 && !this.activitiesLoaded && !this.loadingActivities) {
      this.loadActivities();
    }
  }

  onStageChange(): void {
    if (this.selectedStageId == null) return;
    const previousStageId = this.lead?.pipelineStageId ?? null;
    this.workflowService.moveToStage(this.acquisitionId, this.selectedStageId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success && res.data) {
            this.lead = res.data;
            this.messageService.add({ severity: 'success', summary: 'Stage Updated', detail: `Moved to ${res.data.pipelineStageName}` });
          } else {
            this.selectedStageId = previousStageId;
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Stage update failed' });
          }
        },
        error: () => {
          this.selectedStageId = previousStageId;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to update stage' });
        },
      });
  }

  openTaskDialog(): void {
    this.newTask = { title: '', priority: 'Medium', assignedToUserId: this.users[0]?.id ?? 0 };
    this.taskError = '';
    this.showTaskDialog = true;
  }

  saveTask(): void {
    if (!this.newTask.title.trim()) {
      this.taskError = 'Title is required.';
      return;
    }
    this.taskError = '';
    this.workflowService.createTask(this.acquisitionId, this.newTask)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success) {
            this.showTaskDialog = false;
            this.loadTasks();
            this.messageService.add({ severity: 'success', summary: 'Task Created', detail: this.newTask.title });
          } else {
            this.taskError = res.message || 'Failed to create task.';
          }
        },
        error: (err) => {
          this.taskError = err.error?.message || 'Failed to create task.';
        },
      });
  }

  completeTask(task: TaskResponseDto): void {
    this.workflowService.completeTask(task.taskId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          if (res.success) {
            this.loadTasks();
            this.messageService.add({ severity: 'success', summary: 'Task Completed', detail: task.title });
          }
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to complete task' });
        },
      });
  }

  confirmDeleteTask(task: TaskResponseDto): void {
    this.confirmationService.confirm({
      message: `Delete task "${task.title}"?`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.workflowService.deleteTask(task.taskId)
          .pipe(takeUntil(this.destroy$))
          .subscribe({
            next: () => {
              this.loadTasks();
              this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Task removed' });
            },
            error: () => {
              this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete task' });
            },
          });
      },
    });
  }

  getTaskPrioritySeverity(priority: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (priority) {
      case 'Critical': return 'danger';
      case 'High': return 'warn';
      case 'Medium': return 'info';
      default: return 'secondary';
    }
  }

  getTaskStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
      case 'Done': return 'success';
      case 'InProgress': return 'warn';
      default: return 'secondary';
    }
  }

  getStageSeverity(stage: AcquiredLeadResponseDto): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    const s = this.stages.find(st => st.stageId === stage.pipelineStageId);
    if (!s) return 'secondary';
    if (s.isWon) return 'success';
    if (s.isLost) return 'danger';
    return 'info';
  }

  loadTags(): void {
    this.tagService.getTags().subscribe({
      next: (res) => { this.allAgencyTags = res.data || []; }
    });
  }

  saveDealInfo(): void {
    if (!this.lead) return;
    this.savingDeal = true;
    this.workflowService.updateAcquiredLead(this.lead.acquisitionId, this.dealForm).subscribe({
      next: () => {
        this.savingDeal = false;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Deal info updated' });
      },
      error: () => {
        this.savingDeal = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save deal info' });
      }
    });
  }

  saveTags(): void {
    if (!this.lead) return;
    const dto: AssignTagsDto = { tagIds: this.selectedTagIds };
    this.workflowService.assignTags(this.lead.acquisitionId, dto).subscribe({
      next: () => {
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Tags updated' });
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to update tags' });
      }
    });
  }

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

  goBack(): void {
    this.location.back();
  }
}
