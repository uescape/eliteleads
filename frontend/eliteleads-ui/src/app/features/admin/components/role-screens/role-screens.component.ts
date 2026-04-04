import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { ButtonModule } from 'primeng/button';
import { ToastModule } from 'primeng/toast';
import { CardModule } from 'primeng/card';
import { MessageService } from 'primeng/api';
import { MenuService } from '../../../../core/services/menu.service';
import { MenuItemDto, RoleDto } from '../../../../core/models/menu.model';

@Component({
  selector: 'app-role-screens',
  standalone: true,
  imports: [CommonModule, FormsModule, SelectModule, CheckboxModule, ButtonModule, ToastModule, CardModule],
  providers: [MessageService],
  templateUrl: './role-screens.component.html',
  styleUrl: './role-screens.component.scss'
})
export class RoleScreensComponent implements OnInit {
  roles: { label: string; value: number }[] = [];
  allMenus: MenuItemDto[] = [];
  selectedRoleId: number | null = null;
  selectedMenuIds = new Set<number>();
  loading = false;
  saving = false;

  constructor(private menuService: MenuService, private messageService: MessageService) {}

  ngOnInit(): void {
    this.loading = true;
    forkJoin({
      roles: this.menuService.getAllRoles(),
      menus: this.menuService.getAllMenus()
    }).subscribe({
      next: ({ roles, menus }) => {
        this.roles = roles.map((r: RoleDto) => ({ label: r.roleName, value: r.roleId }));
        this.allMenus = menus;
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  onRoleChange(): void {
    if (this.selectedRoleId == null) return;
    this.selectedMenuIds.clear();
    this.menuService.getRoleMenus(this.selectedRoleId).subscribe(assignment => {
      assignment.assignedMenuIds.forEach(id => this.selectedMenuIds.add(id));
    });
  }

  isSelected(menuId: number): boolean {
    return this.selectedMenuIds.has(menuId);
  }

  toggleMenu(menu: MenuItemDto): void {
    if (this.selectedMenuIds.has(menu.menuId)) {
      this.selectedMenuIds.delete(menu.menuId);
      // If no siblings remain checked, remove the parent too
      if (menu.parentMenuId != null) {
        const siblings = this.allMenus.filter(m => m.parentMenuId === menu.parentMenuId);
        const anyChecked = siblings.some(s => s.menuId !== menu.menuId && this.selectedMenuIds.has(s.menuId));
        if (!anyChecked) {
          this.selectedMenuIds.delete(menu.parentMenuId);
        }
      }
    } else {
      this.selectedMenuIds.add(menu.menuId);
      // Auto-include parent
      if (menu.parentMenuId != null) {
        this.selectedMenuIds.add(menu.parentMenuId);
      }
    }
  }

  get leafMenus(): MenuItemDto[] {
    return this.allMenus.filter(m => m.menuPath != null);
  }

  get parentMenus(): MenuItemDto[] {
    const parentIds = new Set(this.leafMenus.map(m => m.parentMenuId).filter(id => id != null));
    return this.allMenus
      .filter(m => parentIds.has(m.menuId))
      .sort((a, b) => a.displayOrder - b.displayOrder);
  }

  childrenOf(parentId: number): MenuItemDto[] {
    return this.allMenus
      .filter(m => m.parentMenuId === parentId && m.menuPath != null)
      .sort((a, b) => a.displayOrder - b.displayOrder);
  }

  save(): void {
    if (this.selectedRoleId == null) return;
    this.saving = true;
    const menuIds = Array.from(this.selectedMenuIds);
    this.menuService.updateRoleMenus(this.selectedRoleId, menuIds).subscribe({
      next: () => {
        this.saving = false;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Role screens updated successfully.' });
      },
      error: () => {
        this.saving = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save role screens.' });
      }
    });
  }
}
