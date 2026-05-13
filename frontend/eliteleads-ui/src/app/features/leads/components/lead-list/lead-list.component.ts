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
import { FileUploadModule } from 'primeng/fileupload';
import { CheckboxModule } from 'primeng/checkbox';
import { LeadService } from '../../../../core/services/lead.service';
import { LookupService } from '../../../../core/services/lookup.service';
import { Lead, CreateLeadRequest, ImportResult } from '../../../../core/models/lead.model';
import { Lookup } from '../../../../core/models/lookup.model';
import { LeadFiltersComponent } from '../lead-filters/lead-filters.component';
import { LeadFilterService, LeadFilters } from '../../../../shared/services/lead-filter.service';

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
    ConfirmDialogModule,
    FileUploadModule,
    CheckboxModule,
    LeadFiltersComponent
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './lead-list.component.html',
  styleUrl: './lead-list.component.scss'
})
export class LeadListComponent implements OnInit {
  leads: Lead[] = [];
  filteredLeads: Lead[] = [];
  totalRecords = 0;
  loading = true;
  rows = 20;
  page = 1;
  searchTerm = '';

  statuses: Lookup[] = [];
  sources: Lookup[] = [];
  selectedStatusId: number | null = null;
  statusOptions: { label: string; value: number | null }[] = [];

  showCreateDialog = false;
  newLead: CreateLeadRequest = {
    firstName: '',
    lastName: '',
    isPublic: false,
    doNotCall: false,
    doNotEmail: false
  };
  sourceOptions: { label: string; value: number }[] = [];
  createError = '';

  leadRatingOptions = [
    { label: 'Cold', value: 'Cold' },
    { label: 'Warm', value: 'Warm' },
    { label: 'Hot', value: 'Hot' }
  ];

  showImportDialog = false;
  importFile: File | null = null;
  importing = false;
  importResult: ImportResult | null = null;

  constructor(
    private leadService: LeadService,
    private lookupService: LookupService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService,
    private filterService: LeadFilterService
  ) {}

  ngOnInit(): void {
    this.loadLeads();
    this.loadStatuses();
    this.loadSources();
    this.filterService.getFilters().subscribe(filters => {
      this.applyFilters(filters);
    });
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
        this.filteredLeads = this.leads;
        this.totalRecords = res.data?.totalCount || 0;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
      }
    });
  }

  applyFilters(filters: LeadFilters): void {
    this.filteredLeads = this.leads.filter(lead => {
      if (filters.searchText) {
        const search = filters.searchText.toLowerCase();
        const matchesSearch =
          lead.firstName?.toLowerCase().includes(search) ||
          lead.lastName?.toLowerCase().includes(search) ||
          lead.email?.toLowerCase().includes(search) ||
          lead.phone?.toLowerCase().includes(search);
        if (!matchesSearch) return false;
      }

      if (filters.stages && filters.stages.length > 0) {
        if (!filters.stages.includes(lead.statusName || '')) return false;
      }

      if (filters.owner && lead.ownerId !== parseInt(filters.owner as string, 10)) {
        return false;
      }

      if (filters.source && lead.sourceId !== parseInt(filters.source as string, 10)) {
        return false;
      }

      if (filters.startDate && lead.createdAt && new Date(lead.createdAt) < filters.startDate) {
        return false;
      }

      if (filters.endDate && lead.createdAt && new Date(lead.createdAt) > filters.endDate) {
        return false;
      }

      if (filters.leadRating && filters.leadRating.length > 0) {
        if (!filters.leadRating.includes(lead.leadRating || '')) return false;
      }

      if (filters.country) {
        if (!lead.country?.toLowerCase().includes(filters.country.toLowerCase())) return false;
      }

      if (filters.industry) {
        if (!lead.industry?.toLowerCase().includes(filters.industry.toLowerCase())) return false;
      }

      if (filters.minScore != null && (lead.leadScore ?? -1) < filters.minScore) return false;
      if (filters.maxScore != null && (lead.leadScore ?? 101) > filters.maxScore) return false;

      return true;
    });
  }

  onFiltersChanged(filters: LeadFilters): void {
    this.applyFilters(filters);
  }

  loadStatuses(): void {
    this.lookupService.getByTypeCode('LEAD_STATUS').subscribe({
      next: (res) => {
        this.statuses = res.data || [];
        this.statusOptions = [
          { label: 'All Statuses', value: null },
          ...this.statuses.map(s => ({ label: s.displayText, value: s.id }))
        ];
      }
    });
  }

  loadSources(): void {
    this.lookupService.getByTypeCode('LEAD_SOURCE').subscribe({
      next: (res) => {
        this.sources = res.data || [];
        this.sourceOptions = this.sources.map(s => ({ label: s.displayText, value: s.id }));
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
    this.newLead = {
      firstName: '',
      lastName: '',
      isPublic: false,
      doNotCall: false,
      doNotEmail: false
    };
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

  downloadTemplate(): void {
    this.leadService.downloadTemplate().subscribe({
      next: (blob) => this.downloadBlob(blob, 'EliteLeads_Import_Template.xlsx'),
      error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to download template' })
    });
  }

  exportLeads(): void {
    this.leadService.exportLeads({
      search: this.searchTerm || undefined,
      statusId: this.selectedStatusId || undefined
    }).subscribe({
      next: (blob) => this.downloadBlob(blob, `EliteLeads_Export_${new Date().toISOString().slice(0, 10)}.xlsx`),
      error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to export leads' })
    });
  }

  openImportDialog(): void {
    this.importFile = null;
    this.importResult = null;
    this.showImportDialog = true;
  }

  onImportFileSelect(event: any): void {
    this.importFile = event.files?.[0] || null;
  }

  importLeads(): void {
    if (!this.importFile) return;
    this.importing = true;
    this.importResult = null;
    this.leadService.importLeads(this.importFile).subscribe({
      next: (res) => {
        this.importing = false;
        this.importResult = res.data!;
        this.loadLeads();
        if (this.importResult.successCount > 0) {
          this.messageService.add({
            severity: 'success', summary: 'Import Complete',
            detail: `${this.importResult.successCount} leads imported`
          });
        }
      },
      error: (err) => {
        this.importing = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Import failed' });
      }
    });
  }

  private downloadBlob(blob: Blob, filename: string): void {
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    a.click();
    window.URL.revokeObjectURL(url);
  }
}
