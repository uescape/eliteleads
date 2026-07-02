import { Routes } from '@angular/router';

export const AGENCIES_ROUTES: Routes = [
  {
    path: 'dashboard',
    loadComponent: () => import('./components/agency-dashboard/agency-dashboard.component').then(m => m.AgencyDashboardComponent),
    data: { breadcrumbs: [{ label: 'Dashboard' }] }
  },
  {
    path: 'directory',
    loadComponent: () => import('../companies/components/company-list/company-list.component').then(m => m.CompanyListComponent),
    data: { breadcrumbs: [{ label: 'Directory' }] }
  },
  {
    path: 'commissions',
    loadComponent: () => import('./components/commission-manager/commission-manager.component').then(m => m.CommissionManagerComponent),
    data: { title: 'Commission Manager', breadcrumbs: [{ label: 'Commissions' }] }
  },
  {
    path: 'payouts',
    loadComponent: () => import('./components/payout-records/payout-records.component').then(m => m.PayoutRecordsComponent),
    data: { title: 'Payout Records', breadcrumbs: [{ label: 'Payouts' }] }
  },
  {
    path: 'settings',
    loadComponent: () => import('./components/agency-settings/agency-settings.component').then(m => m.AgencySettingsComponent),
    data: { title: 'Agency Settings', breadcrumbs: [{ label: 'Settings' }] }
  },
  {
    path: 'members',
    loadComponent: () => import('./components/agency-members/agency-members.component').then(m => m.AgencyMembersComponent),
    data: { title: 'Agency Members', breadcrumbs: [{ label: 'Members' }] }
  },
  { path: '', redirectTo: 'directory', pathMatch: 'full' }
];
