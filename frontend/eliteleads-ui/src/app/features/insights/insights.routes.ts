import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const INSIGHTS_ROUTES: Routes = [
  {
    path: 'dashboard',
    loadComponent: () => import('../dashboard/components/dashboard/dashboard.component').then(m => m.DashboardComponent)
  },
  {
    path: 'agency-performance',
    component: ComingSoonComponent,
    data: { title: 'Agency Performance' }
  },
  {
    path: 'lead-velocity',
    component: ComingSoonComponent,
    data: { title: 'Lead Velocity' }
  },
  {
    path: 'conversion-reports',
    component: ComingSoonComponent,
    data: { title: 'Conversion Reports' }
  },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
];
