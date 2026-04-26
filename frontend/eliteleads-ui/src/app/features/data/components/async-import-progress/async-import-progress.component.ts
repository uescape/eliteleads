import {
  Component,
  Input,
  Output,
  EventEmitter,
  OnInit,
  OnDestroy,
  ChangeDetectionStrategy,
  ChangeDetectorRef
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { interval, Subscription } from 'rxjs';
import { switchMap, takeWhile } from 'rxjs/operators';
import { ButtonModule } from 'primeng/button';
import { ProgressBarModule } from 'primeng/progressbar';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { ImportService } from '../../../../core/services/import.service';
import { ImportJobDto } from '../../../../core/models/data-integration.model';

@Component({
  selector: 'app-async-import-progress',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ButtonModule,
    ProgressBarModule,
    CardModule,
    TagModule,
    ToastModule
  ],
  providers: [MessageService],
  template: `
    <p-toast></p-toast>

    <div class="async-progress-card">
      <div class="progress-header">
        <div class="file-info">
          <i class="pi pi-file-import progress-icon"></i>
          <div class="file-meta">
            <h6 class="file-name">{{ fileName }}</h6>
            <span class="file-rows">{{ job?.totalRows | number }} rows queued for background processing</span>
          </div>
        </div>
        <p-tag
          [value]="statusLabel"
          [severity]="statusSeverity"
          [rounded]="true">
        </p-tag>
      </div>

      <!-- Progress Bar -->
      <div class="progress-section">
        <div class="progress-labels">
          <span class="progress-text">
            {{ job?.processedRows | number }} of {{ job?.totalRows | number }} rows processed
          </span>
          <span class="progress-pct">{{ job?.percentComplete ?? 0 }}%</span>
        </div>
        <p-progressBar
          [value]="job?.percentComplete ?? 0"
          [showValue]="false"
          [style]="{'height': '10px'}">
        </p-progressBar>
      </div>

      <!-- Stats Row -->
      <div class="stats-row" *ngIf="job">
        <div class="stat-item success">
          <i class="pi pi-check-circle"></i>
          <span class="stat-value">{{ job.successCount | number }}</span>
          <span class="stat-label">Imported</span>
        </div>
        <div class="stat-item error" *ngIf="job.failureCount > 0">
          <i class="pi pi-times-circle"></i>
          <span class="stat-value">{{ job.failureCount | number }}</span>
          <span class="stat-label">Failed</span>
        </div>
        <div class="stat-item duplicate" *ngIf="job.duplicateCount > 0">
          <i class="pi pi-copy"></i>
          <span class="stat-value">{{ job.duplicateCount | number }}</span>
          <span class="stat-label">Duplicates</span>
        </div>
        <div class="stat-item time" *ngIf="job.elapsedSeconds !== null">
          <i class="pi pi-clock"></i>
          <span class="stat-value">{{ formatElapsed(job.elapsedSeconds) }}</span>
          <span class="stat-label">Elapsed</span>
        </div>
        <div class="stat-item eta" *ngIf="job.etaSeconds !== null && isRunning">
          <i class="pi pi-hourglass"></i>
          <span class="stat-value">{{ formatEta(job.etaSeconds) }}</span>
          <span class="stat-label">ETA</span>
        </div>
      </div>

      <!-- Error message -->
      <div class="error-banner" *ngIf="job?.status === 'Failed' && job?.errorMessage">
        <i class="pi pi-exclamation-triangle"></i>
        <span>{{ job!.errorMessage }}</span>
      </div>

      <!-- Actions -->
      <div class="progress-actions">
        <button
          pButton
          type="button"
          icon="pi pi-refresh"
          label="Refresh"
          class="p-button-sm p-button-outlined"
          [loading]="refreshing"
          (click)="manualRefresh()">
        </button>
        <button
          pButton
          type="button"
          icon="pi pi-times"
          label="Cancel Import"
          class="p-button-sm p-button-danger p-button-outlined"
          *ngIf="isRunning"
          [loading]="cancelling"
          (click)="cancelImport()">
        </button>
        <button
          pButton
          type="button"
          icon="pi pi-check"
          label="Done"
          class="p-button-sm p-button-success"
          *ngIf="isTerminal"
          (click)="onDone()">
        </button>
      </div>
    </div>
  `,
  styles: [`
    .async-progress-card {
      background: var(--surface-card);
      border: 1px solid var(--surface-border);
      border-radius: 8px;
      padding: 1.25rem;
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    .progress-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 1rem;
    }

    .file-info {
      display: flex;
      align-items: flex-start;
      gap: 0.75rem;
    }

    .progress-icon {
      font-size: 2rem;
      color: var(--primary-color);
      margin-top: 0.125rem;
    }

    .file-meta {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
    }

    .file-name {
      font-size: 0.95rem;
      font-weight: 600;
      color: var(--text-color);
      margin: 0;
      word-break: break-all;
    }

    .file-rows {
      font-size: 0.8rem;
      color: var(--text-color-secondary);
    }

    .progress-section {
      display: flex;
      flex-direction: column;
      gap: 0.4rem;
    }

    .progress-labels {
      display: flex;
      justify-content: space-between;
      font-size: 0.8rem;
      color: var(--text-color-secondary);
    }

    .progress-pct {
      font-weight: 600;
      color: var(--primary-color);
    }

    .stats-row {
      display: flex;
      flex-wrap: wrap;
      gap: 1rem;
    }

    .stat-item {
      display: flex;
      align-items: center;
      gap: 0.35rem;
      font-size: 0.82rem;
    }

    .stat-value {
      font-weight: 600;
      font-size: 0.9rem;
    }

    .stat-label {
      color: var(--text-color-secondary);
    }

    .stat-item.success { color: var(--green-600); }
    .stat-item.error   { color: var(--red-500); }
    .stat-item.duplicate { color: var(--orange-500); }
    .stat-item.time, .stat-item.eta { color: var(--text-color-secondary); }

    .error-banner {
      background: var(--red-50);
      border: 1px solid var(--red-200);
      border-radius: 6px;
      padding: 0.6rem 0.85rem;
      display: flex;
      align-items: flex-start;
      gap: 0.5rem;
      font-size: 0.82rem;
      color: var(--red-700);
    }

    .progress-actions {
      display: flex;
      gap: 0.5rem;
      justify-content: flex-end;
    }
  `]
})
export class AsyncImportProgressComponent implements OnInit, OnDestroy {
  @Input() jobId!: number;
  @Input() fileName = '';
  @Output() completed = new EventEmitter<ImportJobDto>();
  @Output() cancelled = new EventEmitter<void>();

  job: ImportJobDto | null = null;
  refreshing = false;
  cancelling = false;

  private pollSub?: Subscription;
  private readonly pollIntervalMs = 2000;

  constructor(
    private importService: ImportService,
    private messageService: MessageService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.startPolling();
  }

  ngOnDestroy(): void {
    this.pollSub?.unsubscribe();
  }

  get isRunning(): boolean {
    return this.job?.status === 'Queued' || this.job?.status === 'Running';
  }

  get isTerminal(): boolean {
    return this.job?.status === 'Completed' ||
           this.job?.status === 'Failed' ||
           this.job?.status === 'Cancelled';
  }

  get statusLabel(): string {
    switch (this.job?.status) {
      case 'Queued':    return 'Queued';
      case 'Running':   return 'Processing';
      case 'Completed': return 'Completed';
      case 'Failed':    return 'Failed';
      case 'Cancelled': return 'Cancelled';
      default:          return 'Loading...';
    }
  }

  get statusSeverity(): 'info' | 'warn' | 'success' | 'danger' | 'secondary' {
    switch (this.job?.status) {
      case 'Queued':    return 'info';
      case 'Running':   return 'warn';
      case 'Completed': return 'success';
      case 'Failed':    return 'danger';
      case 'Cancelled': return 'secondary';
      default:          return 'info';
    }
  }

  formatElapsed(seconds: number | null | undefined): string {
    if (seconds == null) return '—';
    const s = Math.round(seconds);
    if (s < 60) return `${s}s`;
    return `${Math.floor(s / 60)}m ${s % 60}s`;
  }

  formatEta(seconds: number | null | undefined): string {
    if (seconds == null) return '—';
    const s = Math.round(seconds);
    if (s < 60) return `~${s}s`;
    return `~${Math.floor(s / 60)}m ${s % 60}s`;
  }

  manualRefresh(): void {
    this.refreshing = true;
    this.importService.getJobStatus(this.jobId).subscribe({
      next: (resp) => {
        this.job = resp.data;
        this.refreshing = false;
        this.cdr.markForCheck();
        if (this.isTerminal) {
          this.pollSub?.unsubscribe();
        }
      },
      error: () => {
        this.refreshing = false;
        this.cdr.markForCheck();
      }
    });
  }

  cancelImport(): void {
    this.cancelling = true;
    this.importService.cancelJob(this.jobId).subscribe({
      next: () => {
        this.cancelling = false;
        this.pollSub?.unsubscribe();
        this.messageService.add({
          severity: 'info',
          summary: 'Cancelled',
          detail: 'Import job has been cancelled.'
        });
        this.cancelled.emit();
        this.cdr.markForCheck();
      },
      error: () => {
        this.cancelling = false;
        this.messageService.add({
          severity: 'error',
          summary: 'Error',
          detail: 'Could not cancel the import job.'
        });
        this.cdr.markForCheck();
      }
    });
  }

  onDone(): void {
    if (this.job) this.completed.emit(this.job);
  }

  private startPolling(): void {
    // Initial fetch immediately, then poll every 2s until terminal state.
    this.pollSub = interval(this.pollIntervalMs)
      .pipe(
        switchMap(() => this.importService.getJobStatus(this.jobId)),
        takeWhile(resp => !this.isTerminalStatus(resp.data.status), true)
      )
      .subscribe({
        next: (resp) => {
          this.job = resp.data;
          this.cdr.markForCheck();
          if (this.isTerminalStatus(resp.data.status)) {
            this.pollSub?.unsubscribe();
            if (resp.data.status === 'Completed') {
              this.messageService.add({
                severity: 'success',
                summary: 'Import Complete',
                detail: `${resp.data.successCount} rows imported successfully.`
              });
            }
          }
        },
        error: () => {
          // Do not stop polling on transient network error.
        }
      });

    // Also fetch immediately on load.
    this.manualRefresh();
  }

  private isTerminalStatus(status: string): boolean {
    return status === 'Completed' || status === 'Failed' || status === 'Cancelled';
  }
}
