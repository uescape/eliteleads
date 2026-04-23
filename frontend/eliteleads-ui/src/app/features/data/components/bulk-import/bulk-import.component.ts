import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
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
import { ImportService } from '../../../../core/services/import.service';
import { ImportLogDto, ImportResultDto } from '../../../../core/models/data-integration.model';

interface ColumnMapping {
  csvColumn: string;
  eliteLeadsField: string;
}

@Component({
  selector: 'app-bulk-import',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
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
    DividerModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './bulk-import.component.html',
  styleUrls: ['./bulk-import.component.scss']
})
export class BulkImportComponent implements OnInit {
  // Upload
  uploadedFile: File | null = null;
  csvHeaders: string[] = [];
  importing = false;
  importProgress = 0;

  // Column Mapping
  columnMappings: ColumnMapping[] = [];
  eliteLeadsFields = [
    { label: 'First Name', value: 'firstName' },
    { label: 'Last Name', value: 'lastName' },
    { label: 'Email', value: 'email' },
    { label: 'Phone', value: 'phone' },
    { label: 'Company', value: 'company' },
    { label: 'Notes', value: 'notes' },
    { label: 'Source Label', value: 'sourceLabel' },
    { label: 'Skip', value: 'skip' }
  ];

  // Import History
  importHistory: ImportLogDto[] = [];
  loadingHistory = true;
  currentPage = 1;
  pageSize = 10;
  totalImports = 0;
  lastImportResult: ImportResultDto | null = null;

  // Dialogs
  showResultDialog = false;

  constructor(
    private importService: ImportService,
    private messageService: MessageService,
    private fb: FormBuilder
  ) {}

  ngOnInit(): void {
    this.loadImportHistory();
  }

  // ========== FILE UPLOAD ==========

  onFileSelect(event: any): void {
    const files = event.files;
    if (files && files.length > 0) {
      const file = files[0];
      if (!file.name.endsWith('.csv')) {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Only CSV files are supported' });
        return;
      }

      this.uploadedFile = file;
      this.parseCSVHeaders(file);
    }
  }

  parseCSVHeaders(file: File): void {
    const reader = new FileReader();
    reader.onload = (e: any) => {
      const csv = e.target.result;
      const lines = csv.split('\n');
      if (lines.length > 0) {
        this.csvHeaders = lines[0].split(',').map((h: string) => h.trim());
        // Initialize mappings
        this.initializeColumnMappings();
        this.messageService.add({
          severity: 'info',
          summary: 'File Loaded',
          detail: `Detected ${this.csvHeaders.length} columns`
        });
      }
    };
    reader.readAsText(file);
  }

  initializeColumnMappings(): void {
    this.columnMappings = this.csvHeaders.map(header => ({
      csvColumn: header,
      eliteLeadsField: this.suggestFieldMapping(header)
    }));
  }

  suggestFieldMapping(csvHeader: string): string {
    const lower = csvHeader.toLowerCase();
    if (lower.includes('first') && lower.includes('name')) return 'firstName';
    if (lower.includes('last') && lower.includes('name')) return 'lastName';
    if (lower.includes('email')) return 'email';
    if (lower.includes('phone')) return 'phone';
    if (lower.includes('company')) return 'company';
    if (lower.includes('notes') || lower.includes('comment')) return 'notes';
    if (lower.includes('source')) return 'sourceLabel';
    return 'skip';
  }

  performImport(): void {
    if (!this.uploadedFile) {
      this.messageService.add({ severity: 'error', summary: 'Error', detail: 'No file selected' });
      return;
    }

    this.importing = true;
    this.importProgress = 0;

    // Simulate progress
    const progressInterval = setInterval(() => {
      if (this.importProgress < 90) {
        this.importProgress += Math.random() * 30;
      }
    }, 500);

    this.importService.uploadCsv(this.uploadedFile).subscribe({
      next: (response) => {
        clearInterval(progressInterval);
        this.importProgress = 100;
        this.lastImportResult = response.data;
        this.importing = false;
        this.showResultDialog = true;
        this.loadImportHistory();
        this.resetUpload();

        const message = `Import completed: ${response.data.succeeded} succeeded, ${response.data.failed} failed`;
        this.messageService.add({ severity: 'success', summary: 'Import Complete', detail: message });
      },
      error: (err) => {
        clearInterval(progressInterval);
        this.importing = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Import failed' });
      }
    });
  }

  resetUpload(): void {
    this.uploadedFile = null;
    this.csvHeaders = [];
    this.columnMappings = [];
    this.importProgress = 0;
  }

  // ========== IMPORT HISTORY ==========

  loadImportHistory(): void {
    this.loadingHistory = true;
    this.importService.getHistory(this.currentPage, this.pageSize).subscribe({
      next: (response) => {
        this.importHistory = response.data.items || [];
        this.totalImports = response.data.totalCount;
        this.loadingHistory = false;
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load history' });
        this.loadingHistory = false;
      }
    });
  }

  onPageChange(event: any): void {
    this.currentPage = event.first / event.rows + 1;
    this.pageSize = event.rows;
    this.loadImportHistory();
  }

  retryImport(importId: number): void {
    this.importService.retryImport(importId).subscribe({
      next: (response) => {
        this.lastImportResult = response.data;
        this.showResultDialog = true;
        this.loadImportHistory();
        const message = `Retry completed: ${response.data.succeeded} succeeded, ${response.data.failed} failed`;
        this.messageService.add({ severity: 'success', summary: 'Retry Complete', detail: message });
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Retry failed' });
      }
    });
  }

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

  closeResultDialog(): void {
    this.showResultDialog = false;
  }
}
