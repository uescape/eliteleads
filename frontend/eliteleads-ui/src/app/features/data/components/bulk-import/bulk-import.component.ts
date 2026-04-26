import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { FileUploadModule } from 'primeng/fileupload';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { SelectModule } from 'primeng/select';
import { ProgressBarModule } from 'primeng/progressbar';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { DividerModule } from 'primeng/divider';
import { BadgeModule } from 'primeng/badge';
import { StepsModule } from 'primeng/steps';
import { MessageModule } from 'primeng/message';
import { ImportService } from '../../../../core/services/import.service';
import { AsyncImportProgressComponent } from '../async-import-progress/async-import-progress.component';
import {
  ImportLogDto,
  ImportResultDto,
  AsyncImportAcceptedDto,
  ImportJobDto,
  CsvPreviewDto,
  PreviewRowDto
} from '../../../../core/models/data-integration.model';

type ImportStep = 'select' | 'preview' | 'progress' | 'done';

@Component({
  selector: 'app-bulk-import',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    FileUploadModule,
    TableModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SkeletonModule,
    ToastModule,
    SelectModule,
    ProgressBarModule,
    TagModule,
    TooltipModule,
    DividerModule,
    BadgeModule,
    StepsModule,
    MessageModule,
    AsyncImportProgressComponent
  ],
  providers: [MessageService, ConfirmationService],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './bulk-import.component.html',
  styleUrls: ['./bulk-import.component.scss']
})
export class BulkImportComponent implements OnInit {
  // ── Step machine ──────────────────────────────────────────────────────────
  currentStep: ImportStep = 'select';

  steps = [
    { label: 'Select File' },
    { label: 'Preview' },
    { label: 'Importing' },
    { label: 'Done' }
  ];

  get activeStepIndex(): number {
    switch (this.currentStep) {
      case 'select':   return 0;
      case 'preview':  return 1;
      case 'progress': return 2;
      case 'done':     return 3;
      default:         return 0;
    }
  }

  // ── File selection ────────────────────────────────────────────────────────
  uploadedFile: File | null = null;

  // ── Preview state ─────────────────────────────────────────────────────────
  previewing = false;
  preview: CsvPreviewDto | null = null;

  // ── Sync import ───────────────────────────────────────────────────────────
  importing = false;
  syncResult: ImportResultDto | null = null;

  // ── Async import ──────────────────────────────────────────────────────────
  activeJobId: number | null = null;
  activeJobFileName = '';

  // ── History tab ───────────────────────────────────────────────────────────
  activeTab: 'upload' | 'history' = 'upload';
  importHistory: ImportLogDto[] = [];
  loadingHistory = true;
  historyPage = 1;
  historyPageSize = 10;
  totalImports = 0;
  lastImportResult: ImportResultDto | null = null;
  showResultDialog = false;

  constructor(
    private importService: ImportService,
    private messageService: MessageService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadImportHistory();
  }

  // ── File selection ────────────────────────────────────────────────────────

  onFileSelect(event: any): void {
    const file: File | undefined = event.files?.[0];
    if (!file) return;

    if (!file.name.toLowerCase().endsWith('.csv')) {
      this.messageService.add({
        severity: 'error',
        summary: 'Invalid File',
        detail: 'Only CSV files are supported.'
      });
      return;
    }

    this.uploadedFile = file;
    this.currentStep = 'select';
    this.preview = null;
  }

  clearFile(): void {
    this.uploadedFile = null;
    this.preview = null;
    this.currentStep = 'select';
    this.syncResult = null;
    this.activeJobId = null;
  }

  // ── Preview ───────────────────────────────────────────────────────────────

  runPreview(): void {
    if (!this.uploadedFile) return;

    this.previewing = true;
    this.preview = null;

    this.importService.previewCsv(this.uploadedFile).subscribe({
      next: (resp) => {
        this.preview = resp.data;
        this.previewing = false;
        this.currentStep = 'preview';
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.previewing = false;
        this.messageService.add({
          severity: 'error',
          summary: 'Preview Failed',
          detail: err?.error?.message ?? 'Could not parse the CSV file.'
        });
        this.cdr.markForCheck();
      }
    });
  }

  // ── Import ────────────────────────────────────────────────────────────────

  performImport(): void {
    if (!this.uploadedFile) return;

    this.importing = true;

    this.importService.uploadCsv(this.uploadedFile).subscribe({
      next: (resp) => {
        this.importing = false;

        // Detect async response: has importJobId property
        const data = resp.data as any;
        if ('importJobId' in data) {
          // Large file — async path
          const asyncData = data as AsyncImportAcceptedDto;
          this.activeJobId = asyncData.importJobId;
          this.activeJobFileName = asyncData.fileName;
          this.currentStep = 'progress';
          this.messageService.add({
            severity: 'info',
            summary: 'Import Queued',
            detail: resp.message
          });
        } else {
          // Small file — sync path
          this.syncResult = data as ImportResultDto;
          this.currentStep = 'done';
          this.lastImportResult = this.syncResult;
          this.loadImportHistory();
          this.messageService.add({
            severity: 'success',
            summary: 'Import Complete',
            detail: `${this.syncResult.succeeded} succeeded, ${this.syncResult.failed} failed.`
          });
        }
      },
      error: (err) => {
        this.importing = false;
        this.messageService.add({
          severity: 'error',
          summary: 'Import Failed',
          detail: err?.error?.message ?? 'An unexpected error occurred.'
        });
        this.cdr.markForCheck();
      }
    });
  }

  onAsyncCompleted(job: ImportJobDto): void {
    this.currentStep = 'done';
    this.syncResult = {
      totalRows: job.totalRows,
      succeeded: job.successCount,
      failed: job.failureCount,
      importId: 0
    };
    this.loadImportHistory();
  }

  onAsyncCancelled(): void {
    this.currentStep = 'select';
    this.activeJobId = null;
    this.uploadedFile = null;
    this.preview = null;
  }

  startOver(): void {
    this.currentStep = 'select';
    this.uploadedFile = null;
    this.preview = null;
    this.syncResult = null;
    this.activeJobId = null;
    this.importing = false;
  }

  // ── History ───────────────────────────────────────────────────────────────

  loadImportHistory(): void {
    this.loadingHistory = true;
    this.importService.getHistory(this.historyPage, this.historyPageSize).subscribe({
      next: (resp) => {
        this.importHistory = resp.data.items ?? [];
        this.totalImports = resp.data.totalCount;
        this.loadingHistory = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.messageService.add({
          severity: 'error',
          summary: 'Error',
          detail: 'Failed to load import history.'
        });
        this.loadingHistory = false;
        this.cdr.markForCheck();
      }
    });
  }

  onPageChange(event: any): void {
    this.historyPage = event.first / event.rows + 1;
    this.historyPageSize = event.rows;
    this.loadImportHistory();
  }

  retryImport(importId: number): void {
    this.importService.retryImport(importId).subscribe({
      next: (resp) => {
        this.lastImportResult = resp.data;
        this.showResultDialog = true;
        this.loadImportHistory();
        this.messageService.add({
          severity: 'success',
          summary: 'Retry Complete',
          detail: `${resp.data.succeeded} succeeded, ${resp.data.failed} failed.`
        });
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Retry failed.' });
      }
    });
  }

  closeResultDialog(): void {
    this.showResultDialog = false;
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  getImportStatus(record: ImportLogDto): string {
    if (!record.failedRecords || record.failedRecords === 0) return 'Success';
    if (record.failedRecords === record.totalRecords) return 'Failed';
    return 'Partial';
  }

  getStatusSeverity(record: ImportLogDto): 'success' | 'danger' | 'warn' {
    if (!record.failedRecords || record.failedRecords === 0) return 'success';
    if (record.failedRecords === record.totalRecords) return 'danger';
    return 'warn';
  }

  getRowSeverity(row: PreviewRowDto): 'success' | 'danger' | 'warn' | 'info' {
    if (!row.isValid) return 'danger';
    if (row.isDuplicate) return 'warn';
    return 'success';
  }

  getRowStatus(row: PreviewRowDto): string {
    if (!row.isValid) return 'Invalid';
    if (row.isDuplicate) return 'Duplicate';
    return 'OK';
  }

  get hasWarnings(): boolean {
    return (this.preview?.duplicateCount ?? 0) > 0 || (this.preview?.invalidRowCount ?? 0) > 0;
  }
}
