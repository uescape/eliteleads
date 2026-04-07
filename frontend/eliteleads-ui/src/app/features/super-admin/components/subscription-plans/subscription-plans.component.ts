import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { CheckboxModule } from 'primeng/checkbox';
import { InputNumberModule } from 'primeng/inputnumber';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { SubscriptionPlanService } from '../../services/subscription-plan.service';
import { SubscriptionPlanDto } from '../../models/super-admin.model';

@Component({
  selector: 'app-subscription-plans',
  standalone: true,
  imports: [CommonModule, FormsModule, TableModule, CheckboxModule, InputNumberModule, MessageModule, SkeletonModule],
  templateUrl: './subscription-plans.component.html',
  styleUrl: './subscription-plans.component.scss'
})
export class SubscriptionPlansComponent implements OnInit {
  plans: SubscriptionPlanDto[] = [];
  loading = true;
  error = '';
  saveMessages: Record<number, string> = {};
  saveErrors: Record<number, string> = {};

  constructor(private service: SubscriptionPlanService) {}

  ngOnInit(): void {
    this.service.getAll().subscribe({
      next: (res) => {
        if (res.success && res.data) this.plans = res.data;
        else this.error = res.message || 'Failed to load plans.';
        this.loading = false;
      },
      error: () => {
        this.error = 'Failed to load plans.';
        this.loading = false;
      }
    });
  }

  savePlan(plan: SubscriptionPlanDto): void {
    this.saveMessages[plan.planId] = '';
    this.saveErrors[plan.planId] = '';
    const dto = {
      priceMonthly: plan.priceMonthly,
      maxLeads: plan.maxLeads,
      maxUsers: plan.maxUsers,
      quotaResetType: plan.quotaResetType,
      canUsePipeline: plan.canUsePipeline,
      canUseActivityLog: plan.canUseActivityLog,
      canExportData: plan.canExportData,
      canManageCampaigns: plan.canManageCampaigns,
      canUseRbac: plan.canUseRbac,
      canBypassMasking: plan.canBypassMasking,
      canAccessMarketplace: plan.canAccessMarketplace,
      isActive: plan.isActive
    };
    this.service.update(plan.planId, dto).subscribe({
      next: (res) => {
        if (res.success) this.saveMessages[plan.planId] = 'Saved.';
        else this.saveErrors[plan.planId] = res.message || 'Save failed.';
      },
      error: () => { this.saveErrors[plan.planId] = 'Save failed.'; }
    });
  }
}
