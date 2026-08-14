import { Routes } from '@angular/router';
import { SuperAdminLayoutComponent } from '../../layout/super-admin-layout/super-admin-layout.component';

export const SUPER_ADMIN_ROUTES: Routes = [
  {
    path: '',
    component: SuperAdminLayoutComponent,
    children: [
      { path: '', redirectTo: 'overview', pathMatch: 'full' },
      {
        path: 'overview',
        loadComponent: () => import('./components/platform-overview/platform-overview.component').then(m => m.PlatformOverviewComponent)
      },
      {
        path: 'agencies',
        loadComponent: () => import('./components/agency-list/agency-list.component').then(m => m.AgencyListComponent)
      },
      {
        path: 'agencies/:id',
        loadComponent: () => import('./components/agency-detail/agency-detail.component').then(m => m.AgencyDetailComponent)
      },
      {
        path: 'plans',
        loadComponent: () => import('./components/subscription-plans/subscription-plans.component').then(m => m.SubscriptionPlansComponent)
      },
      {
        path: 'masking',
        loadComponent: () => import('./components/masking-config/masking-config.component').then(m => m.MaskingConfigComponent)
      },
      {
        path: 'marketplace',
        loadComponent: () => import('./components/marketplace-config/marketplace-config.component').then(m => m.MarketplaceConfigComponent)
      },
      {
        path: 'subscription-requests',
        loadComponent: () => import('./components/subscription-request-list/subscription-request-list.component').then(m => m.SubscriptionRequestListComponent)
      },
      {
        path: 'platform-leads',
        loadComponent: () => import('./components/platform-leads/platform-leads.component').then(m => m.PlatformLeadsComponent)
      }
    ]
  }
];
