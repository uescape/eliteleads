import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const DATA_ROUTES: Routes = [
  {
    path: 'api-config',
    component: ComingSoonComponent,
    data: { title: 'API Configuration' }
  },
  {
    path: 'webhooks',
    component: ComingSoonComponent,
    data: { title: 'Webhook Monitor' }
  },
  {
    path: 'import',
    component: ComingSoonComponent,
    data: { title: 'Bulk Import Hub' }
  },
  {
    path: 'source-mapping',
    component: ComingSoonComponent,
    data: { title: 'Source Mapping' }
  },
  { path: '', redirectTo: 'api-config', pathMatch: 'full' }
];
