import { Component, OnInit, OnDestroy } from '@angular/core';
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
import { Subject, switchMap, takeUntil, catchError, EMPTY } from 'rxjs';
import { LeadService } from '../../../../core/services/lead.service';
import { LookupService } from '../../../../core/services/lookup.service';
import { CompanyService } from '../../../../core/services/company.service';
import { Lead, CreateLeadRequest, ImportResult } from '../../../../core/models/lead.model';
import { Lookup } from '../../../../core/models/lookup.model';
import { LeadFiltersComponent } from '../lead-filters/lead-filters.component';
import { LeadFilters } from '../../../../shared/services/lead-filter.service';
import { LeadQuickViewComponent } from '../../../../shared/components/lead-quick-view/lead-quick-view.component';
import { MemberQuickViewComponent } from '../../../../shared/components/member-quick-view/member-quick-view.component';
import { NoteQuickAddComponent } from '../../../../shared/components/note-quick-add/note-quick-add.component';
import { AuthService } from '../../../../core/services/auth.service';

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
    LeadFiltersComponent,
    LeadQuickViewComponent,
    MemberQuickViewComponent,
    NoteQuickAddComponent
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './lead-list.component.html',
  styleUrl: './lead-list.component.scss'
})
export class LeadListComponent implements OnInit, OnDestroy {
  leads: Lead[] = [];
  filteredLeads: Lead[] = [];
  totalRecords = 0;
  loading = true;
  rows = 20;
  first = 0;
  private page = 1;
  private currentFilters: LeadFilters = {};

  sources: Lookup[] = [];

  showCreateDialog = false;
  newLead: CreateLeadRequest = {
    firstName: '',
    lastName: '',
    isPublic: false,
    doNotCall: false,
    doNotEmail: false
  };
  sourceOptions: { label: string; value: number }[] = [];
  companyOptions: { label: string; value: number }[] = [];
  createError = '';
  private companiesLoaded = false;

  leadRatingOptions = [
    { label: 'Cold', value: 'Cold' },
    { label: 'Warm', value: 'Warm' },
    { label: 'Hot', value: 'Hot' }
  ];

  showImportDialog = false;
  importFile: File | null = null;
  importing = false;
  importResult: ImportResult | null = null;

  private loadTrigger$ = new Subject<void>();
  private destroy$ = new Subject<void>();

  // Quick-view state
  quickViewLeadId: number | null = null;
  quickViewLeadVisible = false;
  noteLeadId: number | null = null;
  noteLeadName = '';
  noteVisible = false;

  canManage = false;
  canCreate = false;

  // Bulk selection
  selectedLeads: Lead[] = [];
  showBulkStatusDialog = false;
  bulkStatusId: number | null = null;
  statusOptions: { label: string; value: number }[] = [];

  constructor(
    private leadService: LeadService,
    private lookupService: LookupService,
    private companyService: CompanyService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService,
    private authService: AuthService,
  ) {
    const roles = this.authService.getUserRoles();
    this.canManage = roles.some(r => ['Admin', 'Sales Manager', 'SuperAdmin'].includes(r));
    this.canCreate = roles.some(r => ['Admin', 'Sales Manager', 'Sales Rep', 'SuperAdmin'].includes(r));
  }

  ngOnInit(): void {
    this.loadTrigger$
      .pipe(
        switchMap(() => {
          this.loading = true;
          const params = {
            search:     this.currentFilters.searchText || undefined,
            statusId:   this.currentFilters.statusId   ?? undefined,
            ownerId:    this.currentFilters.ownerId    ?? undefined,
            sourceId:   this.currentFilters.sourceId   ?? undefined,
            leadRating: this.currentFilters.leadRating?.join(',') || undefined,
            country:    this.currentFilters.country    || undefined,
            industry:   this.currentFilters.industry   || undefined,
            minScore:   this.currentFilters.minScore   ?? undefined,
            maxScore:   this.currentFilters.maxScore   ?? undefined,
            doNotCall:  this.currentFilters.doNotCall  ?? undefined,
            doNotEmail: this.currentFilters.doNotEmail ?? undefined,
            page:       this.page,
            pageSize:   this.rows,
            sortDesc:   true,
          };
          return this.leadService.search(params).pipe(
            catchError(() => {
              this.loading = false;
              this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leads' });
              return EMPTY;
            })
          );
        }),
        takeUntil(this.destroy$)
      )
      .subscribe({
        next: (res) => {
          this.leads = res.data?.items || [];
          this.filteredLeads = this.leads;
          this.totalRecords = res.data?.totalCount || 0;
          this.loading = false;
        }
      });

    this.loadSources();
    this.loadStatuses();
    this.loadLeads(); // Trigger initial load — don't depend solely on onLazyLoad
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadLeads(): void {
    this.loadTrigger$.next();
  }

  onFiltersChanged(filters: LeadFilters): void {
    this.currentFilters = filters;
    this.page = 1;
    this.first = 0;
    this.loadLeads();
  }

  onPageChange(event: any): void {
    const rows = event.rows > 0 ? event.rows : this.rows;
    this.first = event.first ?? 0;
    this.rows = rows;
    this.page = Math.floor(this.first / this.rows) + 1;
    this.loadLeads();
  }

  loadSources(): void {
    this.lookupService.getByTypeCode('LEAD_SOURCE').subscribe({
      next: (res) => {
        this.sources = res.data || [];
        this.sourceOptions = this.sources.map(s => ({ label: s.displayText, value: s.id }));
      }
    });
  }

  loadStatuses(): void {
    this.lookupService.getByTypeCode('LEAD_STATUS').subscribe({
      next: (res) => {
        this.statusOptions = (res.data || []).map(s => ({ label: s.displayText, value: s.id }));
      }
    });
  }

  // ── Bulk actions ───────────────────────────────────────────────────────────

  confirmBulkDelete(): void {
    this.confirmationService.confirm({
      message: `Delete ${this.selectedLeads.length} selected lead(s)? This cannot be undone.`,
      header: 'Confirm Bulk Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        const ids = this.selectedLeads.map(l => l.leadId);
        this.leadService.bulkDelete({ leadIds: ids }).subscribe({
          next: res => {
            this.selectedLeads = [];
            this.loadLeads();
            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: res.message });
          },
          error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Bulk delete failed.' })
        });
      }
    });
  }

  openBulkStatusDialog(): void {
    this.bulkStatusId = null;
    this.showBulkStatusDialog = true;
  }

  applyBulkStatus(): void {
    if (!this.bulkStatusId) return;
    const ids = this.selectedLeads.map(l => l.leadId);
    this.leadService.bulkStatusChange({ leadIds: ids, statusId: this.bulkStatusId }).subscribe({
      next: res => {
        this.showBulkStatusDialog = false;
        this.selectedLeads = [];
        this.loadLeads();
        this.messageService.add({ severity: 'success', summary: 'Updated', detail: res.message });
      },
      error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Status change failed.' })
    });
  }

  get hasActiveFilters(): boolean {
    const f = this.currentFilters;
    return !!(f.searchText || f.statusId || f.ownerId || f.sourceId ||
              f.leadRating?.length || f.country || f.industry ||
              f.minScore != null || f.maxScore != null ||
              f.startDate || f.endDate);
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
    if (!this.companiesLoaded) {
      this.loadCompanies();
    }
  }

  private loadCompanies(): void {
    this.companyService.search({ page: 1, pageSize: 200 }).subscribe({
      next: (res) => {
        this.companyOptions = (res.data?.items || []).map(c => ({ label: c.companyName, value: c.companyId }));
        this.companiesLoaded = true;
      }
    });
  }

  createLead(): void {
    this.createError = '';

    if (!this.newLead.firstName?.trim()) {
      this.createError = 'First name is required.';
      return;
    }
    if (!this.newLead.lastName?.trim()) {
      this.createError = 'Last name is required.';
      return;
    }
    if (this.newLead.email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(this.newLead.email)) {
      this.createError = 'Please enter a valid email address.';
      return;
    }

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
      case 'new':       return 'info';
      case 'contacted': return 'warn';
      case 'qualified': return 'success';
      case 'lost':      return 'danger';
      default:          return 'secondary';
    }
  }

  openLeadQuickView(leadId: number): void {
    this.quickViewLeadId = leadId;
    this.quickViewLeadVisible = true;
  }

  openNotePanel(lead: Lead): void {
    this.noteLeadId = lead.leadId;
    this.noteLeadName = `${lead.firstName} ${lead.lastName}`;
    this.noteVisible = true;
  }

  downloadTemplate(): void {
    this.leadService.downloadTemplate().subscribe({
      next: (blob) => this.downloadBlob(blob, 'EliteLeads_Import_Template.xlsx'),
      error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to download template' })
    });
  }

  exportLeads(): void {
    this.leadService.exportLeads({
      search:   this.currentFilters.searchText || undefined,
      statusId: this.currentFilters.statusId   ?? undefined,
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
