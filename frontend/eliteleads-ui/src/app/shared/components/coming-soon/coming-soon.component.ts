import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-coming-soon',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="coming-soon-wrapper">
      <div class="coming-soon-card">
        <i class="pi pi-wrench coming-soon-icon"></i>
        <h2 class="coming-soon-title">{{ title }}</h2>
        <p class="coming-soon-message">This screen is coming soon.</p>
      </div>
    </div>
  `,
  styles: [`
    .coming-soon-wrapper {
      display: flex;
      align-items: center;
      justify-content: center;
      height: 100%;
      min-height: 400px;
    }
    .coming-soon-card {
      text-align: center;
      padding: 3rem 4rem;
      background: var(--surface-card);
      border-radius: 12px;
      box-shadow: var(--card-shadow);
    }
    .coming-soon-icon {
      font-size: 3rem;
      color: var(--primary-color);
      margin-bottom: 1rem;
    }
    .coming-soon-title {
      font-size: 1.5rem;
      font-weight: 600;
      margin: 0 0 0.5rem;
      color: var(--text-color);
    }
    .coming-soon-message {
      color: var(--text-color-secondary);
      margin: 0;
    }
  `]
})
export class ComingSoonComponent implements OnInit {
  title = '';

  constructor(private route: ActivatedRoute) {}

  ngOnInit(): void {
    this.title = this.route.snapshot.data['title'] ?? 'Coming Soon';
  }
}
