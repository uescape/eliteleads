import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const LEAD_CENTER_ROUTES: Routes = [
  {
    path: 'search',
    loadComponent: () => import('../leads/components/lead-list/lead-list.component').then(m => m.LeadListComponent)
  },
  {
    path: 'pipeline',
    loadComponent: () => import('./components/pipeline-kanban/pipeline-kanban.component').then(m => m.PipelineKanbanComponent)
  },
  {
    path: 'unassigned',
    loadComponent: () => import('./components/unassigned-pool/unassigned-pool.component').then(m => m.UnassignedPoolComponent)
  },
  {
    path: 'tasks',
    component: ComingSoonComponent,
    data: { title: 'Task Scheduler' }
  },
  {
    path: 'archived',
    loadComponent: () => import('./components/lost-archived/lost-archived.component').then(m => m.LostArchivedComponent)
  },
  {
    path: 'leads/:id',
    loadComponent: () => import('./components/lead-detail/lead-detail.component').then(m => m.LeadDetailComponent)
  },
  { path: '', redirectTo: 'search', pathMatch: 'full' }
];
