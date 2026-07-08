import { Component, OnInit, OnDestroy } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService, ConfirmationService } from 'primeng/api';
import { TableModule, TableLazyLoadEvent } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { WorkflowService } from '../../../../core/services/workflow.service';
import { UserService } from '../../../../core/services/user.service';
import { TaskResponseDto, UpdateTaskDto } from '../../../../core/models/workflow.model';
import { User } from '../../../../core/models/user.model';

@Component({
  selector: 'app-task-scheduler',
  standalone: true,
  imports: [
    FormsModule, DatePipe, RouterModule,
    TableModule, ButtonModule, SelectModule, TagModule,
    DialogModule, ConfirmDialogModule, InputTextModule, TextareaModule, DatePickerModule,
    ToastModule, SkeletonModule, TooltipModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './task-scheduler.component.html',
  styleUrl: './task-scheduler.component.scss'
})
export class TaskSchedulerComponent implements OnInit, OnDestroy {
  tasks: TaskResponseDto[] = [];
  totalRecords = 0;
  readonly pageSize = 20;
  loading = true;

  filterStatus: string | null = null;
  filterPriority: string | null = null;
  private currentPage = 1;

  readonly statusFilterOptions = [
    { label: 'All Statuses', value: null },
    { label: 'Pending', value: 'Pending' },
    { label: 'In Progress', value: 'InProgress' },
    { label: 'Done', value: 'Done' }
  ];

  readonly priorityFilterOptions = [
    { label: 'All Priorities', value: null },
    { label: 'Low', value: 'Low' },
    { label: 'Medium', value: 'Medium' },
    { label: 'High', value: 'High' },
    { label: 'Critical', value: 'Critical' }
  ];

  readonly priorityEditOptions = [
    { label: 'Low', value: 'Low' },
    { label: 'Medium', value: 'Medium' },
    { label: 'High', value: 'High' },
    { label: 'Critical', value: 'Critical' }
  ];

  readonly statusEditOptions = [
    { label: 'Pending', value: 'Pending' },
    { label: 'In Progress', value: 'InProgress' },
    { label: 'Done', value: 'Done' }
  ];

  showEditDialog = false;
  editingTask: TaskResponseDto | null = null;
  editForm: {
    title: string;
    description: string;
    dueDateObj: Date | null;
    priority: string;
    status: string;
    assignedToUserId: number | null;
  } = { title: '', description: '', dueDateObj: null, priority: 'Medium', status: 'Pending', assignedToUserId: null };
  users: User[] = [];
  saving = false;

  private destroy$ = new Subject<void>();

  constructor(
    private workflowService: WorkflowService,
    private userService: UserService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadUsers();
  }

  loadTasks(page: number): void {
    this.currentPage = page;
    this.loading = true;
    this.workflowService.getAllTasks(
      page,
      this.pageSize,
      this.filterStatus ?? undefined,
      this.filterPriority ?? undefined
    )
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            this.tasks = res.data.items;
            this.totalRecords = res.data.totalCount;
          }
          this.loading = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load tasks' });
          this.loading = false;
        }
      });
  }

  onFilterChange(): void {
    this.loadTasks(1);
  }

  clearFilters(): void {
    this.filterStatus = null;
    this.filterPriority = null;
    this.loadTasks(1);
  }

  onPageChange(event: TableLazyLoadEvent): void {
    const page = Math.floor((event.first ?? 0) / (event.rows ?? this.pageSize)) + 1;
    this.loadTasks(page);
  }

  loadUsers(): void {
    this.userService.getAll()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => { if (res.success && res.data) this.users = res.data; },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load users' });
        }
      });
  }

  completeTask(task: TaskResponseDto): void {
    this.workflowService.completeTask(task.taskId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            const idx = this.tasks.findIndex(t => t.taskId === task.taskId);
            if (idx >= 0) this.tasks[idx] = { ...this.tasks[idx], status: 'Done' };
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Failed to complete task' });
          }
        },
        error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to complete task' })
      });
  }

  openEdit(task: TaskResponseDto): void {
    this.editingTask = task;
    this.editForm = {
      title: task.title,
      description: task.description ?? '',
      dueDateObj: task.dueDate ? new Date(task.dueDate) : null,
      priority: task.priority,
      status: task.status,
      assignedToUserId: task.assignedToUserId
    };
    this.showEditDialog = true;
  }

  saveEdit(): void {
    if (!this.editingTask) return;
    this.saving = true;
    const dto: UpdateTaskDto = {
      title: this.editForm.title || undefined,
      description: this.editForm.description || undefined,
      dueDate: this.editForm.dueDateObj?.toISOString(),
      priority: this.editForm.priority as TaskResponseDto['priority'],
      status: this.editForm.status as TaskResponseDto['status'],
      assignedToUserId: this.editForm.assignedToUserId ?? undefined
    };
    this.workflowService.updateTask(this.editingTask.taskId, dto)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) {
            const idx = this.tasks.findIndex(t => t.taskId === this.editingTask!.taskId);
            if (idx >= 0) this.tasks[idx] = res.data;
            this.showEditDialog = false;
          } else {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Update failed' });
          }
          this.saving = false;
        },
        error: () => {
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed' });
          this.saving = false;
        }
      });
  }

  isOverdue(task: TaskResponseDto): boolean {
    if (!task.dueDate || task.status === 'Done') return false;
    return new Date(task.dueDate) < new Date(new Date().toDateString());
  }

  deleteTask(task: TaskResponseDto): void {
    this.confirmationService.confirm({
      message: `Delete task "${task.title}"? This cannot be undone.`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.workflowService.deleteTask(task.taskId)
          .pipe(takeUntil(this.destroy$))
          .subscribe({
            next: () => {
              this.tasks = this.tasks.filter(t => t.taskId !== task.taskId);
              this.totalRecords = Math.max(0, this.totalRecords - 1);
              this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Task removed' });
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete task' })
          });
      }
    });
  }

  viewLead(acquisitionId: number): void {
    this.router.navigate(['/leads/leads', acquisitionId]);
  }

  getLeadName(task: TaskResponseDto): string {
    return [task.leadFirstName, task.leadLastName].filter(Boolean).join(' ') || `Lead #${task.acquiredLeadId}`;
  }

  getPrioritySeverity(priority: string): 'danger' | 'warn' | 'info' | 'secondary' {
    switch (priority) {
      case 'Critical': return 'danger';
      case 'High': return 'warn';
      case 'Medium': return 'info';
      default: return 'secondary';
    }
  }

  getStatusSeverity(status: string): 'success' | 'warn' | 'secondary' {
    switch (status) {
      case 'Done': return 'success';
      case 'InProgress': return 'warn';
      default: return 'secondary';
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
