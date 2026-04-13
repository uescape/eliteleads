import { Routes } from '@angular/router';

export const INSIGHTS_ROUTES: Routes = [
  {
    path: 'dashboard',
    loadComponent: () => import('../dashboard/components/dashboard/dashboard.component').then(m => m.DashboardComponent)
  },
  {
    path: 'agency-performance',
    loadComponent: () => import('./components/agency-performance/agency-performance.component').then(m => m.AgencyPerformanceComponent)
  },
  {
    path: 'lead-velocity',
    loadComponent: () => import('./components/lead-velocity/lead-velocity.component').then(m => m.LeadVelocityComponent)
  },
  {
    path: 'conversion-reports',
    loadComponent: () => import('./components/conversion-reports/conversion-reports.component').then(m => m.ConversionReportsComponent)
  },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
];
