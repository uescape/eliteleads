import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { PopoverModule } from 'primeng/popover';
import { MessageService } from 'primeng/api';
import { MarketplaceService } from '../../../../core/services/marketplace.service';
import {
  MarketplaceListing,
  MarketplaceFilter,
  CreditBalance
} from '../../../../core/models/marketplace.model';

@Component({
  selector: 'app-marketplace-listings',
  standalone: true,
  imports: [CommonModule, FormsModule, TableModule, ButtonModule, InputTextModule, TagModule, ToastModule, PopoverModule],
  providers: [MessageService],
  templateUrl: './marketplace-listings.component.html',
  styleUrl: './marketplace-listings.component.scss'
})
export class MarketplaceListingsComponent implements OnInit {
  listings: MarketplaceListing[] = [];
  loading = true;
  totalCount = 0;
  page = 1;
  pageSize = 20;
  search = '';

  filter: MarketplaceFilter = {};
  filterPanelVisible = false;

  credits: CreditBalance | null = null;
  acquiringLeadId: number | null = null;

  constructor(
    private marketplaceService: MarketplaceService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.load();
    this.loadCredits();
  }

  load(): void {
    this.loading = true;
    this.marketplaceService.getListings({
      search: this.search,
      page: this.page,
      pageSize: this.pageSize,
      filters: this.filter
    }).subscribe({
      next: (res) => {
        this.listings = res.data?.items ?? [];
        this.totalCount = res.data?.totalCount ?? 0;
        this.loading = false;
      },
      error: (err) => {
        this.loading = false;
        this.messageService.add({ severity: 'error', summary: 'Failed', detail: err?.error?.message ?? 'Could not load listings.' });
      }
    });
  }

  loadCredits(): void {
    this.marketplaceService.getCreditBalance().subscribe({
      next: (res) => { this.credits = res.data ?? null; },
      error: () => {}
    });
  }

  onSearch(): void {
    this.page = 1;
    this.load();
  }

  applyFilter(): void {
    this.filterPanelVisible = false;
    this.page = 1;
    this.load();
  }

  clearFilter(): void {
    this.filter = {};
    this.page = 1;
    this.load();
  }

  onPageChange(event: { first: number; rows: number }): void {
    this.page = Math.floor(event.first / event.rows) + 1;
    this.pageSize = event.rows;
    this.load();
  }

  acquire(listing: MarketplaceListing): void {
    if (listing.isAcquired || this.acquiringLeadId === listing.leadId) return;
    this.acquiringLeadId = listing.leadId;
    this.marketplaceService.acquireLead(listing.leadId).subscribe({
      next: (res) => {
        this.acquiringLeadId = null;
        if (res.success) {
          this.messageService.add({ severity: 'success', summary: 'Acquired', detail: `${listing.maskedName} added to your pipeline.` });
          this.load();
          this.loadCredits();
        } else {
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message });
        }
      },
      error: (err) => {
        this.acquiringLeadId = null;
        this.messageService.add({ severity: 'error', summary: 'Failed', detail: err?.error?.message ?? 'Could not acquire lead.' });
      }
    });
  }
}
