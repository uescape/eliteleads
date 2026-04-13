import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged, takeUntil } from 'rxjs';
import { MessageService, ConfirmationService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { DialogModule } from 'primeng/dialog';
import { DatePickerModule } from 'primeng/datepicker';
import { PaginatorModule } from 'primeng/paginator';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { MarketplaceService } from '../../../../core/services/marketplace.service';
import { MarketplaceListing, MarketplaceFilter, CreditBalance } from '../../../../core/models/marketplace.model';

@Component({
  selector: 'app-live-listings',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    ButtonModule, InputTextModule, DialogModule, DatePickerModule,
    PaginatorModule, TagModule, ToastModule, ConfirmDialogModule,
    SkeletonModule, TooltipModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './live-listings.component.html',
  styleUrl: './live-listings.component.scss'
})
export class LiveListingsComponent implements OnInit, OnDestroy {
  listings: MarketplaceListing[] = [];
  loading = true;
  totalRecords = 0;
  readonly pageSize = 20;
  currentPage = 1;

  searchText = '';
  private search$ = new Subject<string>();

  // Active filter chips
  activeFilters: { key: string; label: string; value: string }[] = [];

  // Advanced filter dialog
  showFilterDialog = false;
  filterForm: MarketplaceFilter = {};
  filterFromDate: Date | null = null;
  filterToDate: Date | null = null;

  // Credit balance
  creditBalance: number | null = null;

  // Acquiring state
  acquiringId: number | null = null;

  private destroy$ = new Subject<void>();

  constructor(
    private marketplaceService: MarketplaceService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService
  ) {}

  ngOnInit(): void {
    this.loadCreditBalance();
    this.loadListings();

    this.search$
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntil(this.destroy$))
      .subscribe(() => {
        this.currentPage = 1;
        this.loadListings();
      });
  }

  onSearchChange(): void {
    this.search$.next(this.searchText);
  }

  loadListings(): void {
    this.loading = true;
    const appliedFilter = this.buildFilterObject();

    this.marketplaceService.getListings({
      search: this.searchText || undefined,
      page: this.currentPage,
      pageSize: this.pageSize,
      filters: Object.keys(appliedFilter).length > 0 ? appliedFilter : null
    }).pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.listings = res.data.items;
          this.totalRecords = res.data.totalCount;
        }
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load listings' });
        this.loading = false;
      }
    });
  }

  loadCreditBalance(): void {
    this.marketplaceService.getCreditBalance()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) this.creditBalance = res.data.balance;
        },
        error: () => {}
      });
  }

  onPageChange(event: any): void {
    this.currentPage = Math.floor((event.first ?? 0) / (event.rows ?? this.pageSize)) + 1;
    this.loadListings();
  }

  openFilterDialog(): void {
    this.showFilterDialog = true;
  }

  applyFilters(): void {
    this.filterForm.publishedFrom = this.filterFromDate?.toISOString() ?? null;
    this.filterForm.publishedTo   = this.filterToDate?.toISOString() ?? null;
    this.buildActiveChips();
    this.showFilterDialog = false;
    this.currentPage = 1;
    this.loadListings();
  }

  resetFilters(): void {
    this.filterForm = {};
    this.filterFromDate = null;
    this.filterToDate = null;
    this.activeFilters = [];
    this.currentPage = 1;
    this.loadListings();
  }

  removeFilter(key: string): void {
    (this.filterForm as any)[key] = null;
    if (key === 'publishedFrom') this.filterFromDate = null;
    if (key === 'publishedTo')   this.filterToDate   = null;
    this.buildActiveChips();
    this.currentPage = 1;
    this.loadListings();
  }

  private buildActiveChips(): void {
    const chips: { key: string; label: string; value: string }[] = [];
    if (this.filterForm.firstName)    chips.push({ key: 'firstName',    label: 'First Name', value: this.filterForm.firstName });
    if (this.filterForm.lastName)     chips.push({ key: 'lastName',     label: 'Last Name',  value: this.filterForm.lastName });
    if (this.filterForm.title)        chips.push({ key: 'title',        label: 'Title',      value: this.filterForm.title });
    if (this.filterForm.company)      chips.push({ key: 'company',      label: 'Company',    value: this.filterForm.company });
    if (this.filterForm.publishedFrom) chips.push({ key: 'publishedFrom', label: 'From', value: new Date(this.filterForm.publishedFrom).toLocaleDateString() });
    if (this.filterForm.publishedTo)   chips.push({ key: 'publishedTo',   label: 'To',   value: new Date(this.filterForm.publishedTo).toLocaleDateString() });
    this.activeFilters = chips;
  }

  private buildFilterObject(): MarketplaceFilter {
    const f: MarketplaceFilter = {};
    if (this.filterForm.firstName)     f.firstName    = this.filterForm.firstName;
    if (this.filterForm.lastName)      f.lastName     = this.filterForm.lastName;
    if (this.filterForm.title)         f.title        = this.filterForm.title;
    if (this.filterForm.company)       f.company      = this.filterForm.company;
    if (this.filterForm.publishedFrom) f.publishedFrom = this.filterForm.publishedFrom;
    if (this.filterForm.publishedTo)   f.publishedTo   = this.filterForm.publishedTo;
    return f;
  }

  confirmAcquire(listing: MarketplaceListing): void {
    this.confirmationService.confirm({
      message: `This will deduct ${listing.costInCredits} credits. Continue?`,
      header: 'Acquire Lead',
      icon: 'pi pi-shopping-cart',
      accept: () => this.doAcquire(listing)
    });
  }

  private doAcquire(listing: MarketplaceListing): void {
    this.acquiringId = listing.leadId;
    this.marketplaceService.acquireLead(listing.leadId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            const item = this.listings.find(l => l.leadId === listing.leadId);
            if (item) item.isAcquired = true;
            if (this.creditBalance !== null) this.creditBalance -= listing.costInCredits;
            this.messageService.add({ severity: 'success', summary: 'Acquired', detail: `${listing.maskedName} added to your pipeline` });
          } else {
            this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message ?? 'Could not acquire lead' });
          }
          this.acquiringId = null;
        },
        error: err => {
          const msg = err?.error?.message ?? 'Could not acquire lead';
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: msg });
          this.acquiringId = null;
        }
      });
  }

  getAvatarLetter(name: string): string {
    return name?.charAt(0)?.toUpperCase() ?? '?';
  }

  getAvatarColor(name: string): string {
    const colors = ['#cba6f7', '#89b4fa', '#a6e3a1', '#fab387', '#f38ba8', '#94e2d5'];
    const idx = (name?.charCodeAt(0) ?? 0) % colors.length;
    return colors[idx];
  }

  timeAgo(dateStr: string | null): string {
    if (!dateStr) return '';
    const diff = Date.now() - new Date(dateStr).getTime();
    const days = Math.floor(diff / 86400000);
    if (days === 0) return 'today';
    if (days === 1) return '1 day ago';
    if (days < 7) return `${days} days ago`;
    if (days < 30) return `${Math.floor(days / 7)} weeks ago`;
    return `${Math.floor(days / 30)} months ago`;
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
