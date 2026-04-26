import { Routes } from '@angular/router';

export const INSIGHTS_ROUTES: Routes = [
  {
    path: 'dashboard',
    loadComponent: () => import('../dashboard/components/dashboard/dashboard.component').then(m => m.DashboardComponent),
    data: { breadcrumbs: [] }
  },
  {
    path: 'agency-performance',
    loadComponent: () => import('./components/agency-performance/agency-performance.component').then(m => m.AgencyPerformanceComponent),
    data: { breadcrumbs: [{ label: 'Agency Performance' }] }
  },
  {
    path: 'lead-velocity',
    loadComponent: () => import('./components/lead-velocity/lead-velocity.component').then(m => m.LeadVelocityComponent),
    data: { breadcrumbs: [{ label: 'Lead Velocity' }] }
  },
  {
    path: 'conversion-reports',
    loadComponent: () => import('./components/conversion-reports/conversion-reports.component').then(m => m.ConversionReportsComponent),
    data: { breadcrumbs: [{ label: 'Conversion Reports' }] }
  },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
];
