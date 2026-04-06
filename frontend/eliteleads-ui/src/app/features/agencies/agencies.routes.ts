import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const AGENCIES_ROUTES: Routes = [
  {
    path: 'dashboard',
    loadComponent: () => import('./components/agency-dashboard/agency-dashboard.component').then(m => m.AgencyDashboardComponent)
  },
  {
    path: 'directory',
    loadComponent: () => import('../companies/components/company-list/company-list.component').then(m => m.CompanyListComponent)
  },
  {
    path: 'commissions',
    component: ComingSoonComponent,
    data: { title: 'Commission Manager' }
  },
  {
    path: 'payouts',
    component: ComingSoonComponent,
    data: { title: 'Payout Records' }
  },
  { path: '', redirectTo: 'directory', pathMatch: 'full' }
];
