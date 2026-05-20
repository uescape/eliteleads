import { Component, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PopoverModule } from 'primeng/popover';
import { Popover } from 'primeng/popover';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { ProgressBarModule } from 'primeng/progressbar';
import { CampaignService } from '../../../core/services/campaign.service';
import { CampaignResponseDto, CampaignProgressDto } from '../../../core/models/campaign.model';

@Component({
  selector: 'app-campaign-quick-view',
  standalone: true,
  imports: [CommonModule, PopoverModule, TagModule, SkeletonModule, ProgressBarModule],
  templateUrl: './campaign-quick-view.component.html',
  styleUrls: ['./campaign-quick-view.component.scss']
})
export class CampaignQuickViewComponent {
  @ViewChild('op') overlayPanel!: Popover;

  campaign: CampaignResponseDto | null = null;
  progress: CampaignProgressDto | null = null;
  loading = false;

  constructor(private campaignService: CampaignService) {}

  show(event: Event, campaignId: number): void {
    this.campaign = null;
    this.progress = null;
    this.loading = true;
    this.overlayPanel.show(event);
    this.campaignService.getCampaign(campaignId).subscribe({
      next: (res) => {
        this.campaign = res.data ?? null;
        this.campaignService.getProgress(campaignId).subscribe({
          next: (pRes) => { this.progress = pRes.data ?? null; this.loading = false; },
          error: () => { this.loading = false; }
        });
      },
      error: () => { this.loading = false; }
    });
  }

  /** totalTasks = activeTasks + completedTasks (CampaignProgressDto has no totalTasks field) */
  get totalTasks(): number {
    if (!this.progress) return 0;
    return (this.progress.activeTasks ?? 0) + (this.progress.completedTasks ?? 0);
  }

  get taskPercent(): number {
    const total = this.totalTasks;
    if (!total) return 0;
    return Math.round((this.progress!.completedTasks / total) * 100);
  }

  getStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'secondary' {
    if (status === 'Active') return 'success';
    if (status === 'Paused') return 'warn';
    if (status === 'Completed') return 'info';
    return 'secondary'; // Draft
  }
}
