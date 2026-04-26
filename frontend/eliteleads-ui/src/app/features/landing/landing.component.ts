import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ThemeToggleComponent } from '../../shared/components/theme-toggle/theme-toggle.component';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [CommonModule, ThemeToggleComponent],
  templateUrl: './landing.component.html',
  styleUrls: ['./landing.component.scss']
})
export class LandingComponent {
  features = [
    {
      icon: '🎯',
      title: 'High-Quality Leads',
      description: 'Access pre-qualified, verified leads that are ready to convert. No tire-kickers.'
    },
    {
      icon: '📊',
      title: 'Organize & Prioritize',
      description: 'Manage your entire sales pipeline with custom stages, tasks, and activity tracking.'
    },
    {
      icon: '👥',
      title: 'Team Collaboration',
      description: 'Assign leads, share notes, and track progress with your entire team in real-time.'
    },
    {
      icon: '📈',
      title: 'Real Insights',
      description: 'See which leads convert, which sources perform best, and optimize your sales cycle.'
    }
  ];
}
