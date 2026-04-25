import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ThemeToggleComponent } from '../../shared/components/theme-toggle/theme-toggle.component';

@Component({
  selector: 'app-pricing',
  standalone: true,
  imports: [CommonModule, ThemeToggleComponent],
  templateUrl: './pricing.component.html',
  styleUrls: ['./pricing.component.scss']
})
export class PricingComponent {
  billingType: 'monthly' | 'annual' = 'monthly';
  proPriceMonthly = '$99';
  proPriceAnnual = '$95.20';
  proBillingNote = '/month';

  setBilling(type: 'monthly' | 'annual'): void {
    this.billingType = type;
    if (type === 'annual') {
      this.proPriceMonthly = this.proPriceAnnual;
      this.proBillingNote = '/month (billed $1,142.40/year)';
    } else {
      this.proPriceMonthly = '$99';
      this.proBillingNote = '/month';
    }
  }
}
