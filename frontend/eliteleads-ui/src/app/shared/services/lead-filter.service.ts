import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

export interface LeadFilters {
  searchText?: string;
  statusId?: number;
  ownerId?: number;
  sourceId?: number;
  leadRating?: string[];
  country?: string;
  industry?: string;
  minScore?: number;
  maxScore?: number;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  startDate?: Date;
  endDate?: Date;
}

@Injectable({ providedIn: 'root' })
export class LeadFilterService {
  private filters$ = new BehaviorSubject<LeadFilters>({});

  getFilters(): Observable<LeadFilters> {
    return this.filters$.asObservable();
  }

  setFilters(filters: LeadFilters): void {
    this.filters$.next(filters);
  }

  clearFilters(): void {
    this.filters$.next({});
  }

  hasActiveFilters(): boolean {
    const f = this.filters$.value;
    return Object.values(f).some(v => v !== undefined && v !== '' && !(Array.isArray(v) && v.length === 0));
  }
}
