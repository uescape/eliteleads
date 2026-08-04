import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { AuthService } from '../../core/services/auth.service';
import { UserService } from '../../core/services/user.service';
import { SubscriptionRequestService } from '../../core/services/subscription-request.service';
import { PlanInfo } from '../../core/models/user.model';

@Component({
  selector: 'app-pricing',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, DialogModule, ButtonModule, InputTextModule, ToastModule],
  providers: [MessageService],
  templateUrl: './pricing.component.html',
  styleUrls: ['./pricing.component.scss']
})
export class PricingComponent implements OnInit {
  billingType: 'monthly' | 'annual' = 'monthly';
  proPriceMonthly = '$99';
  proPriceAnnual = '$95.20';
  proBillingNote = '/month';

  isAuthenticated = false;
  currentPlanName = '';
  hasPendingRequest = false;
  agencyNameDialogVisible = false;
  agencyNameInput = '';

  constructor(
    private authService: AuthService,
    private userService: UserService,
    private subscriptionRequestService: SubscriptionRequestService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.isAuthenticated = this.authService.isAuthenticated();
    if (this.isAuthenticated) {
      this.userService.getMyPlan().subscribe({
        next: (res) => {
          if (res.data) {
            this.currentPlanName = res.data.planName;
          }
        },
        error: () => {}
      });

      this.subscriptionRequestService.getMine().subscribe({
        next: (res) => {
          this.hasPendingRequest = !!res.data?.some(r => r.status === 'Pending');
        },
        error: () => {}
      });
    }
  }

  setBilling(type: 'monthly' | 'annual'): void {
    this.billingType = type;
    if (type === 'annual') {
      this.proPriceMonthly = this.proPriceAnnual;
      this.proBillingNote = '/month (billed $1,142.40/year)';
    } else {
      this.proPriceMonthly = '$99';
      this.proBillingNote = '/month';
    }
  }

  isCurrentPlan(planName: string): boolean {
    return this.isAuthenticated && this.currentPlanName.toLowerCase() === planName.toLowerCase();
  }

  getCtaLabel(planName: string): string {
    if (!this.isAuthenticated) {
      if (planName === 'Free') return 'Get Started Free';
      if (planName === 'Pro') return 'Start Free Trial';
      return 'Get Started';
    }
    if (this.isCurrentPlan(planName)) return `✓ Your Current Plan`;
    if (this.hasPendingRequest) return 'Request Pending';
    if (planName === 'Free' && this.currentPlanName !== '') return 'Downgrade to Free';
    if (planName === 'Pro') return 'Request Pro';
    if (planName === 'Team') return 'Request Agency Upgrade';
    return 'Contact Sales';
  }

  // Still used by the Free plan card's routerLink; not superseded by requestUpgrade().
  getCtaRoute(planName: string): string {
    if (!this.isAuthenticated) {
      if (planName === 'Team') return '/contact';
      return '/auth/register';
    }
    if (this.isCurrentPlan(planName)) return '';
    if (planName === 'Team' || planName === 'Free') return '/contact';
    return '/contact';
  }

  requestUpgrade(planName: string): void {
    if (!this.isAuthenticated || this.hasPendingRequest || this.isCurrentPlan(planName)) return;

    if (planName === 'Team') {
      this.agencyNameInput = '';
      this.agencyNameDialogVisible = true;
    } else {
      this.submitRequest(planName);
    }
  }

  confirmAgencyName(): void {
    if (!this.agencyNameInput.trim()) return;
    this.agencyNameDialogVisible = false;
    this.submitRequest('Team', this.agencyNameInput.trim());
  }

  private submitRequest(planName: string, agencyName?: string): void {
    // Plan IDs are seeded (1=Free, 2=Pro, 3=Team) and stable — confirmed via SeedData.cs.
    const planId = planName === 'Pro' ? 2 : 3;
    this.subscriptionRequestService.create(planId, agencyName).subscribe({
      next: (res) => {
        if (res.success) {
          this.hasPendingRequest = true;
        } else {
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message ?? 'Request failed' });
        }
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Failed', detail: err?.error?.message ?? 'Request failed' });
      }
    });
  }
}
