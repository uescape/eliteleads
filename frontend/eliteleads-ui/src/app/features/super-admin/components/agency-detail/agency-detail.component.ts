import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { ButtonModule } from 'primeng/button';
import { SuperAdminService } from '../../services/super-admin.service';
import { SubscriptionPlanService } from '../../services/subscription-plan.service';
import { AgencyDetailDto, SubscriptionPlanDto } from '../../models/super-admin.model';

@Component({
  selector: 'app-agency-detail',
  standalone: true,
  imports: [
    CommonModule, FormsModule, RouterModule,
    CardModule, TableModule, InputNumberModule,
    SelectModule, MessageModule, SkeletonModule, ButtonModule
  ],
  templateUrl: './agency-detail.component.html',
  styleUrl: './agency-detail.component.scss'
})
export class AgencyDetailComponent implements OnInit {
  agency: AgencyDetailDto | null = null;
  plans: SubscriptionPlanDto[] = [];
  loading = true;
  error = '';

  // Inline edit state
  selectedPlanId: number | null = null;
  newQuotaUsed = 0;
  creditAmount = 0;
  creditReason = '';

  planSaveMsg = '';
  quotaSaveMsg = '';
  creditSaveMsg = '';
  planSaveError = '';
  quotaSaveError = '';
  creditSaveError = '';

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private service: SuperAdminService,
    private planService: SubscriptionPlanService
  ) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    this.planService.getAll().subscribe(res => {
      if (res.success && res.data) this.plans = res.data;
    });
    this.service.getAgencyDetail(id).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.agency = res.data;
          this.selectedPlanId = res.data.subscriptionPlanId;
          this.newQuotaUsed = 0;
        } else {
          this.error = res.message || 'Agency not found.';
        }
        this.loading = false;
      },
      error: () => {
        this.error = 'Failed to load agency.';
        this.loading = false;
      }
    });
  }

  get planOptions() {
    return this.plans.map(p => ({ label: p.planName, value: p.planId }));
  }

  savePlan(): void {
    if (!this.agency || this.selectedPlanId == null) return;
    this.planSaveMsg = '';
    this.planSaveError = '';
    this.service.updateAgencyPlan(this.agency.agencyId, this.selectedPlanId).subscribe({
      next: (res) => {
        if (res.success) {
          this.planSaveMsg = 'Plan updated.';
          this.agency!.planName = this.plans.find(p => p.planId === this.selectedPlanId)?.planName ?? null;
          this.agency!.subscriptionPlanId = this.selectedPlanId;
        } else {
          this.planSaveError = res.message || 'Failed to update plan.';
        }
      },
      error: () => { this.planSaveError = 'Failed to update plan.'; }
    });
  }

  saveQuota(): void {
    if (!this.agency) return;
    this.quotaSaveMsg = '';
    this.quotaSaveError = '';
    this.service.overrideAgencyQuota(this.agency.agencyId, this.newQuotaUsed).subscribe({
      next: (res) => {
        if (res.success) {
          this.quotaSaveMsg = 'Quota overridden for all members.';
          this.agency!.members.forEach(m => m.leadQuotaUsed = this.newQuotaUsed);
        } else {
          this.quotaSaveError = res.message || 'Failed to override quota.';
        }
      },
      error: () => { this.quotaSaveError = 'Failed to override quota.'; }
    });
  }

  saveCredit(): void {
    if (!this.agency || this.creditAmount === 0) return;
    this.creditSaveMsg = '';
    this.creditSaveError = '';
    this.service.adjustAgencyCredit(this.agency.agencyId, this.creditAmount, this.creditReason).subscribe({
      next: (res) => {
        if (res.success) {
          this.creditSaveMsg = `Credit adjusted by ${this.creditAmount > 0 ? '+' : ''}${this.creditAmount}.`;
          this.agency!.creditBalance += this.creditAmount;
          this.creditAmount = 0;
          this.creditReason = '';
        } else {
          this.creditSaveError = res.message || 'Failed to adjust credit.';
        }
      },
      error: () => { this.creditSaveError = 'Failed to adjust credit.'; }
    });
  }

  goBack(): void {
    this.router.navigate(['/super-admin/agencies']);
  }
}
