import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const INVENTORY_ROUTES: Routes = [
  {
    path: 'listings',
    loadComponent: () =>
      import('./components/live-listings/live-listings.component').then(
        m => m.LiveListingsComponent
      ),
    data: { title: 'Live Listings', breadcrumbs: [{ label: 'Listings' }] }
  },
  {
    path: 'map',
    component: ComingSoonComponent,
    data: { title: 'Interactive Map', breadcrumbs: [{ label: 'Map' }] }
  },
  {
    path: 'logs',
    loadComponent: () =>
      import('./components/inventory-logs/inventory-logs.component').then(
        m => m.InventoryLogsComponent
      ),
    data: { title: 'Inventory Logs', breadcrumbs: [{ label: 'Logs' }] }
  },
  { path: '', redirectTo: 'listings', pathMatch: 'full' }
];
