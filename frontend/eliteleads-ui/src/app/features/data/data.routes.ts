import { Routes } from '@angular/router';
import { ApiConfigComponent } from './components/api-config/api-config.component';
import { WebhookMonitorComponent } from './components/webhook-monitor/webhook-monitor.component';
import { BulkImportComponent } from './components/bulk-import/bulk-import.component';
import { SourceMappingComponent } from './components/source-mapping/source-mapping.component';

export const DATA_ROUTES: Routes = [
  {
    path: 'api-config',
    component: ApiConfigComponent,
    data: { title: 'API Configuration' }
  },
  {
    path: 'webhooks',
    component: WebhookMonitorComponent,
    data: { title: 'Webhook Monitor' }
  },
  {
    path: 'import',
    component: BulkImportComponent,
    data: { title: 'Bulk Import Hub' }
  },
  {
    path: 'source-mapping',
    component: SourceMappingComponent,
    data: { title: 'Source Mapping' }
  },
  { path: '', redirectTo: 'api-config', pathMatch: 'full' }
];
