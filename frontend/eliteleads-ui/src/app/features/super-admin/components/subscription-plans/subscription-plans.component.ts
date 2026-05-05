import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { CardModule } from 'primeng/card';
import { CheckboxModule } from 'primeng/checkbox';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { SelectModule } from 'primeng/select';
import { SubscriptionPlanService } from '../../services/subscription-plan.service';
import { SubscriptionPlanDto } from '../../models/super-admin.model';

@Component({
  selector: 'app-subscription-plans',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    DialogModule,
    CardModule,
    CheckboxModule,
    InputNumberModule,
    InputTextModule,
    MessageModule,
    SkeletonModule,
    SelectModule
  ],
  templateUrl: './subscription-plans.component.html',
  styleUrl: './subscription-plans.component.scss'
})
export class SubscriptionPlansComponent implements OnInit {
  plans: SubscriptionPlanDto[] = [];
  selectedPlan: any;
  displayDialog: boolean = false;
  loading = true;
  error = '';

  constructor(private service: SubscriptionPlanService) {}

  ngOnInit(): void {
    this.loadPlans();
  }

  loadPlans(): void {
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

  editPlan(plan: SubscriptionPlanDto): void {
    this.selectedPlan = { ...plan };
    this.displayDialog = true;
  }

  savePlan(): void {
    if (!this.selectedPlan) return;
    const dto = {
      priceMonthly: this.selectedPlan.priceMonthly,
      maxLeads: this.selectedPlan.maxLeads,
      maxUsers: this.selectedPlan.maxUsers,
      quotaResetType: this.selectedPlan.quotaResetType,
      canUsePipeline: this.selectedPlan.canUsePipeline,
      canUseActivityLog: this.selectedPlan.canUseActivityLog,
      canExportData: this.selectedPlan.canExportData,
      canManageCampaigns: this.selectedPlan.canManageCampaigns,
      canUseRbac: this.selectedPlan.canUseRbac,
      canBypassMasking: this.selectedPlan.canBypassMasking,
      canAccessMarketplace: this.selectedPlan.canAccessMarketplace,
      isActive: this.selectedPlan.isActive
    };
    this.service.update(this.selectedPlan.planId, dto).subscribe({
      next: (res) => {
        if (res.success) {
          this.displayDialog = false;
          this.loadPlans();
        } else {
          this.error = res.message || 'Save failed.';
        }
      },
      error: () => { this.error = 'Save failed.'; }
    });
  }

  deletePlan(plan: SubscriptionPlanDto): void {
    if (confirm(`Are you sure you want to delete the "${plan.planName}" plan?`)) {
      this.service.delete(plan.planId).subscribe({
        next: (res) => {
          if (res.success) {
            this.loadPlans();
          } else {
            this.error = res.message || 'Delete failed.';
          }
        },
        error: () => { this.error = 'Delete failed.'; }
      });
    }
  }
}
