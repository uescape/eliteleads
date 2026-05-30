import { Routes } from '@angular/router';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'staff',
    loadComponent: () => import('./components/user-list/user-list.component').then(m => m.UserListComponent),
    data: { breadcrumbs: [{ label: 'Staff' }] }
  },
  {
    path: 'rbac',
    loadComponent: () => import('./components/role-screens/role-screens.component').then(m => m.RoleScreensComponent),
    data: { breadcrumbs: [{ label: 'RBAC' }] }
  },
  {
    path: 'user-permissions',
    loadComponent: () => import('./components/user-permissions/user-permissions.component').then(m => m.UserPermissionsComponent),
    data: { breadcrumbs: [{ label: 'User Permissions' }] }
  },
  {
    path: 'audit',
    loadComponent: () => import('./components/audit-trail/audit-trail.component').then(m => m.AuditTrailComponent),
    data: { title: 'System Audit Trail', breadcrumbs: [{ label: 'Audit Trail' }] }
  },
  {
    path: 'config',
    loadComponent: () => import('./components/lookup-list/lookup-list.component').then(m => m.LookupListComponent),
    data: { breadcrumbs: [{ label: 'Configuration' }] }
  },
  {
    path: '',
    loadComponent: () => import('./components/admin-dashboard/admin-dashboard.component').then(m => m.AdminDashboardComponent),
    data: { breadcrumbs: [] }
  },
  // Legacy redirects
  { path: 'users', redirectTo: 'staff', pathMatch: 'full' },
  { path: 'lookups', redirectTo: 'config', pathMatch: 'full' }
];
