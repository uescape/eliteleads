import { Routes } from '@angular/router';

export const DATA_ROUTES: Routes = [
  {
    path: 'api-config',
    loadComponent: () =>
      import('./components/api-config/api-config.component').then(
        m => m.ApiConfigComponent
      ),
    data: { title: 'API Configuration' }
  },
  {
    path: 'webhooks',
    loadComponent: () =>
      import('./components/webhook-monitor/webhook-monitor.component').then(
        m => m.WebhookMonitorComponent
      ),
    data: { title: 'Webhook Monitor' }
  },
  {
    path: 'import',
    loadComponent: () =>
      import('./components/bulk-import/bulk-import.component').then(
        m => m.BulkImportComponent
      ),
    data: { title: 'Bulk Import' }
  },
  {
    path: 'source-mapping',
    loadComponent: () =>
      import('./components/source-mapping/source-mapping.component').then(
        m => m.SourceMappingComponent
      ),
    data: { title: 'Source Mapping' }
  },
  {
    path: '',
    redirectTo: 'api-config',
    pathMatch: 'full'
  }
];
