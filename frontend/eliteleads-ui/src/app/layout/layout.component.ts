import { Component, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { MenuModule } from 'primeng/menu';
import { DrawerModule } from 'primeng/drawer';
import { AuthService } from '../core/services/auth.service';
import { ThemeService, AppTheme } from '../core/services/theme.service';
import { UserInfo } from '../core/models/auth.model';
import { MenuItem } from 'primeng/api';

@Component({
  selector: 'app-layout',
  imports: [
    CommonModule,
    RouterModule,
    ButtonModule,
    TooltipModule,
    MenuModule,
    DrawerModule,
  ],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss',
})
export class LayoutComponent implements OnInit {
  sidebarCollapsed = false;
  mobileSidebarVisible = false;
  isMobile = false;
  currentUser: UserInfo | null;
  menuItems: { label: string; icon: string; routerLink: string }[];
  profileMenuItems: MenuItem[] = [];
  themes: AppTheme[];

  constructor(
    private authService: AuthService,
    private router: Router,
    public themeService: ThemeService,
  ) {
    this.currentUser = this.authService.getCurrentUser();
    const roles = this.currentUser?.roles ?? [];
    const isAdmin = roles.includes('Admin') || roles.includes('Sales Manager');

    this.menuItems = [
      { label: 'Dashboard', icon: 'pi pi-chart-line', routerLink: '/dashboard' },
      { label: 'Leads', icon: 'pi pi-users', routerLink: '/leads' },
      { label: 'Companies', icon: 'pi pi-building', routerLink: '/companies' },
      ...(isAdmin ? [{ label: 'Users', icon: 'pi pi-user', routerLink: '/admin/users' }] : []),
      ...(isAdmin ? [{ label: 'Lookups', icon: 'pi pi-tags', routerLink: '/admin/lookups' }] : []),
    ];

    this.themes = this.themeService.themes;

    this.profileMenuItems = [
      { label: 'Dashboard', icon: 'pi pi-chart-line', command: () => this.router.navigate(['/dashboard']) },
      { label: 'Profile Settings', icon: 'pi pi-user', command: () => this.router.navigate(['/profile']) },
      { separator: true },
      { label: 'Logout', icon: 'pi pi-sign-out', command: () => this.logout() },
    ];
  }

  ngOnInit(): void {
    this.themeService.initTheme();
    this.checkMobile();
  }

  @HostListener('window:resize')
  onResize(): void {
    this.checkMobile();
  }

  private checkMobile(): void {
    this.isMobile = window.innerWidth < 992;
    if (this.isMobile) {
      this.sidebarCollapsed = true;
    }
  }

  toggleSidebar(): void {
    if (this.isMobile) {
      this.mobileSidebarVisible = !this.mobileSidebarVisible;
    } else {
      this.sidebarCollapsed = !this.sidebarCollapsed;
    }
  }

  onMobileNavClick(): void {
    if (this.isMobile) {
      this.mobileSidebarVisible = false;
    }
  }

  onThemeChange(theme: AppTheme): void {
    this.themeService.setTheme(theme);
  }

  toggleMode(): void {
    this.themeService.toggleMode();
  }

  getUserInitials(): string {
    if (!this.currentUser?.fullName) return '?';
    return this.currentUser.fullName
      .split(' ')
      .map((p: string) => p.charAt(0))
      .join('')
      .substring(0, 2)
      .toUpperCase();
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }
}
