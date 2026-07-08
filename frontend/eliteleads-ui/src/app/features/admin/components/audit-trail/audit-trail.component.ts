import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged, takeUntil } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TableModule } from 'primeng/table';
import { PaginatorModule } from 'primeng/paginator';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { AuditLogService, AuditLogEntry } from '../../services/audit-log.service';

@Component({
  selector: 'app-audit-trail',
  standalone: true,
  imports: [
    CommonModule, FormsModule,
    ToastModule, SkeletonModule, TagModule, TableModule,
    PaginatorModule, InputTextModule, SelectModule
  ],
  providers: [MessageService],
  templateUrl: './audit-trail.component.html',
  styleUrl: './audit-trail.component.scss'
})
export class AuditTrailComponent implements OnInit, OnDestroy {
  loading = true;
  logs: AuditLogEntry[] = [];
  totalRecords = 0;
  readonly pageSize = 20;
  currentPage = 1;

  searchText = '';
  selectedEntityType = '';
  private search$ = new Subject<string>();
  private destroy$ = new Subject<void>();

  entityTypeOptions = [
    { label: 'All Types', value: '' },
    { label: 'Lead', value: 'Lead' },
    { label: 'User', value: 'User' },
    { label: 'Campaign', value: 'Campaign' },
    { label: 'Agency', value: 'Agency' },
    { label: 'ApiKey', value: 'ApiKey' },
    { label: 'Webhook', value: 'Webhook' },
  ];

  constructor(
    private auditLogService: AuditLogService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.search$.pipe(
      debounceTime(400),
      distinctUntilChanged(),
      takeUntil(this.destroy$)
    ).subscribe(() => this.load(1));

    this.load(1);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  onSearchChange(): void {
    this.search$.next(this.searchText);
  }

  onEntityTypeChange(): void {
    this.load(1);
  }

  load(page: number): void {
    this.loading = true;
    this.auditLogService.getLogs({
      search: this.searchText,
      entityType: this.selectedEntityType || undefined,
      page,
      pageSize: this.pageSize
    }).subscribe({
      next: res => {
        if (res.success) {
          this.logs = res.data.items;
          this.totalRecords = res.data.totalCount;
          this.currentPage = page;
        }
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load audit logs' });
        this.loading = false;
      }
    });
  }

  onPageChange(event: any): void {
    const page = Math.floor(event.first / event.rows) + 1;
    this.load(page);
  }

  actionSeverity(action: string): 'success' | 'danger' | 'info' | 'warn' | 'secondary' {
    switch (action) {
      case 'Created': return 'success';
      case 'Deleted': return 'danger';
      case 'Updated': return 'info';
      case 'Login': return 'secondary';
      case 'Exported': return 'warn';
      default: return 'secondary';
    }
  }

  entityTypeIcon(type: string): string {
    switch (type) {
      case 'Lead': return 'pi pi-user';
      case 'User': return 'pi pi-id-card';
      case 'Campaign': return 'pi pi-megaphone';
      case 'Agency': return 'pi pi-building';
      case 'ApiKey': return 'pi pi-key';
      case 'Webhook': return 'pi pi-link';
      default: return 'pi pi-file';
    }
  }
}
