import { Component, OnInit, OnDestroy, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, takeUntil } from 'rxjs';
import { MultiSelectModule } from 'primeng/multiselect';
import { DatePickerModule } from 'primeng/datepicker';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { ChipModule } from 'primeng/chip';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { BadgeModule } from 'primeng/badge';
import { LeadFilterService, LeadFilters } from '../../../../shared/services/lead-filter.service';

@Component({
  selector: 'app-lead-filters',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MultiSelectModule,
    DatePickerModule,
    InputTextModule,
    ButtonModule,
    SelectModule,
    DialogModule,
    ChipModule,
    IconFieldModule,
    InputIconModule,
    BadgeModule
  ],
  templateUrl: './lead-filters.component.html',
  styleUrls: ['./lead-filters.component.scss']
})
export class LeadFiltersComponent implements OnInit, OnDestroy {
  @Output() filtersChanged = new EventEmitter<LeadFilters>();

  searchText = '';
  showFiltersDialog = false;

  // Dialog working copies (only committed on Apply)
  dialogStages: string[] = [];
  dialogOwner: any = null;
  dialogSource = '';
  dialogDateRange: (Date | null)[] = [];

  // Applied filter values
  selectedStages: string[] = [];
  selectedOwner: any = null;
  selectedSource = '';
  startDate: Date | null = null;
  endDate: Date | null = null;

  // Dialog working copies for new filters
  dialogLeadRating: string[] = [];
  dialogCountry = '';
  dialogIndustry = '';
  dialogMinScore: number | null = null;
  dialogMaxScore: number | null = null;

  // Applied values for new filters
  selectedLeadRating: string[] = [];
  selectedCountry = '';
  selectedIndustry = '';
  selectedMinScore: number | null = null;
  selectedMaxScore: number | null = null;

  leadRatingOptions = ['Cold', 'Warm', 'Hot'];

  pipelineStages: string[] = [];
  sources: string[] = [];
  owners: any[] = [];

  private searchSubject = new Subject<string>();
  private destroy$ = new Subject<void>();

  constructor(private filterService: LeadFilterService) {}

  ngOnInit(): void {
    this.pipelineStages = this.filterService.getPipelineStages();
    this.sources = this.filterService.getSources();
    this.loadOwners();

    this.searchSubject.pipe(
      debounceTime(400),
      takeUntil(this.destroy$)
    ).subscribe(() => this.emitFilters());
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadOwners(): void {
    this.owners = [
      { label: 'John Doe', value: 1 },
      { label: 'Jane Smith', value: 2 },
      { label: 'Bob Johnson', value: 3 }
    ];
  }

  onSearchChange(): void {
    this.searchSubject.next(this.searchText);
  }

  openFiltersDialog(): void {
    this.dialogStages = [...this.selectedStages];
    this.dialogOwner = this.selectedOwner;
    this.dialogSource = this.selectedSource;
    this.dialogDateRange = (this.startDate || this.endDate)
      ? [this.startDate, this.endDate]
      : [];
    this.dialogLeadRating = [...this.selectedLeadRating];
    this.dialogCountry = this.selectedCountry;
    this.dialogIndustry = this.selectedIndustry;
    this.dialogMinScore = this.selectedMinScore;
    this.dialogMaxScore = this.selectedMaxScore;
    this.showFiltersDialog = true;
  }

  applyAndClose(): void {
    this.selectedStages = [...this.dialogStages];
    this.selectedOwner = this.dialogOwner;
    this.selectedSource = this.dialogSource;
    this.startDate = this.dialogDateRange?.[0] ?? null;
    this.endDate   = this.dialogDateRange?.[1] ?? null;
    this.selectedLeadRating = [...this.dialogLeadRating];
    this.selectedCountry = this.dialogCountry;
    this.selectedIndustry = this.dialogIndustry;
    this.selectedMinScore = this.dialogMinScore;
    this.selectedMaxScore = this.dialogMaxScore;
    this.showFiltersDialog = false;
    this.emitFilters();
  }

  clearFiltersInDialog(): void {
    this.dialogStages = [];
    this.dialogOwner = null;
    this.dialogSource = '';
    this.dialogDateRange = [];
    this.dialogLeadRating = [];
    this.dialogCountry = '';
    this.dialogIndustry = '';
    this.dialogMinScore = null;
    this.dialogMaxScore = null;
  }

  clearFilter(type: 'stages' | 'owner' | 'source' | 'dates' | 'rating' | 'country' | 'industry' | 'score'): void {
    switch (type) {
      case 'stages': this.selectedStages = []; break;
      case 'owner': this.selectedOwner = null; break;
      case 'source': this.selectedSource = ''; break;
      case 'dates': this.startDate = null; this.endDate = null; break;
      case 'rating': this.selectedLeadRating = []; break;
      case 'country': this.selectedCountry = ''; break;
      case 'industry': this.selectedIndustry = ''; break;
      case 'score': this.selectedMinScore = null; this.selectedMaxScore = null; break;
    }
    this.emitFilters();
  }

  clearFilters(): void {
    this.selectedStages = [];
    this.selectedOwner = null;
    this.selectedSource = '';
    this.startDate = null;
    this.endDate = null;
    this.selectedLeadRating = [];
    this.selectedCountry = '';
    this.selectedIndustry = '';
    this.selectedMinScore = null;
    this.selectedMaxScore = null;
    this.filterService.clearFilters();
    this.filtersChanged.emit({});
  }

  hasActiveFilters(): boolean {
    return this.selectedStages.length > 0
      || !!this.selectedOwner
      || !!this.selectedSource
      || !!this.startDate
      || !!this.endDate
      || this.selectedLeadRating.length > 0
      || !!this.selectedCountry
      || !!this.selectedIndustry
      || this.selectedMinScore != null
      || this.selectedMaxScore != null;
  }

  get activeFilterCount(): number {
    let count = 0;
    if (this.selectedStages.length > 0) count++;
    if (this.selectedOwner) count++;
    if (this.selectedSource) count++;
    if (this.startDate || this.endDate) count++;
    if (this.selectedLeadRating.length > 0) count++;
    if (this.selectedCountry) count++;
    if (this.selectedIndustry) count++;
    if (this.selectedMinScore != null || this.selectedMaxScore != null) count++;
    return count;
  }

  getOwnerLabel(value: any): string {
    return this.owners.find(o => o.value === value)?.label ?? String(value);
  }

  getDateRangeLabel(): string {
    const fmt = (d: Date) => d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
    if (this.startDate && this.endDate) return `${fmt(this.startDate)} – ${fmt(this.endDate)}`;
    if (this.startDate) return `From ${fmt(this.startDate)}`;
    if (this.endDate) return `To ${fmt(this.endDate)}`;
    return '';
  }

  private emitFilters(): void {
    const filters: LeadFilters = {
      searchText: this.searchText || undefined,
      stages: this.selectedStages.length > 0 ? this.selectedStages : undefined,
      owner: this.selectedOwner || undefined,
      startDate: this.startDate || undefined,
      endDate: this.endDate || undefined,
      source: this.selectedSource || undefined,
      leadRating: this.selectedLeadRating.length > 0 ? this.selectedLeadRating : undefined,
      country: this.selectedCountry || undefined,
      industry: this.selectedIndustry || undefined,
      minScore: this.selectedMinScore ?? undefined,
      maxScore: this.selectedMaxScore ?? undefined
    };
    this.filterService.setFilters(filters);
    this.filtersChanged.emit(filters);
  }
}
