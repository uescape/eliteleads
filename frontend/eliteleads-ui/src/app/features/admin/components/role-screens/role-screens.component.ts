import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { ButtonModule } from 'primeng/button';
import { ToastModule } from 'primeng/toast';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { MessageService } from 'primeng/api';
import { MenuService } from '../../../../core/services/menu.service';
import { MenuItemDto, RoleDto } from '../../../../core/models/menu.model';

interface MenuSection {
  parentId: number;
  parentName: string;
  children: MenuItemDto[];
}

@Component({
  selector: 'app-role-screens',
  standalone: true,
  imports: [FormsModule, SelectModule, CheckboxModule, ButtonModule, ToastModule, CardModule, DialogModule, TagModule, SkeletonModule],
  providers: [MessageService],
  templateUrl: './role-screens.component.html',
  styleUrl: './role-screens.component.scss'
})
export class RoleScreensComponent implements OnInit {
  roles: { label: string; value: number }[] = [];
  allMenus: MenuItemDto[] = [];
  sections: MenuSection[] = [];
  selectedRoleId: number | null = null;
  selectedMenuIds = new Set<number>();
  originalMenuIds = new Set<number>();
  loading = false;
  saving = false;
  showConfirmDialog = false;
  diffSummary = '';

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
        this.buildSections();
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  private buildSections(): void {
    const leafMenus = this.allMenus.filter(m => m.menuPath != null);
    const parentIds = new Set(leafMenus.map(m => m.parentMenuId).filter(id => id != null) as number[]);
    const parents = this.allMenus
      .filter(m => parentIds.has(m.menuId))
      .sort((a, b) => a.displayOrder - b.displayOrder);

    this.sections = parents.map(p => ({
      parentId: p.menuId,
      parentName: p.menuName,
      children: leafMenus
        .filter(m => m.parentMenuId === p.menuId)
        .sort((a, b) => a.displayOrder - b.displayOrder)
    }));
  }

  onRoleChange(): void {
    if (this.selectedRoleId == null) return;
    this.selectedMenuIds.clear();
    this.menuService.getRoleMenus(this.selectedRoleId).subscribe({
      next: assignment => {
        assignment.assignedMenuIds.forEach(id => this.selectedMenuIds.add(id));
        this.originalMenuIds = new Set(this.selectedMenuIds);
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load role menus.' });
      }
    });
  }

  isSelected(menuId: number): boolean {
    return this.selectedMenuIds.has(menuId);
  }

  toggleMenu(menu: MenuItemDto): void {
    if (this.selectedMenuIds.has(menu.menuId)) {
      this.selectedMenuIds.delete(menu.menuId);
      if (menu.parentMenuId != null) {
        const siblings = this.allMenus.filter(m => m.parentMenuId === menu.parentMenuId && m.menuPath != null);
        const anyChecked = siblings.some(s => s.menuId !== menu.menuId && this.selectedMenuIds.has(s.menuId));
        if (!anyChecked) this.selectedMenuIds.delete(menu.parentMenuId);
      }
    } else {
      this.selectedMenuIds.add(menu.menuId);
      if (menu.parentMenuId != null) this.selectedMenuIds.add(menu.parentMenuId);
    }
  }

  toggleSection(section: MenuSection): void {
    const allSelected = section.children.every(c => this.selectedMenuIds.has(c.menuId));
    if (allSelected) {
      section.children.forEach(c => this.selectedMenuIds.delete(c.menuId));
      this.selectedMenuIds.delete(section.parentId);
    } else {
      section.children.forEach(c => this.selectedMenuIds.add(c.menuId));
      this.selectedMenuIds.add(section.parentId);
    }
  }

  isSectionFullySelected(section: MenuSection): boolean {
    return section.children.every(c => this.selectedMenuIds.has(c.menuId));
  }

  isSectionPartiallySelected(section: MenuSection): boolean {
    return section.children.some(c => this.selectedMenuIds.has(c.menuId)) && !this.isSectionFullySelected(section);
  }

  selectedCountInSection(section: MenuSection): number {
    return section.children.filter(c => this.selectedMenuIds.has(c.menuId)).length;
  }

  requestSave(): void {
    if (this.selectedRoleId == null) return;
    const added = [...this.selectedMenuIds].filter(id => !this.originalMenuIds.has(id) && this.allMenus.find(m => m.menuId === id)?.menuPath != null);
    const removed = [...this.originalMenuIds].filter(id => !this.selectedMenuIds.has(id) && this.allMenus.find(m => m.menuId === id)?.menuPath != null);
    if (added.length === 0 && removed.length === 0) {
      this.messageService.add({ severity: 'info', summary: 'No changes', detail: 'Nothing to save.' });
      return;
    }
    const parts: string[] = [];
    if (added.length > 0) parts.push(`Adding ${added.length} screen${added.length > 1 ? 's' : ''}`);
    if (removed.length > 0) parts.push(`Removing ${removed.length} screen${removed.length > 1 ? 's' : ''}`);
    const roleName = this.roles.find(r => r.value === this.selectedRoleId)?.label ?? 'this role';
    this.diffSummary = `${parts.join(' and ')} for ${roleName}.`;
    this.showConfirmDialog = true;
  }

  confirmSave(): void {
    this.showConfirmDialog = false;
    this.saving = true;
    const menuIds = Array.from(this.selectedMenuIds);
    this.menuService.updateRoleMenus(this.selectedRoleId!, menuIds).subscribe({
      next: () => {
        this.saving = false;
        this.originalMenuIds = new Set(this.selectedMenuIds);
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Role screens updated.' });
      },
      error: () => {
        this.saving = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save.' });
      }
    });
  }
}
