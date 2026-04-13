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
import { ConversionReports, DatePreset } from '../../../../core/models/insights.model';

@Component({
  selector: 'app-conversion-reports',
  standalone: true,
  imports: [CommonModule, FormsModule, ChartModule, TableModule, ButtonModule, SkeletonModule, DatePickerModule],
  templateUrl: './conversion-reports.component.html',
  styleUrl: './conversion-reports.component.scss'
})
export class ConversionReportsComponent implements OnInit {
  data: ConversionReports | null = null;
  loading = false;
  activePreset: DatePreset = 'month';
  from = '';
  to = '';
  showCustom = false;
  customFrom: Date | null = null;
  customTo: Date | null = null;

  winLossTrendData: any;
  bySourceData: any;
  byMemberData: any;
  lineOptions: any;
  barOptions: any;

  private loadSubscription?: Subscription;

  constructor(private insightsService: InsightsService) {}

  ngOnInit(): void {
    this.lineOptions = { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'bottom' } } };
    this.barOptions = { responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } } };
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
    this.loadSubscription = this.insightsService.getConversionReports(this.from, this.to).subscribe({
      next: res => {
        this.loading = false;
        if (res.success && res.data) {
          this.data = res.data;
          this.buildCharts();
        }
      },
      error: () => { this.loading = false; }
    });
  }

  private buildCharts(): void {
    if (!this.data) return;

    this.winLossTrendData = {
      labels: this.data.winLoss.trend.map(p => this.fmtLabel(p.date)),
      datasets: [
        { label: 'Won', data: this.data.winLoss.trend.map(p => p.won), borderColor: '#a6e3a1', backgroundColor: 'rgba(166,227,161,0.1)', fill: true, tension: 0.3 },
        { label: 'Lost', data: this.data.winLoss.trend.map(p => p.lost), borderColor: '#f38ba8', backgroundColor: 'rgba(243,139,168,0.1)', fill: true, tension: 0.3 }
      ]
    };

    this.bySourceData = {
      labels: this.data.winLoss.bySource.map(s => s.sourceName),
      datasets: [{ label: 'Win Rate %', data: this.data.winLoss.bySource.map(s => s.winRate), backgroundColor: '#89b4fa' }]
    };

    this.byMemberData = {
      labels: this.data.winLoss.byMember.map(m => m.memberName),
      datasets: [{ label: 'Win Rate %', data: this.data.winLoss.byMember.map(m => m.winRate), backgroundColor: '#cba6f7' }]
    };
  }

  get roi() { return this.data?.marketplaceRoi; }

  private fmt(d: Date): string { return d.toISOString().slice(0, 10); }
  fmtLabel(dateStr: string): string {
    return new Date(dateStr).toLocaleDateString('en-US', { month: 'short', day: 'numeric', timeZone: 'UTC' });
  }
}
