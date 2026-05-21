import { Component, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { MenuModule } from 'primeng/menu';
import { DrawerModule } from 'primeng/drawer';
import { SkeletonModule } from 'primeng/skeleton';
import { AuthService } from '../core/services/auth.service';
import { ThemeService } from '../core/services/theme.service';
import { MenuService } from '../core/services/menu.service';
import { MenuItemDto } from '../core/models/menu.model';
import { UserInfo } from '../core/models/auth.model';
import { MenuItem } from 'primeng/api';
import { BreadcrumbComponent } from '../shared/components/breadcrumb/breadcrumb.component';
import { NotificationBellComponent } from '../shared/components/notification-bell/notification-bell.component';

@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [CommonModule, RouterModule, ButtonModule, TooltipModule, MenuModule, DrawerModule, SkeletonModule, BreadcrumbComponent, NotificationBellComponent],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss',
})
export class LayoutComponent implements OnInit {
  sidebarCollapsed = false;
  mobileSidebarVisible = false;
  isMobile = false;
  menuLoading = true;
  menuItems: MenuItemDto[] = [];
  currentUser: UserInfo | null;
  profileMenuItems: MenuItem[] = [];
  openGroups = new Set<number>();

  constructor(
    private authService: AuthService,
    private router: Router,
    private menuService: MenuService,
    public themeService: ThemeService,
  ) {
    this.currentUser = this.authService.getCurrentUser();
    this.profileMenuItems = [
      { label: 'Profile Settings', icon: 'pi pi-user', command: () => this.router.navigate(['/profile']) },
      { label: 'Help & Documentation', icon: 'pi pi-question-circle', command: () => this.router.navigate(['/help']) },
      { separator: true },
      { label: 'Logout', icon: 'pi pi-sign-out', command: () => this.logout() },
    ];
  }

  ngOnInit(): void {
    this.themeService.initTheme();
    this.checkMobile();
    this.loadMenu();
  }

  @HostListener('window:resize')
  onResize(): void {
    this.checkMobile();
  }

  private loadMenu(): void {
    this.menuService.getMyMenus().subscribe({
      next: (items) => {
        this.menuLoading = false;
        if (items.length === 0) {
          this.router.navigate(['/no-access']);
          return;
        }
        this.menuItems = items;
        // Auto-open group if a child route is currently active
        const currentUrl = this.router.url;
        items.forEach(item => {
          if (item.children?.some(c => c.menuPath && currentUrl.startsWith(c.menuPath))) {
            this.openGroups.add(item.menuId);
          }
        });
      },
      error: () => {
        this.menuLoading = false;
        this.router.navigate(['/no-access']);
      }
    });
  }

  toggleGroup(menuId: number): void {
    if (this.openGroups.has(menuId)) {
      this.openGroups.delete(menuId);
    } else {
      this.openGroups.add(menuId);
    }
  }

  isGroupOpen(menuId: number): boolean {
    return this.openGroups.has(menuId);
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
