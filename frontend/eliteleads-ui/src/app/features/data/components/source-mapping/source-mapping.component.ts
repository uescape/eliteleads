import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-source-mapping',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="card">
      <h5>Source Mapping</h5>
      <p class="text-muted">Save CSV column profiles and tag API keys/webhooks with source labels.</p>
      <p style="color: #ff9800; font-weight: 500;">🚀 Coming Soon - Feature in development</p>
    </div>
  `
})
export class SourceMappingComponent implements OnInit {
  ngOnInit(): void {}
}
