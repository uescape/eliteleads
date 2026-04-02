import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { PasswordModule } from 'primeng/password';
import { MessageModule } from 'primeng/message';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmationService, MessageService } from 'primeng/api';
import { UserService } from '../../../../core/services/user.service';
import { User, CreateUserRequest } from '../../../../core/models/user.model';

@Component({
  selector: 'app-user-list',
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    TagModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    PasswordModule,
    MessageModule,
    ConfirmDialogModule,
    ToastModule,
    TooltipModule
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './user-list.component.html',
  styleUrl: './user-list.component.scss'
})
export class UserListComponent implements OnInit {
  users: User[] = [];
  loading = true;
  showCreateDialog = false;
  availableRoles: { label: string; value: string }[] = [];

  newUser: CreateUserRequest = { fullName: '', email: '', password: '', role: 'Viewer' };
  createError = '';

  constructor(
    private userService: UserService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadUsers();
    this.loadRoles();
  }

  loadUsers(): void {
    this.loading = true;
    this.userService.getAll().subscribe({
      next: (res) => {
        this.users = res.data || [];
        this.loading = false;
      },
      error: () => {
        this.loading = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load users' });
      }
    });
  }

  loadRoles(): void {
    this.userService.getAvailableRoles().subscribe({
      next: (res) => {
        this.availableRoles = (res.data || []).map(r => ({ label: r, value: r }));
      }
    });
  }

  openCreateDialog(): void {
    this.newUser = { fullName: '', email: '', password: '', role: 'Viewer' };
    this.createError = '';
    this.showCreateDialog = true;
  }

  createUser(): void {
    this.createError = '';
    this.userService.create(this.newUser).subscribe({
      next: (res) => {
        if (res.success) {
          this.showCreateDialog = false;
          this.loadUsers();
          this.messageService.add({ severity: 'success', summary: 'Success', detail: 'User created' });
        } else {
          this.createError = res.message;
        }
      },
      error: (err) => {
        this.createError = err.error?.message || 'Failed to create user';
      }
    });
  }

  confirmDeactivate(user: User): void {
    this.confirmationService.confirm({
      message: `Deactivate ${user.fullName}?`,
      header: 'Confirm',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.userService.delete(user.id).subscribe({
          next: () => {
            this.loadUsers();
            this.messageService.add({ severity: 'success', summary: 'Success', detail: 'User deactivated' });
          }
        });
      }
    });
  }

  toggleActive(user: User): void {
    this.userService.update(user.id, { isActive: !user.isActive }).subscribe({
      next: () => {
        this.loadUsers();
        this.messageService.add({
          severity: 'success',
          summary: 'Success',
          detail: `User ${user.isActive ? 'deactivated' : 'activated'}`
        });
      }
    });
  }

  getStatusSeverity(isActive: boolean): 'success' | 'danger' {
    return isActive ? 'success' : 'danger';
  }
}
