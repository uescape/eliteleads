import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-bulk-import',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="card">
      <h5>Bulk Import Hub</h5>
      <p class="text-muted">Upload CSV files and import leads with column mapping and validation.</p>
      <p style="color: #ff9800; font-weight: 500;">🚀 Coming Soon - Feature in development</p>
    </div>
  `
})
export class BulkImportComponent implements OnInit {
  ngOnInit(): void {}
}
