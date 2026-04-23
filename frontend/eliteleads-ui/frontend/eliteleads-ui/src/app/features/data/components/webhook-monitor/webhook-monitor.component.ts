import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-webhook-monitor',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="card">
      <h5>Webhook Monitor</h5>
      <p class="text-muted">Configure and monitor outbound webhooks for real-time event delivery.</p>
      <p style="color: #ff9800; font-weight: 500;">🚀 Coming Soon - Feature in development</p>
    </div>
  `
})
export class WebhookMonitorComponent implements OnInit {
  ngOnInit(): void {}
}
