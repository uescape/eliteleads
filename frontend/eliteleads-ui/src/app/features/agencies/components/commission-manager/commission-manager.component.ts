import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TableModule } from 'primeng/table';
import { PaginatorModule } from 'primeng/paginator';
import { CommissionService } from '../../services/commission.service';
import { CommissionSummary, CommissionTransaction } from '../../models/commission.model';

@Component({
  selector: 'app-commission-manager',
  standalone: true,
  imports: [CommonModule, ToastModule, SkeletonModule, TagModule, TableModule, PaginatorModule],
  providers: [MessageService],
  templateUrl: './commission-manager.component.html',
  styleUrl: './commission-manager.component.scss'
})
export class CommissionManagerComponent implements OnInit {
  loadingSummary = true;
  loadingTable = true;
  summary: CommissionSummary | null = null;
  transactions: CommissionTransaction[] = [];
  totalRecords = 0;
  readonly pageSize = 20;
  currentPage = 1;

  constructor(
    private commissionService: CommissionService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadSummary();
    this.loadTransactions(1);
  }

  loadSummary(): void {
    this.commissionService.getSummary().subscribe({
      next: res => {
        if (res.success) this.summary = res.data;
        this.loadingSummary = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load commission summary' });
        this.loadingSummary = false;
      }
    });
  }

  loadTransactions(page: number): void {
    this.loadingTable = true;
    this.commissionService.getTransactions(page, this.pageSize).subscribe({
      next: res => {
        if (res.success) {
          this.transactions = res.data.items;
          this.totalRecords = res.data.totalCount;
          this.currentPage = page;
        }
        this.loadingTable = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load transactions' });
        this.loadingTable = false;
      }
    });
  }

  onPageChange(event: any): void {
    const page = Math.floor(event.first / event.rows) + 1;
    this.loadTransactions(page);
  }

  typeSeverity(type: string): 'success' | 'danger' | 'info' | 'warn' {
    switch (type) {
      case 'Earned': return 'success';
      case 'Spent': return 'danger';
      case 'Adjusted': return 'info';
      default: return 'info';
    }
  }

  creditDisplay(t: CommissionTransaction): string {
    return t.credits >= 0 ? `+${t.credits}` : `${t.credits}`;
  }
}
