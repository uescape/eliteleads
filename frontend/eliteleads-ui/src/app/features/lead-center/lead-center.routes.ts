import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const LEAD_CENTER_ROUTES: Routes = [
  {
    path: 'search',
    loadComponent: () => import('../leads/components/lead-list/lead-list.component').then(m => m.LeadListComponent)
  },
  {
    path: 'leads/:id',
    loadComponent: () => import('./components/lead-detail/lead-detail.component').then(m => m.LeadDetailComponent)
  },
  {
    path: 'pipeline',
    component: ComingSoonComponent,
    data: { title: 'My Active Pipeline' }
  },
  {
    path: 'unassigned',
    component: ComingSoonComponent,
    data: { title: 'Unassigned Pool' }
  },
  {
    path: 'tasks',
    component: ComingSoonComponent,
    data: { title: 'Task Scheduler' }
  },
  {
    path: 'archived',
    component: ComingSoonComponent,
    data: { title: 'Lost & Archived' }
  },
  { path: '', redirectTo: 'search', pathMatch: 'full' }
];
