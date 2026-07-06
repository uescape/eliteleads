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
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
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
    SelectModule,
    ToastModule,
    ConfirmDialogModule
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './subscription-plans.component.html',
  styleUrl: './subscription-plans.component.scss'
})
export class SubscriptionPlansComponent implements OnInit {
  plans: SubscriptionPlanDto[] = [];
  selectedPlan: any;
  displayDialog = false;
  loading = true;
  error = '';
  saving = false;
  dialogError = '';

  constructor(
    private service: SubscriptionPlanService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService
  ) {}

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
    this.dialogError = '';
    this.displayDialog = true;
  }

  savePlan(): void {
    if (!this.selectedPlan) return;
    this.saving = true;
    this.dialogError = '';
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
        this.saving = false;
        if (res.success) {
          this.displayDialog = false;
          this.loadPlans();
          this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Plan "${this.selectedPlan.planName}" updated.` });
        } else {
          this.dialogError = res.message || 'Save failed.';
        }
      },
      error: () => {
        this.saving = false;
        this.dialogError = 'Save failed. Please try again.';
      }
    });
  }

  deletePlan(plan: SubscriptionPlanDto): void {
    this.confirmationService.confirm({
      message: `Delete the "${plan.planName}" plan? This cannot be undone.`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.service.delete(plan.planId).subscribe({
          next: (res) => {
            if (res.success) {
              this.loadPlans();
              this.messageService.add({ severity: 'success', summary: 'Deleted', detail: `Plan "${plan.planName}" deleted.` });
            } else {
              this.error = res.message || 'Delete failed.';
            }
          },
          error: () => { this.error = 'Delete failed.'; }
        });
      }
    });
  }
}
