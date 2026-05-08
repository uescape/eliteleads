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
  dialogStartDate: Date | null = null;
  dialogEndDate: Date | null = null;

  // Applied filter values
  selectedStages: string[] = [];
  selectedOwner: any = null;
  selectedSource = '';
  startDate: Date | null = null;
  endDate: Date | null = null;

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
    this.dialogStartDate = this.startDate;
    this.dialogEndDate = this.endDate;
    this.showFiltersDialog = true;
  }

  applyAndClose(): void {
    this.selectedStages = [...this.dialogStages];
    this.selectedOwner = this.dialogOwner;
    this.selectedSource = this.dialogSource;
    this.startDate = this.dialogStartDate;
    this.endDate = this.dialogEndDate;
    this.showFiltersDialog = false;
    this.emitFilters();
  }

  clearFiltersInDialog(): void {
    this.dialogStages = [];
    this.dialogOwner = null;
    this.dialogSource = '';
    this.dialogStartDate = null;
    this.dialogEndDate = null;
  }

  clearFilter(type: 'stages' | 'owner' | 'source' | 'dates'): void {
    switch (type) {
      case 'stages': this.selectedStages = []; break;
      case 'owner': this.selectedOwner = null; break;
      case 'source': this.selectedSource = ''; break;
      case 'dates': this.startDate = null; this.endDate = null; break;
    }
    this.emitFilters();
  }

  clearFilters(): void {
    this.selectedStages = [];
    this.selectedOwner = null;
    this.selectedSource = '';
    this.startDate = null;
    this.endDate = null;
    this.filterService.clearFilters();
    this.filtersChanged.emit({});
  }

  hasActiveFilters(): boolean {
    return this.selectedStages.length > 0
      || !!this.selectedOwner
      || !!this.selectedSource
      || !!this.startDate
      || !!this.endDate;
  }

  get activeFilterCount(): number {
    let count = 0;
    if (this.selectedStages.length > 0) count++;
    if (this.selectedOwner) count++;
    if (this.selectedSource) count++;
    if (this.startDate || this.endDate) count++;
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
      source: this.selectedSource || undefined
    };
    this.filterService.setFilters(filters);
    this.filtersChanged.emit(filters);
  }
}
