import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const INVENTORY_ROUTES: Routes = [
  {
    path: 'listings',
    component: ComingSoonComponent,
    data: { title: 'Live Listings' }
  },
  {
    path: 'map',
    component: ComingSoonComponent,
    data: { title: 'Interactive Map' }
  },
  {
    path: 'logs',
    component: ComingSoonComponent,
    data: { title: 'Inventory Logs' }
  },
  { path: '', redirectTo: 'listings', pathMatch: 'full' }
];
