import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { SkeletonModule } from 'primeng/skeleton';
import { MessageModule } from 'primeng/message';
import { SuperAdminService } from '../../services/super-admin.service';
import { AgencySummaryDto } from '../../models/super-admin.model';

@Component({
  selector: 'app-agency-list',
  standalone: true,
  imports: [
    CommonModule,
    TableModule,
    ButtonModule,
    CardModule,
    SkeletonModule,
    MessageModule
  ],
  templateUrl: './agency-list.component.html',
  styleUrl: './agency-list.component.scss'
})
export class AgencyListComponent implements OnInit {
  agencies: AgencySummaryDto[] = [];
  loading = true;
  error = '';

  constructor(
    private service: SuperAdminService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadAgencies();
  }

  loadAgencies(): void {
    this.service.getAgencies().subscribe({
      next: (res) => {
        if (res.success && res.data) this.agencies = res.data;
        else this.error = res.message || 'Failed to load agencies.';
        this.loading = false;
      },
      error: () => {
        this.error = 'Failed to load agencies.';
        this.loading = false;
      }
    });
  }

  openDetail(agency: AgencySummaryDto): void {
    this.router.navigate(['/super-admin/agencies', agency.agencyId]);
  }
}
