import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TableModule } from 'primeng/table';
import { PaginatorModule } from 'primeng/paginator';
import { SelectModule } from 'primeng/select';
import { PayoutService } from '../../services/payout.service';
import { PayoutRecord } from '../../models/payout.model';

@Component({
  selector: 'app-payout-records',
  standalone: true,
  imports: [CommonModule, FormsModule, ToastModule, SkeletonModule, TagModule, TableModule, PaginatorModule, SelectModule],
  providers: [MessageService],
  templateUrl: './payout-records.component.html',
  styleUrl: './payout-records.component.scss'
})
export class PayoutRecordsComponent implements OnInit {
  loading = true;
  records: PayoutRecord[] = [];
  totalRecords = 0;
  readonly pageSize = 20;
  currentPage = 1;
  selectedStatus: string | null = null;

  readonly statusOptions = [
    { label: 'All Statuses', value: null },
    { label: 'Pending', value: 'Pending' },
    { label: 'Processing', value: 'Processing' },
    { label: 'Completed', value: 'Completed' },
    { label: 'Failed', value: 'Failed' }
  ];

  constructor(
    private payoutService: PayoutService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.loading = true;
    this.payoutService.getPayouts(page, this.pageSize, this.selectedStatus ?? undefined).subscribe({
      next: res => {
        if (res.success) {
          this.records = res.data.items;
          this.totalRecords = res.data.totalCount;
          this.currentPage = page;
        }
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load payout records' });
        this.loading = false;
      }
    });
  }

  onStatusChange(): void {
    this.load(1);
  }

  onPageChange(event: any): void {
    const page = Math.floor(event.first / event.rows) + 1;
    this.load(page);
  }

  statusSeverity(status: string): 'success' | 'danger' | 'info' | 'warn' {
    switch (status) {
      case 'Completed':  return 'success';
      case 'Processing': return 'warn';
      case 'Pending':    return 'info';
      case 'Failed':     return 'danger';
      default:           return 'info';
    }
  }

  amountDisplay(r: PayoutRecord): string {
    return `${r.currency} ${r.amount.toFixed(2)}`;
  }
}
