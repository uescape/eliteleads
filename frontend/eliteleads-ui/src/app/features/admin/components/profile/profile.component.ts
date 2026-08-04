import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { PasswordModule } from 'primeng/password';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { ProgressBarModule } from 'primeng/progressbar';
import { MessageService } from 'primeng/api';
import { UserService } from '../../../../core/services/user.service';
import { SubscriptionRequestService } from '../../../../core/services/subscription-request.service';
import { User, PlanInfo } from '../../../../core/models/user.model';
import { SubscriptionRequestDto } from '../../../../core/models/subscription-request.model';

@Component({
  selector: 'app-profile',
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    InputTextModule,
    ButtonModule,
    PasswordModule,
    CardModule,
    TagModule,
    MessageModule,
    ToastModule,
    ProgressBarModule
  ],
  providers: [MessageService],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss'
})
export class ProfileComponent implements OnInit {
  user: User | null = null;
  planInfo: PlanInfo | null = null;
  loading = true;
  myRequests: SubscriptionRequestDto[] = [];

  // Password change
  currentPassword = '';
  newPassword = '';
  confirmPassword = '';
  passwordError = '';
  passwordLoading = false;

  constructor(
    private userService: UserService,
    private subscriptionRequestService: SubscriptionRequestService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.userService.getCurrentUser().subscribe({
      next: (res) => {
        this.user = res.data;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      }
    });

    this.userService.getMyPlan().subscribe({
      next: (res) => { this.planInfo = res.data ?? null; },
      error: () => {}
    });

    this.subscriptionRequestService.getMine().subscribe({
      next: (res) => { this.myRequests = res.data ?? []; },
      error: () => {}
    });
  }

  get quotaPercent(): number {
    if (!this.planInfo || this.planInfo.isUnlimited) return 0;
    return Math.min(100, Math.round((this.planInfo.leadQuotaUsed / this.planInfo.maxLeads) * 100));
  }

  changePassword(): void {
    this.passwordError = '';

    if (this.newPassword !== this.confirmPassword) {
      this.passwordError = 'Passwords do not match.';
      return;
    }

    this.passwordLoading = true;

    this.userService.changePassword(this.currentPassword, this.newPassword, this.confirmPassword).subscribe({
      next: () => {
        this.passwordLoading = false;
        this.currentPassword = '';
        this.newPassword = '';
        this.confirmPassword = '';
        this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Password changed' });
      },
      error: (err: any) => {
        this.passwordLoading = false;
        this.passwordError = err.error?.message || 'Failed to change password.';
      }
    });
  }
}
