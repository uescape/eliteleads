import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged, takeUntil } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { PaginatorModule } from 'primeng/paginator';
import { SkeletonModule } from 'primeng/skeleton';
import { InventoryService } from '../../../../core/services/inventory.service';
import { InventoryLogEntry, InventoryLogType } from '../../../../core/models/inventory.model';

@Component({
  selector: 'app-inventory-logs',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    ButtonModule, InputTextModule, TagModule,
    ToastModule, PaginatorModule, SkeletonModule
  ],
  providers: [MessageService],
  templateUrl: './inventory-logs.component.html',
  styleUrl: './inventory-logs.component.scss'
})
export class InventoryLogsComponent implements OnInit, OnDestroy {
  logs: InventoryLogEntry[] = [];
  loading = true;
  totalRecords = 0;
  readonly pageSize = 20;
  currentPage = 1;

  searchText = '';
  activeType: string = 'All';
  readonly typeOptions = ['All', 'Acquired', 'Imported', 'Added'];

  private search$ = new Subject<string>();
  private destroy$ = new Subject<void>();

  constructor(
    private inventoryService: InventoryService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadLogs();

    this.search$
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntil(this.destroy$))
      .subscribe(() => {
        this.currentPage = 1;
        this.loadLogs();
      });
  }

  onSearchChange(): void {
    this.search$.next(this.searchText);
  }

  setType(type: string): void {
    this.activeType = type;
    this.currentPage = 1;
    this.loadLogs();
  }

  loadLogs(): void {
    this.loading = true;
    this.inventoryService.getLogs({
      type: this.activeType === 'All' ? undefined : this.activeType,
      search: this.searchText || undefined,
      page: this.currentPage,
      pageSize: this.pageSize
    }).pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.logs = res.data.items;
          this.totalRecords = res.data.totalCount;
        }
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load inventory logs' });
        this.loading = false;
      }
    });
  }

  onPageChange(event: any): void {
    this.currentPage = Math.floor((event.first ?? 0) / (event.rows ?? this.pageSize)) + 1;
    this.loadLogs();
  }

  getTagSeverity(type: InventoryLogType): 'info' | 'warn' | 'success' {
    switch (type) {
      case 'Acquired': return 'info';
      case 'Imported': return 'warn';
      case 'Added':    return 'success';
    }
  }

  getDotColor(type: InventoryLogType): string {
    switch (type) {
      case 'Acquired': return '#89b4fa';
      case 'Imported': return '#fab387';
      case 'Added':    return '#a6e3a1';
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
