import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { LeadService } from '../../../../core/services/lead.service';
import { Lead, CreateLeadRequest, LeadStatus, LeadSource } from '../../../../core/models/lead.model';

@Component({
  selector: 'app-lead-list',
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    InputTextModule,
    SelectModule,
    TagModule,
    DialogModule,
    TextareaModule,
    MessageModule,
    ToastModule,
    ConfirmDialogModule
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './lead-list.component.html',
  styleUrl: './lead-list.component.scss'
})
export class LeadListComponent implements OnInit {
  leads: Lead[] = [];
  totalRecords = 0;
  loading = true;
  rows = 20;
  page = 1;
  searchTerm = '';

  statuses: LeadStatus[] = [];
  sources: LeadSource[] = [];
  selectedStatusId: number | null = null;
  statusOptions: { label: string; value: number | null }[] = [];

  showCreateDialog = false;
  newLead: CreateLeadRequest = { firstName: '', lastName: '', isPublic: false };
  sourceOptions: { label: string; value: number }[] = [];
  createError = '';

  constructor(
    private leadService: LeadService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadLeads();
    this.loadStatuses();
    this.loadSources();
  }

  loadLeads(): void {
    this.loading = true;
    this.leadService.search({
      search: this.searchTerm || undefined,
      statusId: this.selectedStatusId || undefined,
      page: this.page,
      pageSize: this.rows,
      sortDesc: true
    }).subscribe({
      next: (res) => {
        this.leads = res.data?.items || [];
        this.totalRecords = res.data?.totalCount || 0;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
      }
    });
  }

  loadStatuses(): void {
    this.leadService.getStatuses().subscribe({
      next: (res) => {
        this.statuses = res.data || [];
        this.statusOptions = [
          { label: 'All Statuses', value: null },
          ...this.statuses.map(s => ({ label: s.statusName, value: s.statusId }))
        ];
      }
    });
  }

  loadSources(): void {
    this.leadService.getSources().subscribe({
      next: (res) => {
        this.sources = res.data || [];
        this.sourceOptions = this.sources.map(s => ({ label: s.sourceName, value: s.sourceId }));
      }
    });
  }

  onSearch(): void {
    this.page = 1;
    this.loadLeads();
  }

  onPageChange(event: any): void {
    this.page = Math.floor(event.first / event.rows) + 1;
    this.rows = event.rows;
    this.loadLeads();
  }

  onStatusFilter(): void {
    this.page = 1;
    this.loadLeads();
  }

  openCreateDialog(): void {
    this.newLead = { firstName: '', lastName: '', isPublic: false };
    this.createError = '';
    this.showCreateDialog = true;
  }

  createLead(): void {
    this.createError = '';
    this.leadService.create(this.newLead).subscribe({
      next: (res) => {
        if (res.success) {
          this.showCreateDialog = false;
          this.loadLeads();
          this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Lead created' });
        } else {
          this.createError = res.message;
        }
      },
      error: (err) => {
        this.createError = err.error?.message || 'Failed to create lead';
      }
    });
  }

  confirmDelete(lead: Lead): void {
    this.confirmationService.confirm({
      message: `Delete ${lead.firstName} ${lead.lastName}?`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.leadService.delete(lead.leadId).subscribe({
          next: () => {
            this.loadLeads();
            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Lead removed' });
          }
        });
      }
    });
  }

  getStatusSeverity(status: string | undefined): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status?.toLowerCase()) {
      case 'new': return 'info';
      case 'contacted': return 'warn';
      case 'qualified': return 'success';
      case 'lost': return 'danger';
      default: return 'secondary';
    }
  }
}
