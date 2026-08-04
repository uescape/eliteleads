import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { SubscriptionRequestService } from '../../../../core/services/subscription-request.service';
import { SubscriptionRequestDto } from '../../../../core/models/subscription-request.model';

@Component({
  selector: 'app-subscription-request-list',
  standalone: true,
  imports: [CommonModule, FormsModule, TableModule, ButtonModule, TagModule, DialogModule, InputTextModule, ToastModule],
  providers: [MessageService],
  templateUrl: './subscription-request-list.component.html',
  styleUrl: './subscription-request-list.component.scss'
})
export class SubscriptionRequestListComponent implements OnInit {
  requests: SubscriptionRequestDto[] = [];
  loading = true;
  rejectDialogVisible = false;
  rejectReason = '';
  requestPendingRejection: SubscriptionRequestDto | null = null;

  constructor(
    private service: SubscriptionRequestService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.service.getPending().subscribe({
      next: (res) => {
        this.requests = res.data ?? [];
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  approve(request: SubscriptionRequestDto): void {
    this.service.approve(request.subscriptionRequestId).subscribe({
      next: (res) => {
        if (res.success) {
          this.messageService.add({ severity: 'success', summary: 'Approved', detail: `Request for ${request.userFullName} approved.` });
          this.load();
        } else {
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message });
        }
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Failed', detail: err?.error?.message ?? 'Request failed' });
      }
    });
  }

  openRejectDialog(request: SubscriptionRequestDto): void {
    this.requestPendingRejection = request;
    this.rejectReason = '';
    this.rejectDialogVisible = true;
  }

  confirmReject(): void {
    if (!this.requestPendingRejection || !this.rejectReason.trim()) return;
    this.service.reject(this.requestPendingRejection.subscriptionRequestId, this.rejectReason.trim()).subscribe({
      next: (res) => {
        this.rejectDialogVisible = false;
        if (res.success) {
          this.messageService.add({ severity: 'success', summary: 'Rejected', detail: 'Request rejected.' });
          this.load();
        } else {
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message });
        }
      },
      error: (err) => {
        this.rejectDialogVisible = false;
        this.messageService.add({ severity: 'error', summary: 'Failed', detail: err?.error?.message ?? 'Request failed' });
      }
    });
  }
}
