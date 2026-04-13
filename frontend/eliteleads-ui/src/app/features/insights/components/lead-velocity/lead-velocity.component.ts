import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChartModule } from 'primeng/chart';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { DatePickerModule } from 'primeng/datepicker';
import { Subscription } from 'rxjs';
import { InsightsService } from '../../../../core/services/insights.service';
import { LeadVelocity, DatePreset } from '../../../../core/models/insights.model';

@Component({
  selector: 'app-lead-velocity',
  standalone: true,
  imports: [CommonModule, FormsModule, ChartModule, ButtonModule, SkeletonModule, DatePickerModule],
  templateUrl: './lead-velocity.component.html',
  styleUrl: './lead-velocity.component.scss'
})
export class LeadVelocityComponent implements OnInit {
  data: LeadVelocity | null = null;
  loading = false;
  activePreset: DatePreset = 'month';
  from = '';
  to = '';
  showCustom = false;
  customFrom: Date | null = null;
  customTo: Date | null = null;

  funnelChartData: any;
  timeInStageData: any;
  throughputData: any;
  horizontalOptions: any;
  verticalOptions: any;
  lineOptions: any;

  private loadSubscription?: Subscription;

  constructor(private insightsService: InsightsService) {}

  ngOnInit(): void {
    this.horizontalOptions = {
      indexAxis: 'y',
      responsive: true,
      maintainAspectRatio: false,
      plugins: { legend: { display: false } }
    };
    this.verticalOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: { legend: { display: false } }
    };
    this.lineOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: { legend: { position: 'bottom' } }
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
    this.loadSubscription = this.insightsService.getLeadVelocity(this.from, this.to).subscribe({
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

    this.funnelChartData = {
      labels: this.data.funnel.map(s => s.stageName),
      datasets: [{
        label: 'Leads in Stage',
        data: this.data.funnel.map(s => s.leadCount),
        backgroundColor: this.data.funnel.map(s => s.color || '#89b4fa')
      }]
    };

    this.timeInStageData = {
      labels: this.data.timeInStage.map(s => s.stageName),
      datasets: [{
        label: 'Avg Days',
        data: this.data.timeInStage.map(s => s.averageDays),
        backgroundColor: '#cba6f7'
      }]
    };

    this.throughputData = {
      labels: this.data.throughput.map(p => this.fmtLabel(p.date)),
      datasets: [
        { label: 'Entering', data: this.data.throughput.map(p => p.entering), borderColor: '#89b4fa', backgroundColor: 'rgba(137,180,250,0.1)', fill: true, tension: 0.3 },
        { label: 'Exiting', data: this.data.throughput.map(p => p.exiting), borderColor: '#f38ba8', backgroundColor: 'rgba(243,139,168,0.1)', fill: true, tension: 0.3 }
      ]
    };
  }

  private fmt(d: Date): string { return d.toISOString().slice(0, 10); }
  fmtLabel(dateStr: string): string {
    return new Date(dateStr).toLocaleDateString('en-US', { month: 'short', day: 'numeric', timeZone: 'UTC' });
  }
}
