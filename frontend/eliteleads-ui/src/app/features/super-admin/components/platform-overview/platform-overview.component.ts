import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CardModule } from 'primeng/card';
import { SkeletonModule } from 'primeng/skeleton';
import { MessageModule } from 'primeng/message';
import { SuperAdminService } from '../../services/super-admin.service';
import { PlatformOverviewDto } from '../../models/super-admin.model';

@Component({
  selector: 'app-platform-overview',
  standalone: true,
  imports: [CommonModule, CardModule, SkeletonModule, MessageModule],
  templateUrl: './platform-overview.component.html',
  styleUrl: './platform-overview.component.scss'
})
export class PlatformOverviewComponent implements OnInit {
  overview: PlatformOverviewDto | null = null;
  loading = true;
  error = '';

  constructor(private service: SuperAdminService) {}

  ngOnInit(): void {
    this.service.getOverview().subscribe({
      next: (res) => {
        if (res.success && res.data) this.overview = res.data;
        else this.error = res.message || 'Failed to load overview.';
        this.loading = false;
      },
      error: () => {
        this.error = 'Failed to load platform overview.';
        this.loading = false;
      }
    });
  }
}
