import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

export interface LeadFilters {
  searchText?: string;
  stages?: string[];
  owner?: string | number;
  startDate?: Date;
  endDate?: Date;
  source?: string | number;
  leadRating?: string[];
  country?: string;
  industry?: string;
  minScore?: number;
  maxScore?: number;
}

@Injectable({
  providedIn: 'root'
})
export class LeadFilterService {
  private filters$ = new BehaviorSubject<LeadFilters>({});
  private pipelineStages = ['New', 'Contacted', 'Qualified', 'Proposal', 'Negotiation', 'Won', 'Lost'];
  private sources = ['Website', 'Referral', 'Direct', 'Marketplace', 'Campaign'];

  constructor() {}

  getFilters(): Observable<LeadFilters> {
    return this.filters$.asObservable();
  }

  setFilters(filters: LeadFilters): void {
    this.filters$.next(filters);
  }

  updateFilter(key: keyof LeadFilters, value: any): void {
    const current = this.filters$.value;
    this.filters$.next({ ...current, [key]: value });
  }

  clearFilters(): void {
    this.filters$.next({});
  }

  getPipelineStages(): string[] {
    return this.pipelineStages;
  }

  getSources(): string[] {
    return this.sources;
  }

  hasActiveFilters(): boolean {
    const filters = this.filters$.value;
    return Object.keys(filters).some(key => filters[key as keyof LeadFilters] !== undefined && filters[key as keyof LeadFilters] !== '');
  }
}
