import { Routes } from '@angular/router';

export const LEADS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./components/lead-list/lead-list.component').then(m => m.LeadListComponent)
  },
  {
    path: 'inbox',
    loadComponent: () =>
      import('./components/unassigned-leads/unassigned-leads.component').then(m => m.UnassignedLeadsComponent)
  }
];
