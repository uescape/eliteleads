import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './landing.component.html',
  styleUrls: ['./landing.component.scss']
})
export class LandingComponent {
  features = [
    { icon: 'pi-bolt', title: 'High-Quality Leads', description: 'Access pre-qualified, verified leads that are ready to convert. No tire-kickers, no wasted time.' },
    { icon: 'pi-chart-bar', title: 'Organize & Prioritize', description: 'Manage your entire sales pipeline with custom stages, tasks, and full activity tracking.' },
    { icon: 'pi-users', title: 'Team Collaboration', description: 'Assign leads, share notes, and track progress with your entire team in real-time.' },
    { icon: 'pi-trending-up', title: 'Real Insights', description: 'See which leads convert, which sources perform best, and optimize your entire sales cycle.' }
  ];

  steps = [
    { number: '01', icon: 'pi-upload', title: 'Import Your Leads', description: 'Bring in leads via CSV upload, REST API, or live webhooks. Duplicate detection runs automatically.' },
    { number: '02', icon: 'pi-sliders-v', title: 'Manage Your Pipeline', description: 'Custom pipeline stages, task assignments, activity logs — everything in one dashboard.' },
    { number: '03', icon: 'pi-chart-line', title: 'Convert & Grow', description: 'Turn insights into action. Launch campaigns, tap the marketplace, and scale your agency.' }
  ];

  testimonials = [
    { initials: 'MK', name: 'Marcus K.', company: 'Apex Sales Group', quote: 'EliteLeads cut our lead qualification time in half. The pipeline view alone is worth the price.' },
    { initials: 'SR', name: 'Sarah R.', company: 'Momentum Agency', quote: 'We went from spreadsheets to a proper CRM overnight. The CSV import and dedup features are exceptional.' },
    { initials: 'JT', name: 'James T.', company: 'Vantage Partners', quote: 'The webhook integrations let us push leads from our forms directly into EliteLeads. Seamless.' }
  ];

  stats = [
    { value: '10K+', label: 'Leads Managed' },
    { value: '500+', label: 'Agencies' },
    { value: '99.9%', label: 'Uptime' }
  ];

  scrollToHowItWorks(): void {
    document.getElementById('how-it-works')?.scrollIntoView({ behavior: 'smooth' });
  }
}
