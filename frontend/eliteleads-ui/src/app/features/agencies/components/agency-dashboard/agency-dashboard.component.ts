import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { ProgressBarModule } from 'primeng/progressbar';
import { SkeletonModule } from 'primeng/skeleton';
import { MessageModule } from 'primeng/message';
import { AgencyDashboardService } from '../../services/agency-dashboard.service';
import { AgencyDashboardDto, CampaignProgressDto } from '../../models/agency-dashboard.model';

@Component({
  selector: 'app-agency-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    CardModule,
    TableModule,
    ProgressBarModule,
    SkeletonModule,
    MessageModule
  ],
  templateUrl: './agency-dashboard.component.html',
  styleUrl: './agency-dashboard.component.scss'
})
export class AgencyDashboardComponent implements OnInit {
  dashboard: AgencyDashboardDto | null = null;
  loading = true;
  error = '';

  constructor(
    private dashboardService: AgencyDashboardService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.dashboardService.getDashboard().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.dashboard = res.data;
        } else {
          this.router.navigate(['/insights/dashboard']);
        }
        this.loading = false;
      },
      error: () => {
        this.loading = false;
        this.router.navigate(['/insights/dashboard']);
      }
    });
  }

  getWinRate(campaign: CampaignProgressDto): number {
    if (!campaign.totalLeads) return 0;
    return Math.round((campaign.wonLeads / campaign.totalLeads) * 100);
  }
}
