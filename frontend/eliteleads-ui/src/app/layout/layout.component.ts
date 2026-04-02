import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MenuModule } from 'primeng/menu';
import { ButtonModule } from 'primeng/button';
import { AvatarModule } from 'primeng/avatar';
import { Router } from '@angular/router';
import { TooltipModule } from 'primeng/tooltip';
import { AuthService } from '../core/services/auth.service';
import { UserInfo } from '../core/models/auth.model';

@Component({
  selector: 'app-layout',
  imports: [CommonModule, RouterModule, MenuModule, ButtonModule, AvatarModule, TooltipModule],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss'
})
export class LayoutComponent {
  sidebarCollapsed = false;
  currentUser: UserInfo | null;
  menuItems: { label: string; icon: string; routerLink: string }[];

  constructor(private authService: AuthService, private router: Router) {
    this.currentUser = this.authService.getCurrentUser();
    const roles = this.currentUser?.roles || [];
    const isAdmin = roles.includes('Admin') || roles.includes('Sales Manager');

    this.menuItems = [
      { label: 'Dashboard', icon: 'pi pi-home', routerLink: '/dashboard' },
      { label: 'Leads', icon: 'pi pi-users', routerLink: '/leads' },
      { label: 'Companies', icon: 'pi pi-building', routerLink: '/companies' },
      ...(isAdmin ? [{ label: 'Users', icon: 'pi pi-user', routerLink: '/admin' }] : []),
      { label: 'Profile', icon: 'pi pi-cog', routerLink: '/profile' }
    ];
  }

  toggleSidebar(): void {
    this.sidebarCollapsed = !this.sidebarCollapsed;
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }
}
