import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ChartModule } from 'primeng/chart';
import { TableModule } from 'primeng/table';
import { InventoryService } from '../../../../core/services/inventory.service';
import { LeadMapCountry, LeadMapData } from '../../../../core/models/inventory.model';

@Component({
  selector: 'app-interactive-map',
  standalone: true,
  imports: [CommonModule, ToastModule, SkeletonModule, TagModule, ChartModule, TableModule],
  providers: [MessageService],
  templateUrl: './interactive-map.component.html',
  styleUrl: './interactive-map.component.scss'
})
export class InteractiveMapComponent implements OnInit {
  loading = true;
  mapData: LeadMapData | null = null;
  chartData: any = null;
  chartOptions: any = null;

  constructor(
    private inventoryService: InventoryService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.inventoryService.getMapData().subscribe({
      next: res => {
        if (res.success) {
          this.mapData = res.data;
          this.buildChart(res.data.byCountry);
        }
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load location data' });
        this.loading = false;
      }
    });
  }

  get coveragePct(): number {
    if (!this.mapData || this.mapData.totalLeads === 0) return 0;
    return Math.round((this.mapData.leadsWithLocation / this.mapData.totalLeads) * 100);
  }

  get topCountries(): LeadMapCountry[] {
    return this.mapData?.byCountry.slice(0, 10) ?? [];
  }

  get unknownLeads(): number {
    if (!this.mapData) return 0;
    return this.mapData.totalLeads - this.mapData.leadsWithLocation;
  }

  private buildChart(countries: LeadMapCountry[]): void {
    const top7 = countries.slice(0, 7);
    const otherCount = countries.slice(7).reduce((s, c) => s + c.count, 0);

    const labels = [...top7.map(c => c.country)];
    const data = [...top7.map(c => c.count)];
    if (otherCount > 0) { labels.push('Other'); data.push(otherCount); }

    const palette = [
      '#6366f1', '#8b5cf6', '#a78bfa', '#4f46e5',
      '#7c3aed', '#c4b5fd', '#818cf8', '#94a3b8'
    ];

    this.chartData = {
      labels,
      datasets: [{
        data,
        backgroundColor: palette.slice(0, labels.length),
        borderWidth: 2,
        borderColor: '#1e1e2e'
      }]
    };

    this.chartOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          position: 'right',
          labels: { color: '#94a3b8', font: { size: 12 }, padding: 16 }
        }
      }
    };
  }
}
