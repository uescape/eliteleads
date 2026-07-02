import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { SelectModule } from 'primeng/select';
import { MessageModule } from 'primeng/message';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { SkeletonModule } from 'primeng/skeleton';
import { ConfirmationService, MessageService } from 'primeng/api';
import { AgencyDashboardService } from '../../services/agency-dashboard.service';
import { AgencyMember, AgencySettings, AddMemberRequest } from '../../models/agency-dashboard.model';

@Component({
  selector: 'app-agency-members',
  standalone: true,
  imports: [
    CommonModule, FormsModule, TableModule, ButtonModule, TagModule,
    DialogModule, InputTextModule, PasswordModule, SelectModule,
    MessageModule, ConfirmDialogModule, ToastModule, TooltipModule, SkeletonModule
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './agency-members.component.html',
  styleUrl: './agency-members.component.scss'
})
export class AgencyMembersComponent implements OnInit {
  members: AgencyMember[] = [];
  settings: AgencySettings | null = null;
  loading = true;
  showAddDialog = false;
  adding = false;
  addError = '';

  newMember: AddMemberRequest = { fullName: '', email: '', password: '', role: 'Viewer' };

  roleOptions = [
    { label: 'Admin', value: 'Admin' },
    { label: 'Sales Manager', value: 'Sales Manager' },
    { label: 'Sales Rep', value: 'Sales Rep' },
    { label: 'Viewer', value: 'Viewer' }
  ];

  constructor(
    private agencyService: AgencyDashboardService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadSettings();
    this.loadMembers();
  }

  loadSettings(): void {
    this.agencyService.getSettings().subscribe({
      next: res => { if (res.success) this.settings = res.data ?? null; }
    });
  }

  loadMembers(): void {
    this.loading = true;
    this.agencyService.getMembers().subscribe({
      next: res => {
        this.members = res.data ?? [];
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  openAddDialog(): void {
    this.newMember = { fullName: '', email: '', password: '', role: 'Viewer' };
    this.addError = '';
    this.showAddDialog = true;
  }

  addMember(): void {
    this.addError = '';
    if (!this.newMember.fullName.trim() || !this.newMember.email.trim() || !this.newMember.password) {
      this.addError = 'All fields are required.';
      return;
    }
    this.adding = true;
    this.agencyService.addMember(this.newMember).subscribe({
      next: res => {
        this.adding = false;
        if (res.success) {
          this.showAddDialog = false;
          this.loadMembers();
          this.messageService.add({ severity: 'success', summary: 'Added', detail: 'Member added to agency.' });
        } else {
          this.addError = res.message ?? 'Failed to add member.';
        }
      },
      error: (err: any) => {
        this.adding = false;
        this.addError = err.error?.message || 'Failed to add member.';
      }
    });
  }

  confirmToggle(member: AgencyMember): void {
    const action = member.isActive ? 'deactivate' : 'activate';
    this.confirmationService.confirm({
      message: `${action.charAt(0).toUpperCase() + action.slice(1)} ${member.fullName}?`,
      header: 'Confirm',
      icon: 'pi pi-exclamation-triangle',
      accept: () => this.toggleStatus(member)
    });
  }

  toggleStatus(member: AgencyMember): void {
    this.agencyService.toggleMemberStatus(member.id, !member.isActive).subscribe({
      next: () => {
        member.isActive = !member.isActive;
        this.messageService.add({
          severity: 'success', summary: 'Updated',
          detail: `${member.fullName} ${member.isActive ? 'activated' : 'deactivated'}.`
        });
      },
      error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Could not update status.' })
    });
  }

  get seatLabel(): string {
    if (!this.settings) return '';
    return this.settings.maxUsers === -1
      ? 'Unlimited seats'
      : `${this.settings.totalMembers} / ${this.settings.maxUsers} seats used`;
  }

  get atSeatLimit(): boolean {
    if (!this.settings || this.settings.maxUsers === -1) return false;
    return this.settings.totalMembers >= this.settings.maxUsers;
  }

  getStatusSeverity(isActive: boolean): 'success' | 'danger' {
    return isActive ? 'success' : 'danger';
  }
}
