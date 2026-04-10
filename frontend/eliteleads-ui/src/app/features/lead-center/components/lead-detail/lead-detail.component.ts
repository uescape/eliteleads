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
import { MessageService, ConfirmationService } from 'primeng/api';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { UserService } from '../../../../core/services/user.service';
import {
  AcquiredLeadResponseDto,
  PipelineStageResponseDto,
  TaskResponseDto,
  CreateTaskDto,
  ActivityResponseDto,
} from '../../../../core/models/workflow.model';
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

  constructor(
    private route: ActivatedRoute,
    private location: Location,
    private workflowService: WorkflowService,
    private userService: UserService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService
  ) {}

  ngOnInit(): void {
    this.acquisitionId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadLead();
    this.loadStages();
    this.loadUsers();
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
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Lead not found' });
          }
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

  goBack(): void {
    this.location.back();
  }
}
