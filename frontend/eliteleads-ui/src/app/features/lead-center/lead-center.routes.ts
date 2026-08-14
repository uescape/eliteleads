import { Routes } from '@angular/router';

export const LEAD_CENTER_ROUTES: Routes = [
  {
    path: 'search',
    loadComponent: () => import('../leads/components/lead-list/lead-list.component').then(m => m.LeadListComponent),
    data: { breadcrumbs: [{ label: 'Search' }] }
  },
  {
    path: 'pipeline',
    loadComponent: () => import('./components/pipeline-kanban/pipeline-kanban.component').then(m => m.PipelineKanbanComponent),
    data: { breadcrumbs: [{ label: 'Pipeline' }] }
  },
  {
    path: 'inbox',
    loadComponent: () => import('../leads/components/unassigned-leads/unassigned-leads.component').then(m => m.UnassignedLeadsComponent),
    data: { breadcrumbs: [{ label: 'Lead Inbox' }] }
  },
  {
    path: 'unassigned',
    loadComponent: () => import('./components/unassigned-pool/unassigned-pool.component').then(m => m.UnassignedPoolComponent),
    data: { breadcrumbs: [{ label: 'Unassigned' }] }
  },
  {
    path: 'campaigns',
    loadComponent: () => import('./components/campaign-list/campaign-list.component').then(m => m.CampaignListComponent),
    data: { breadcrumbs: [{ label: 'Campaigns' }] }
  },
  {
    path: 'campaigns/:id',
    loadComponent: () => import('./components/campaign-detail/campaign-detail.component').then(m => m.CampaignDetailComponent),
    data: { breadcrumbs: [{ label: 'Campaigns', url: '/leads/campaigns' }, { label: 'Detail' }] }
  },
  {
    path: 'tasks',
    loadComponent: () => import('./components/task-scheduler/task-scheduler.component').then(m => m.TaskSchedulerComponent),
    data: { breadcrumbs: [{ label: 'Tasks' }] }
  },
  {
    path: 'archived',
    loadComponent: () => import('./components/lost-archived/lost-archived.component').then(m => m.LostArchivedComponent),
    data: { breadcrumbs: [{ label: 'Archived' }] }
  },
  {
    path: 'marketplace',
    loadComponent: () => import('./components/marketplace-listings/marketplace-listings.component').then(m => m.MarketplaceListingsComponent),
    data: { breadcrumbs: [{ label: 'Marketplace' }] }
  },
  {
    path: 'leads/:id',
    loadComponent: () => import('./components/lead-detail/lead-detail.component').then(m => m.LeadDetailComponent),
    data: { breadcrumbs: [{ label: 'Search', url: '/leads/search' }, { label: 'Lead Detail' }] }
  },
  { path: '', redirectTo: 'search', pathMatch: 'full' }
];
