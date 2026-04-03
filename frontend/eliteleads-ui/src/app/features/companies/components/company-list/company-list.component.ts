import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { SelectModule } from 'primeng/select';
import { ConfirmationService, MessageService } from 'primeng/api';
import { CompanyService } from '../../../../core/services/company.service';
import { LookupService } from '../../../../core/services/lookup.service';
import { Company, CreateCompanyRequest } from '../../../../core/models/company.model';
import { Lookup } from '../../../../core/models/lookup.model';

@Component({
  selector: 'app-company-list',
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    InputTextModule,
    InputNumberModule,
    TagModule,
    DialogModule,
    TextareaModule,
    MessageModule,
    ToastModule,
    ConfirmDialogModule,
    SelectModule
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './company-list.component.html',
  styleUrl: './company-list.component.scss'
})
export class CompanyListComponent implements OnInit {
  companies: Company[] = [];
  totalRecords = 0;
  loading = true;
  rows = 20;
  page = 1;
  searchTerm = '';

  industries: Lookup[] = [];
  industryOptions: { label: string; value: string }[] = [];
  countryOptions: { label: string; value: string }[] = [];

  showCreateDialog = false;
  newCompany: CreateCompanyRequest = { companyName: '' };
  createError = '';

  constructor(
    private companyService: CompanyService,
    private lookupService: LookupService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadCompanies();
    this.loadLookups();
  }

  loadLookups(): void {
    this.lookupService.getByTypeCode('INDUSTRY').subscribe({
      next: (res) => {
        this.industries = res.data || [];
        this.industryOptions = this.industries.map(i => ({ label: i.displayText, value: i.displayText }));
      }
    });
    this.lookupService.getByTypeCode('COUNTRY').subscribe({
      next: (res) => {
        this.countryOptions = (res.data || []).map(c => ({ label: c.displayText, value: c.displayText }));
      }
    });
  }

  loadCompanies(): void {
    this.loading = true;
    this.companyService.search({
      search: this.searchTerm || undefined,
      page: this.page,
      pageSize: this.rows
    }).subscribe({
      next: (res) => {
        this.companies = res.data?.items || [];
        this.totalRecords = res.data?.totalCount || 0;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load companies' });
      }
    });
  }

  onSearch(): void {
    this.page = 1;
    this.loadCompanies();
  }

  onPageChange(event: any): void {
    this.page = Math.floor(event.first / event.rows) + 1;
    this.rows = event.rows;
    this.loadCompanies();
  }

  openCreateDialog(): void {
    this.newCompany = { companyName: '' };
    this.createError = '';
    this.showCreateDialog = true;
  }

  createCompany(): void {
    this.createError = '';
    this.companyService.create(this.newCompany).subscribe({
      next: (res) => {
        if (res.success) {
          this.showCreateDialog = false;
          this.loadCompanies();
          this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Company created' });
        } else {
          this.createError = res.message;
        }
      },
      error: (err) => {
        this.createError = err.error?.message || 'Failed to create company';
      }
    });
  }

  confirmDelete(company: Company): void {
    this.confirmationService.confirm({
      message: `Delete ${company.companyName}?`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.companyService.delete(company.companyId).subscribe({
          next: () => {
            this.loadCompanies();
            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Company removed' });
          }
        });
      }
    });
  }

  formatRevenue(value: number | undefined): string {
    if (value == null) return '-';
    return '$' + value.toLocaleString();
  }
}
