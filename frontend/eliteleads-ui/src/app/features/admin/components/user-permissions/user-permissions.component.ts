import { Component, OnInit, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { MessageService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { InputTextModule } from 'primeng/inputtext';
import { MenuService } from '../../../../core/services/menu.service';
import { UserService } from '../../../../core/services/user.service';
import { User } from '../../../../core/models/user.model';
import { UserMenuAssignmentDto } from '../../../../core/models/menu.model';

interface MenuSection {
  parentId: number | null;
  parentName: string;
  items: UserMenuAssignmentDto[];
}

type OverrideState = 'default' | 'granted' | 'revoked';

@Component({
  selector: 'app-user-permissions',
  standalone: true,
  imports: [FormsModule, TableModule, ButtonModule, TagModule, ToastModule, SkeletonModule, TooltipModule, InputTextModule],
  providers: [MessageService],
  templateUrl: './user-permissions.component.html',
  styleUrl: './user-permissions.component.scss'
})
export class UserPermissionsComponent implements OnInit, OnDestroy {
  users: User[] = [];
  selectedUser: User | null = null;
  assignments: UserMenuAssignmentDto[] = [];
  sections: MenuSection[] = [];
  overrides: Record<number, boolean | null> = {};
  loading = false;
  usersLoading = true;
  saving = false;
  searchText = '';

  private destroy$ = new Subject<void>();

  constructor(
    private menuService: MenuService,
    private userService: UserService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.userService.getAll()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          this.users = res.data ?? [];
          this.usersLoading = false;
        },
        error: () => {
          this.usersLoading = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load users' });
        }
      });
  }

  get filteredUsers(): User[] {
    if (!this.searchText) return this.users;
    const q = this.searchText.toLowerCase();
    return this.users.filter(u => u.fullName?.toLowerCase().includes(q) || u.email?.toLowerCase().includes(q));
  }

  selectUser(user: User): void {
    this.selectedUser = user;
    this.overrides = {};
    this.loading = true;
    this.menuService.getUserMenuAssignment(user.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: items => {
          this.assignments = items;
          this.buildSections(items);
          items.forEach(item => {
            if (item.userOverride !== null) {
              this.overrides[item.menuId] = item.userOverride;
            }
          });
          this.loading = false;
        },
        error: () => {
          this.loading = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load permissions' });
        }
      });
  }

  private buildSections(items: UserMenuAssignmentDto[]): void {
    const leafItems = items.filter(i => i.menuPath != null);
    const parentIds = new Set(leafItems.map(i => i.parentMenuId).filter(id => id != null) as number[]);
    const parentItems = items.filter(i => parentIds.has(i.menuId));

    this.sections = parentItems
      .sort((a, b) => a.displayOrder - b.displayOrder)
      .map(p => ({
        parentId: p.menuId,
        parentName: p.menuName,
        items: leafItems
          .filter(i => i.parentMenuId === p.menuId)
          .sort((a, b) => a.displayOrder - b.displayOrder)
      }));
  }

  getOverrideState(menuId: number): OverrideState {
    const val = this.overrides[menuId];
    if (val === undefined) return 'default';
    return val ? 'granted' : 'revoked';
  }

  cycleOverride(item: UserMenuAssignmentDto): void {
    const current = this.getOverrideState(item.menuId);
    if (current === 'default') {
      this.overrides[item.menuId] = true;   // default → granted
    } else if (current === 'granted') {
      this.overrides[item.menuId] = false;  // granted → revoked
    } else {
      delete this.overrides[item.menuId];   // revoked → default (clear override)
    }
  }

  get grantedCount(): number {
    return Object.values(this.overrides).filter(v => v === true).length;
  }

  get revokedCount(): number {
    return Object.values(this.overrides).filter(v => v === false).length;
  }

  get inheritedCount(): number {
    return this.assignments.filter(a => a.menuPath != null && a.roleGranted && this.overrides[a.menuId] === undefined).length;
  }

  save(): void {
    if (!this.selectedUser) return;
    this.saving = true;

    const fullOverrides: Record<number, boolean | null> = { ...this.overrides };
    this.assignments.forEach(a => {
      if (a.userOverride !== null && !(a.menuId in fullOverrides)) {
        fullOverrides[a.menuId] = null;
      }
    });

    this.menuService.updateUserMenus(this.selectedUser.id, fullOverrides)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.saving = false;
          this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'User permissions updated.' });
          this.selectUser(this.selectedUser!);
        },
        error: () => {
          this.saving = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save permissions.' });
        }
      });
  }

  resetAll(): void {
    if (!this.selectedUser) return;
    this.saving = true;
    this.menuService.clearUserMenuOverrides(this.selectedUser.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.saving = false;
          this.messageService.add({ severity: 'success', summary: 'Reset', detail: 'All overrides cleared.' });
          this.selectUser(this.selectedUser!);
        },
        error: () => {
          this.saving = false;
          this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to reset.' });
        }
      });
  }

  getRoleBadgeSeverity(roles: string[] | undefined): 'success' | 'info' | 'warn' | 'secondary' {
    const r = roles?.[0] ?? '';
    if (r === 'Admin') return 'success';
    if (r === 'Sales Manager') return 'warn';
    if (r === 'Sales Rep') return 'info';
    return 'secondary';
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
