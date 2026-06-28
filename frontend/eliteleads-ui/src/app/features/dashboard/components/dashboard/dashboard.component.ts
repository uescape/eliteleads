import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ChartModule } from 'primeng/chart';
import { DashboardService } from '../../../../core/services/dashboard.service';
import { Dashboard } from '../../../../core/models/dashboard.model';

@Component({
  selector: 'app-dashboard',
  imports: [
    CommonModule,
    RouterModule,
    CardModule,
    TableModule,
    TagModule,
    ChartModule
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  dashboard: Dashboard | null = null;
  loading = true;

  statusChartData: any;
  sourceChartData: any;
  chartOptions: any = {
    responsive: true,
    plugins: {
      legend: { position: 'bottom' }
    }
  };

  constructor(private dashboardService: DashboardService) {}

  ngOnInit(): void {
    this.dashboardService.getDashboard().subscribe({
      next: (res) => {
        this.dashboard = res.data!;
        this.buildCharts();
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      }
    });
  }

  private buildCharts(): void {
    if (!this.dashboard) return;

    if (this.dashboard.leadsByStatus.length > 0) {
      const statusColors = ['#42A5F5', '#66BB6A', '#FFA726', '#EF5350', '#AB47BC', '#26C6DA'];
      this.statusChartData = {
        labels: this.dashboard.leadsByStatus.map(s => s.statusName),
        datasets: [{
          data: this.dashboard.leadsByStatus.map(s => s.count),
          backgroundColor: statusColors.slice(0, this.dashboard.leadsByStatus.length)
        }]
      };
    }

    if (this.dashboard.leadsBySource.length > 0) {
      const sourceColors = ['#7E57C2', '#26A69A', '#FF7043', '#5C6BC0', '#8D6E63', '#78909C'];
      this.sourceChartData = {
        labels: this.dashboard.leadsBySource.map(s => s.sourceName),
        datasets: [{
          data: this.dashboard.leadsBySource.map(s => s.count),
          backgroundColor: sourceColors.slice(0, this.dashboard.leadsBySource.length)
        }]
      };
    }
  }

  getStatusSeverity(status: string | undefined): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status?.toLowerCase()) {
      case 'new': return 'info';
      case 'contacted': return 'warn';
      case 'qualified': return 'success';
      case 'lost': return 'danger';
      default: return 'secondary';
    }
  }
}
