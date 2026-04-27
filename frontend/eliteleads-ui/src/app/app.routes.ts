import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { superAdminGuard } from './core/guards/super-admin.guard';
import { roleGuard } from './core/guards/role.guard';
import { LayoutComponent } from './layout/layout.component';
import { LandingComponent } from './features/landing/landing.component';
import { PricingComponent } from './features/pricing/pricing.component';
import { ContactComponent } from './features/contact/contact.component';

export const routes: Routes = [
  // Public pages (no authentication required)
  {
    path: '',
    component: LandingComponent
  },
  {
    path: 'pricing',
    component: PricingComponent
  },
  {
    path: 'contact',
    component: ContactComponent
  },
  // Auth
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then(m => m.AUTH_ROUTES)
  },
  // No-access (outside layout shell)
  {
    path: 'no-access',
    loadComponent: () => import('./features/auth/components/no-access/no-access.component').then(m => m.NoAccessComponent)
  },
  // Super Admin (separate layout shell)
  {
    path: 'super-admin',
    canActivate: [authGuard, superAdminGuard],
    loadChildren: () => import('./features/super-admin/super-admin.routes').then(m => m.SUPER_ADMIN_ROUTES)
  },
  // Authenticated layout shell
  {
    path: '',
    component: LayoutComponent,
    canActivate: [authGuard],
    children: [
      // Insights
      {
        path: 'insights',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Sales Manager', 'Sales Rep', 'Viewer'], breadcrumbs: [] },
        loadChildren: () => import('./features/insights/insights.routes').then(m => m.INSIGHTS_ROUTES)
      },
      // Lead Center
      {
        path: 'leads',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Sales Manager', 'Sales Rep'], breadcrumbs: [{ label: 'Leads' }] },
        loadChildren: () => import('./features/lead-center/lead-center.routes').then(m => m.LEAD_CENTER_ROUTES)
      },
      // Inventory
      {
        path: 'inventory',
        canActivate: [roleGuard],
        data: { roles: ['Admin'], breadcrumbs: [{ label: 'Inventory' }] },
        loadChildren: () => import('./features/inventory/inventory.routes').then(m => m.INVENTORY_ROUTES)
      },
      // Data
      {
        path: 'data',
        canActivate: [roleGuard],
        data: { roles: ['Admin'], breadcrumbs: [{ label: 'Data' }] },
        loadChildren: () => import('./features/data/data.routes').then(m => m.DATA_ROUTES)
      },
      // Agencies
      {
        path: 'agencies',
        canActivate: [roleGuard],
        data: { roles: ['Admin'], breadcrumbs: [{ label: 'Agencies' }] },
        loadChildren: () => import('./features/agencies/agencies.routes').then(m => m.AGENCIES_ROUTES)
      },
      // Admin
      {
        path: 'admin',
        canActivate: [roleGuard],
        data: { roles: ['Admin'], breadcrumbs: [{ label: 'Admin' }] },
        loadChildren: () => import('./features/admin/admin.routes').then(m => m.ADMIN_ROUTES)
      },
      // Help
      {
        path: 'help',
        loadComponent: () => import('./features/help/help.component').then(m => m.HelpComponent),
        data: { breadcrumbs: [{ label: 'Help' }] }
      },
      // Profile (unchanged)
      {
        path: 'profile',
        loadComponent: () => import('./features/admin/components/profile/profile.component').then(m => m.ProfileComponent)
      },
      // Legacy redirects
      { path: 'dashboard', redirectTo: '/insights/dashboard', pathMatch: 'full' },
      { path: 'companies', redirectTo: '/agencies/directory', pathMatch: 'full' },
      // Default
      { path: '', redirectTo: '/insights/dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: '' }
];
