import { Component, OnInit, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MultiSelectModule } from 'primeng/multiselect';
import { DatePickerModule } from 'primeng/datepicker';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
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
    SelectModule
  ],
  templateUrl: './lead-filters.component.html',
  styleUrls: ['./lead-filters.component.scss']
})
export class LeadFiltersComponent implements OnInit {
  @Output() filtersChanged = new EventEmitter<LeadFilters>();

  searchText: string = '';
  selectedStages: string[] = [];
  selectedOwner: string = '';
  startDate: Date | null = null;
  endDate: Date | null = null;
  selectedSource: string = '';

  pipelineStages: string[] = [];
  sources: string[] = [];
  owners: any[] = []; // Load from API in real implementation

  showFilters = false;

  constructor(private filterService: LeadFilterService) {}

  ngOnInit(): void {
    this.pipelineStages = this.filterService.getPipelineStages();
    this.sources = this.filterService.getSources();
    this.loadOwners();
  }

  loadOwners(): void {
    // TODO: Load from API - for now mock data
    this.owners = [
      { label: 'John Doe', value: 1 },
      { label: 'Jane Smith', value: 2 },
      { label: 'Bob Johnson', value: 3 }
    ];
  }

  applyFilters(): void {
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

  clearFilters(): void {
    this.searchText = '';
    this.selectedStages = [];
    this.selectedOwner = '';
    this.startDate = null;
    this.endDate = null;
    this.selectedSource = '';

    this.filterService.clearFilters();
    this.filtersChanged.emit({});
  }

  toggleFilters(): void {
    this.showFilters = !this.showFilters;
  }

  hasActiveFilters(): boolean {
    return this.filterService.hasActiveFilters();
  }
}
