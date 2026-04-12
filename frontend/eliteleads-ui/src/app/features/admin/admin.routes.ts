import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'staff',
    loadComponent: () => import('./components/user-list/user-list.component').then(m => m.UserListComponent)
  },
  {
    path: 'rbac',
    loadComponent: () => import('./components/role-screens/role-screens.component').then(m => m.RoleScreensComponent)
  },
  {
    path: 'user-permissions',
    loadComponent: () => import('./components/user-permissions/user-permissions.component').then(m => m.UserPermissionsComponent)
  },
  {
    path: 'audit',
    component: ComingSoonComponent,
    data: { title: 'System Audit Trail' }
  },
  {
    path: 'config',
    loadComponent: () => import('./components/lookup-list/lookup-list.component').then(m => m.LookupListComponent)
  },
  {
    path: '',
    loadComponent: () => import('./components/admin-dashboard/admin-dashboard.component').then(m => m.AdminDashboardComponent)
  },
  // Legacy redirects
  { path: 'users', redirectTo: 'staff', pathMatch: 'full' },
  { path: 'lookups', redirectTo: 'config', pathMatch: 'full' }
];
