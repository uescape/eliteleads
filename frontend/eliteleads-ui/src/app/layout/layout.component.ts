import { Component, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { AvatarModule } from 'primeng/avatar';
import { TooltipModule } from 'primeng/tooltip';
import { MenuModule } from 'primeng/menu';
import { DrawerModule } from 'primeng/drawer';
import { SelectModule } from 'primeng/select';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../core/services/auth.service';
import { ThemeService, AppTheme } from '../core/services/theme.service';
import { UserInfo } from '../core/models/auth.model';
import { MenuItem } from 'primeng/api';

@Component({
  selector: 'app-layout',
  imports: [
    CommonModule, RouterModule, ButtonModule, AvatarModule,
    TooltipModule, MenuModule, DrawerModule, SelectModule, FormsModule
  ],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss'
})
export class LayoutComponent implements OnInit {
  sidebarCollapsed = false;
  mobileSidebarVisible = false;
  isMobile = false;
  currentUser: UserInfo | null;
  menuItems: { label: string; icon: string; routerLink: string }[];

  // Profile menu
  profileMenuItems: MenuItem[] = [];

  // Theme
  themes: AppTheme[];
  selectedTheme: AppTheme;

  constructor(
    private authService: AuthService,
    private router: Router,
    public themeService: ThemeService
  ) {
    this.currentUser = this.authService.getCurrentUser();
    const roles = this.currentUser?.roles || [];
    const isAdmin = roles.includes('Admin') || roles.includes('Sales Manager');

    this.menuItems = [
      { label: 'Dashboard', icon: 'pi pi-home', routerLink: '/dashboard' },
      { label: 'Leads', icon: 'pi pi-users', routerLink: '/leads' },
      { label: 'Companies', icon: 'pi pi-building', routerLink: '/companies' },
      ...(isAdmin ? [{ label: 'Users', icon: 'pi pi-user', routerLink: '/admin/users' }] : []),
      ...(isAdmin ? [{ label: 'Lookups', icon: 'pi pi-list', routerLink: '/admin/lookups' }] : [])
    ];

    this.themes = this.themeService.themes;
    this.selectedTheme = this.themeService.activeTheme();

    this.profileMenuItems = [
      { label: 'Dashboard', icon: 'pi pi-home', command: () => this.router.navigate(['/dashboard']) },
      { label: 'Profile Settings', icon: 'pi pi-cog', command: () => this.router.navigate(['/profile']) },
      { separator: true },
      { label: 'Logout', icon: 'pi pi-sign-out', command: () => this.logout() }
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
    this.selectedTheme = theme;
    this.themeService.setTheme(theme);
  }

  getUserInitials(): string {
    if (!this.currentUser?.fullName) return '?';
    const parts = this.currentUser.fullName.split(' ');
    return parts.map(p => p.charAt(0)).join('').substring(0, 2).toUpperCase();
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }
}
