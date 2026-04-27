import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { MarketplaceConfigService, UpdateMarketplaceConfigDto } from '../../services/marketplace-config.service';
import { MarketplaceConfigDto } from '../../models/super-admin.model';

@Component({
  selector: 'app-marketplace-config',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    CardModule,
    ButtonModule,
    InputNumberModule,
    CheckboxModule,
    MessageModule,
    SkeletonModule
  ],
  templateUrl: './marketplace-config.component.html',
  styleUrl: './marketplace-config.component.scss'
})
export class MarketplaceConfigComponent implements OnInit {
  config: MarketplaceConfigDto | null = null;
  loading = true;
  error = '';
  saveMsg = '';
  saveError = '';

  constructor(private service: MarketplaceConfigService) {}

  ngOnInit(): void {
    this.loadConfig();
  }

  loadConfig(): void {
    this.service.get().subscribe({
      next: (res) => {
        if (res.success && res.data) this.config = { ...res.data };
        else this.error = res.message || 'Failed to load config.';
        this.loading = false;
      },
      error: () => { this.error = 'Failed to load marketplace config.'; this.loading = false; }
    });
  }

  save(): void {
    if (!this.config) return;
    this.saveMsg = '';
    this.saveError = '';
    const dto: UpdateMarketplaceConfigDto = {
      creditsEarnedPerPublish: this.config.creditsEarnedPerPublish,
      quotaBoostPerPublish: this.config.quotaBoostPerPublish,
      costToAcquireLead: this.config.costToAcquireLead,
      minContributionRatio: this.config.minContributionRatio,
      isMarketplaceEnabled: this.config.isMarketplaceEnabled
    };
    this.service.update(dto).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.config = { ...res.data };
          this.saveMsg = 'Marketplace config saved.';
          // Clear message after 3 seconds
          setTimeout(() => { this.saveMsg = ''; }, 3000);
        } else {
          this.saveError = res.message || 'Save failed.';
        }
      },
      error: () => { this.saveError = 'Save failed.'; }
    });
  }
}
