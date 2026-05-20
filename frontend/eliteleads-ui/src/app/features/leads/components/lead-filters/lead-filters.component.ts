import { Component, OnInit, OnDestroy, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, takeUntil, forkJoin } from 'rxjs';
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
import { CheckboxModule } from 'primeng/checkbox';
import { LeadFilterService, LeadFilters } from '../../../../shared/services/lead-filter.service';
import { LookupService } from '../../../../core/services/lookup.service';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../../environments/environment';

interface DropdownOption { label: string; value: number; }

@Component({
  selector: 'app-lead-filters',
  standalone: true,
  imports: [
    CommonModule, FormsModule, MultiSelectModule, DatePickerModule,
    InputTextModule, ButtonModule, SelectModule, DialogModule,
    ChipModule, IconFieldModule, InputIconModule, BadgeModule, CheckboxModule
  ],
  templateUrl: './lead-filters.component.html',
  styleUrls: ['./lead-filters.component.scss']
})
export class LeadFiltersComponent implements OnInit, OnDestroy {
  @Output() filtersChanged = new EventEmitter<LeadFilters>();

  searchText = '';
  showFiltersDialog = false;

  // Options loaded from API
  statusOptions: DropdownOption[] = [];
  sourceOptions: DropdownOption[] = [];
  ownerOptions: DropdownOption[] = [];
  readonly leadRatingOptions = ['Cold', 'Warm', 'Hot'];

  // Dialog working copies (committed on Apply only)
  dlgStatusIds: number[] = [];
  dlgOwnerId: number | null = null;
  dlgSourceId: number | null = null;
  dlgLeadRating: string[] = [];
  dlgCountry = '';
  dlgIndustry = '';
  dlgMinScore: number | null = null;
  dlgMaxScore: number | null = null;
  dlgDoNotCall = false;
  dlgDoNotEmail = false;
  dlgDateRange: (Date | null)[] = [];

  // Applied filter values
  selectedStatusIds: number[] = [];
  selectedOwnerId: number | null = null;
  selectedSourceId: number | null = null;
  selectedLeadRating: string[] = [];
  selectedCountry = '';
  selectedIndustry = '';
  selectedMinScore: number | null = null;
  selectedMaxScore: number | null = null;
  selectedDoNotCall = false;
  selectedDoNotEmail = false;
  startDate: Date | null = null;
  endDate: Date | null = null;

  private searchSubject = new Subject<string>();
  private destroy$ = new Subject<void>();

  constructor(
    private filterService: LeadFilterService,
    private lookupService: LookupService,
    private http: HttpClient
  ) {}

  ngOnInit(): void {
    this.loadFilterOptions();
    this.searchSubject.pipe(debounceTime(400), takeUntil(this.destroy$))
      .subscribe(() => this.emitFilters());
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private loadFilterOptions(): void {
    forkJoin({
      statuses: this.lookupService.getByTypeCode('LEAD_STATUS'),
      sources:  this.lookupService.getByTypeCode('LEAD_SOURCE'),
      users:    this.http.get<any>(`${environment.apiUrl}/users`)
    }).subscribe({
      next: ({ statuses, sources, users }) => {
        this.statusOptions = (statuses.data || []).map((s: any) => ({ label: s.displayText, value: s.id }));
        this.sourceOptions = (sources.data  || []).map((s: any) => ({ label: s.displayText, value: s.id }));
        this.ownerOptions  = (users.data    || []).map((u: any) => ({ label: u.fullName || u.email, value: u.id }));
      },
      error: () => {}
    });
  }

  onSearchChange(): void { this.searchSubject.next(this.searchText); }

  openFiltersDialog(): void {
    this.dlgStatusIds  = [...this.selectedStatusIds];
    this.dlgOwnerId    = this.selectedOwnerId;
    this.dlgSourceId   = this.selectedSourceId;
    this.dlgLeadRating = [...this.selectedLeadRating];
    this.dlgCountry    = this.selectedCountry;
    this.dlgIndustry   = this.selectedIndustry;
    this.dlgMinScore   = this.selectedMinScore;
    this.dlgMaxScore   = this.selectedMaxScore;
    this.dlgDoNotCall  = this.selectedDoNotCall;
    this.dlgDoNotEmail = this.selectedDoNotEmail;
    this.dlgDateRange  = (this.startDate || this.endDate) ? [this.startDate, this.endDate] : [];
    this.showFiltersDialog = true;
  }

  applyAndClose(): void {
    this.selectedStatusIds  = [...this.dlgStatusIds];
    this.selectedOwnerId    = this.dlgOwnerId;
    this.selectedSourceId   = this.dlgSourceId;
    this.selectedLeadRating = [...this.dlgLeadRating];
    this.selectedCountry    = this.dlgCountry;
    this.selectedIndustry   = this.dlgIndustry;
    this.selectedMinScore   = this.dlgMinScore;
    this.selectedMaxScore   = this.dlgMaxScore;
    this.selectedDoNotCall  = this.dlgDoNotCall;
    this.selectedDoNotEmail = this.dlgDoNotEmail;
    this.startDate = this.dlgDateRange?.[0] ?? null;
    this.endDate   = this.dlgDateRange?.[1] ?? null;
    this.showFiltersDialog = false;
    this.emitFilters();
  }

  resetDialog(): void {
    this.dlgStatusIds = []; this.dlgOwnerId = null; this.dlgSourceId = null;
    this.dlgLeadRating = []; this.dlgCountry = ''; this.dlgIndustry = '';
    this.dlgMinScore = null; this.dlgMaxScore = null;
    this.dlgDoNotCall = false; this.dlgDoNotEmail = false; this.dlgDateRange = [];
  }

  clearFilter(type: string): void {
    switch (type) {
      case 'status':   this.selectedStatusIds = []; break;
      case 'owner':    this.selectedOwnerId = null; break;
      case 'source':   this.selectedSourceId = null; break;
      case 'rating':   this.selectedLeadRating = []; break;
      case 'country':  this.selectedCountry = ''; break;
      case 'industry': this.selectedIndustry = ''; break;
      case 'score':    this.selectedMinScore = null; this.selectedMaxScore = null; break;
      case 'contact':  this.selectedDoNotCall = false; this.selectedDoNotEmail = false; break;
      case 'dates':    this.startDate = null; this.endDate = null; break;
    }
    this.emitFilters();
  }

  clearFilters(): void {
    this.selectedStatusIds = []; this.selectedOwnerId = null; this.selectedSourceId = null;
    this.selectedLeadRating = []; this.selectedCountry = ''; this.selectedIndustry = '';
    this.selectedMinScore = null; this.selectedMaxScore = null;
    this.selectedDoNotCall = false; this.selectedDoNotEmail = false;
    this.startDate = null; this.endDate = null;
    this.filterService.clearFilters();
    this.filtersChanged.emit({});
  }

  hasActiveFilters(): boolean { return this.activeFilterCount > 0; }

  get activeFilterCount(): number {
    let n = 0;
    if (this.selectedStatusIds.length)              n++;
    if (this.selectedOwnerId)                       n++;
    if (this.selectedSourceId)                      n++;
    if (this.selectedLeadRating.length)             n++;
    if (this.selectedCountry)                       n++;
    if (this.selectedIndustry)                      n++;
    if (this.selectedMinScore != null || this.selectedMaxScore != null) n++;
    if (this.selectedDoNotCall || this.selectedDoNotEmail)              n++;
    if (this.startDate || this.endDate)             n++;
    return n;
  }

  getLabel(options: DropdownOption[], value: number | null): string {
    return options.find(o => o.value === value)?.label ?? String(value);
  }

  getStatusLabels(): string {
    return this.selectedStatusIds.map(id => this.getLabel(this.statusOptions, id)).join(', ');
  }

  getDateRangeLabel(): string {
    const fmt = (d: Date) => d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
    if (this.startDate && this.endDate) return `${fmt(this.startDate)} – ${fmt(this.endDate)}`;
    if (this.startDate) return `From ${fmt(this.startDate)}`;
    if (this.endDate) return `To ${fmt(this.endDate)}`;
    return '';
  }

  getContactRestrictionLabel(): string {
    if (this.selectedDoNotCall && this.selectedDoNotEmail) return 'No Call & No Email';
    if (this.selectedDoNotCall) return 'Do Not Call';
    if (this.selectedDoNotEmail) return 'Do Not Email';
    return '';
  }

  private emitFilters(): void {
    const filters: LeadFilters = {
      searchText: this.searchText || undefined,
      statusId:   this.selectedStatusIds[0] ?? undefined,
      ownerId:    this.selectedOwnerId    ?? undefined,
      sourceId:   this.selectedSourceId   ?? undefined,
      leadRating: this.selectedLeadRating.length ? this.selectedLeadRating : undefined,
      country:    this.selectedCountry    || undefined,
      industry:   this.selectedIndustry   || undefined,
      minScore:   this.selectedMinScore   ?? undefined,
      maxScore:   this.selectedMaxScore   ?? undefined,
      doNotCall:  this.selectedDoNotCall  || undefined,
      doNotEmail: this.selectedDoNotEmail || undefined,
      startDate:  this.startDate          ?? undefined,
      endDate:    this.endDate            ?? undefined,
    };
    this.filterService.setFilters(filters);
    this.filtersChanged.emit(filters);
  }
}
