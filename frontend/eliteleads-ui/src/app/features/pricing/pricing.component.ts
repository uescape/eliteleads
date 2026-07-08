import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { UserService } from '../../core/services/user.service';
import { PlanInfo } from '../../core/models/user.model';

@Component({
  selector: 'app-pricing',
  standalone: true,
  imports: [CommonModule, RouterModule],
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

  constructor(
    private authService: AuthService,
    private userService: UserService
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
      return 'Contact Sales';
    }
    if (this.isCurrentPlan(planName)) return `✓ Your Current Plan`;
    if (planName === 'Free' && this.currentPlanName !== '') return 'Downgrade to Free';
    if (planName === 'Pro') return 'Upgrade to Pro';
    return 'Contact Sales';
  }

  getCtaRoute(planName: string): string {
    if (!this.isAuthenticated) {
      if (planName === 'Team') return '/contact';
      return '/auth/register';
    }
    if (this.isCurrentPlan(planName)) return '';
    if (planName === 'Team' || planName === 'Free') return '/contact';
    return '/contact';
  }
}
