import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

export interface Breadcrumb {
  label: string;
  url?: string;
  icon?: string;
}

@Injectable({
  providedIn: 'root'
})
export class BreadcrumbService {
  private breadcrumbs$ = new BehaviorSubject<Breadcrumb[]>([
    { label: 'Home', url: '/insights/dashboard', icon: 'pi pi-home' }
  ]);

  constructor() {}

  getBreadcrumbs(): Observable<Breadcrumb[]> {
    return this.breadcrumbs$.asObservable();
  }

  setBreadcrumbs(breadcrumbs: Breadcrumb[]): void {
    // Always include Home as first breadcrumb
    const withHome = [
      { label: 'Home', url: '/insights/dashboard', icon: 'pi pi-home' },
      ...breadcrumbs
    ];
    this.breadcrumbs$.next(withHome);
  }

  reset(): void {
    this.breadcrumbs$.next([
      { label: 'Home', url: '/insights/dashboard', icon: 'pi pi-home' }
    ]);
  }
}
