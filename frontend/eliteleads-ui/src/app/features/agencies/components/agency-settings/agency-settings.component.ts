import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { MessageService } from 'primeng/api';
import { AgencyDashboardService } from '../../services/agency-dashboard.service';
import { AgencySettings } from '../../models/agency-dashboard.model';

@Component({
  selector: 'app-agency-settings',
  standalone: true,
  imports: [CommonModule, FormsModule, InputTextModule, ButtonModule, TagModule, MessageModule, ToastModule, SkeletonModule],
  providers: [MessageService],
  templateUrl: './agency-settings.component.html',
  styleUrl: './agency-settings.component.scss'
})
export class AgencySettingsComponent implements OnInit {
  settings: AgencySettings | null = null;
  loading = true;
  saving = false;
  editName = '';
  errorMsg = '';

  constructor(
    private agencyService: AgencyDashboardService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.agencyService.getSettings().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.settings = res.data;
          this.editName = res.data.agencyName;
        }
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  save(): void {
    this.errorMsg = '';
    if (!this.editName.trim()) {
      this.errorMsg = 'Agency name is required.';
      return;
    }
    this.saving = true;
    this.agencyService.updateSettings(this.editName.trim()).subscribe({
      next: () => {
        this.saving = false;
        if (this.settings) this.settings.agencyName = this.editName.trim();
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Agency name updated.' });
      },
      error: (err: any) => {
        this.saving = false;
        this.errorMsg = err.error?.message || 'Failed to save settings.';
      }
    });
  }

  get seatLabel(): string {
    if (!this.settings) return '';
    return this.settings.maxUsers === -1
      ? 'Unlimited'
      : `${this.settings.totalMembers} / ${this.settings.maxUsers}`;
  }

  get planSeverity(): 'success' | 'info' | 'warn' {
    const plan = this.settings?.planName?.toLowerCase();
    if (plan === 'team') return 'success';
    if (plan === 'pro') return 'info';
    return 'warn';
  }
}
