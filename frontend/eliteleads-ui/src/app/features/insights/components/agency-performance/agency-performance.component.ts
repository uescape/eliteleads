import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChartModule } from 'primeng/chart';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { DatePickerModule } from 'primeng/datepicker';
import { Subscription } from 'rxjs';
import { InsightsService } from '../../../../core/services/insights.service';
import { AgencyPerformance, DatePreset } from '../../../../core/models/insights.model';

@Component({
  selector: 'app-agency-performance',
  standalone: true,
  imports: [CommonModule, FormsModule, ChartModule, TableModule, ButtonModule, SkeletonModule, DatePickerModule],
  templateUrl: './agency-performance.component.html',
  styleUrl: './agency-performance.component.scss'
})
export class AgencyPerformanceComponent implements OnInit {
  data: AgencyPerformance | null = null;
  loading = false;
  activePreset: DatePreset = 'month';
  from = '';
  to = '';
  showCustom = false;
  customFrom: Date | null = null;
  customTo: Date | null = null;

  intakeChartData: any;
  creditTrendData: any;
  creditDonutData: any;
  chartOptions: any;
  donutOptions: any;

  totalMembers = 0;
  totalAcquired = 0;
  totalWon = 0;
  totalCredits = 0;

  private loadSubscription?: Subscription;

  constructor(private insightsService: InsightsService) {}

  ngOnInit(): void {
    this.chartOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: { legend: { position: 'bottom' } }
    };
    this.donutOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: { legend: { position: 'right' } }
    };
    this.applyPreset('month');
  }

  applyPreset(preset: DatePreset): void {
    this.activePreset = preset;
    this.showCustom = false;
    const now = new Date();
    switch (preset) {
      case 'week': {
        const wDiff = ((now.getDay() + 6) % 7);
        const wStart = new Date(now); wStart.setDate(now.getDate() - wDiff);
        this.from = this.fmt(wStart); this.to = this.fmt(now); break;
      }
      case 'month':
        this.from = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-01`;
        this.to = this.fmt(now); break;
      case 'quarter': {
        const q = Math.floor(now.getMonth() / 3);
        this.from = `${now.getFullYear()}-${String(q * 3 + 1).padStart(2, '0')}-01`;
        this.to = this.fmt(now); break;
      }
      case 'year':
        this.from = `${now.getFullYear()}-01-01`; this.to = this.fmt(now); break;
    }
    this.load();
  }

  toggleCustom(): void { this.showCustom = !this.showCustom; }

  applyCustom(): void {
    if (!this.customFrom || !this.customTo) return;
    this.activePreset = 'custom';
    this.showCustom = false;
    this.from = this.fmt(this.customFrom);
    this.to = this.fmt(this.customTo);
    this.load();
  }

  private load(): void {
    this.loadSubscription?.unsubscribe();
    this.loading = true;
    this.loadSubscription = this.insightsService.getAgencyPerformance(this.from, this.to).subscribe({
      next: res => {
        this.loading = false;
        if (res.success && res.data) {
          this.data = res.data;
          this.buildCharts();
          this.buildKpis();
        }
      },
      error: () => { this.loading = false; }
    });
  }

  private buildCharts(): void {
    if (!this.data) return;
    const COLORS = ['#89b4fa', '#cba6f7', '#fab387', '#a6e3a1', '#f38ba8', '#f9e2af'];

    this.intakeChartData = {
      labels: this.data.intakeTrend.map(p => this.fmtLabel(p.date)),
      datasets: [
        { label: 'Acquired', data: this.data.intakeTrend.map(p => p.acquired), backgroundColor: '#89b4fa', stack: 'intake' },
        { label: 'Imported', data: this.data.intakeTrend.map(p => p.imported), backgroundColor: '#fab387', stack: 'intake' },
        { label: 'Added', data: this.data.intakeTrend.map(p => p.added), backgroundColor: '#a6e3a1', stack: 'intake' }
      ]
    };

    this.creditTrendData = {
      labels: this.data.creditTrend.map(p => this.fmtLabel(p.date)),
      datasets: [{ label: 'Credits Spent', data: this.data.creditTrend.map(p => p.value), borderColor: '#cba6f7', backgroundColor: 'rgba(203,166,247,0.1)', fill: true, tension: 0.3 }]
    };

    this.creditDonutData = {
      labels: this.data.creditsByMember.map(m => m.memberName),
      datasets: [{ data: this.data.creditsByMember.map(m => m.creditsSpent), backgroundColor: COLORS }]
    };
  }

  private buildKpis(): void {
    if (!this.data) return;
    this.totalMembers = this.data.members.length;
    this.totalAcquired = this.data.members.reduce((s, m) => s + m.acquiredLeads, 0);
    this.totalWon = this.data.members.reduce((s, m) => s + m.wonLeads, 0);
    this.totalCredits = this.data.creditTrend.reduce((s, p) => s + p.value, 0);
  }

  private fmt(d: Date): string { return d.toISOString().slice(0, 10); }
  fmtLabel(dateStr: string): string {
    return new Date(dateStr).toLocaleDateString('en-US', { month: 'short', day: 'numeric', timeZone: 'UTC' });
  }
}
