import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { DrawerModule } from 'primeng/drawer';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { DividerModule } from 'primeng/divider';
import { LeadService } from '../../../core/services/lead.service';
import { Lead } from '../../../core/models/lead.model';

@Component({
  selector: 'app-lead-quick-view',
  standalone: true,
  imports: [CommonModule, RouterModule, DrawerModule, ButtonModule, TagModule, SkeletonModule, DividerModule],
  templateUrl: './lead-quick-view.component.html',
  styleUrls: ['./lead-quick-view.component.scss']
})
export class LeadQuickViewComponent implements OnChanges {
  @Input() leadId: number | null = null;
  @Input() visible = false;
  @Output() visibleChange = new EventEmitter<boolean>();
  @Output() editRequested = new EventEmitter<number>();

  lead: Lead | null = null;
  loading = false;

  constructor(private leadService: LeadService) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['visible'] && this.visible && this.leadId) {
      this.loadLead();
    }
    if (changes['leadId'] && this.leadId && this.visible) {
      this.loadLead();
    }
  }

  private loadLead(): void {
    this.loading = true;
    this.lead = null;
    this.leadService.getById(this.leadId!).subscribe({
      next: (res) => { this.lead = res.data ?? null; this.loading = false; },
      error: ()  => { this.loading = false; }
    });
  }

  close(): void {
    this.visible = false;
    this.visibleChange.emit(false);
  }

  getStatusSeverity(status?: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status?.toLowerCase()) {
      case 'new': return 'info';
      case 'contacted': return 'warn';
      case 'qualified': return 'success';
      case 'lost': return 'danger';
      default: return 'secondary';
    }
  }

  getRatingSeverity(rating?: string): 'danger' | 'warn' | 'info' | 'secondary' {
    if (rating === 'Hot') return 'danger';
    if (rating === 'Warm') return 'warn';
    if (rating === 'Cold') return 'info';
    return 'secondary';
  }
}
