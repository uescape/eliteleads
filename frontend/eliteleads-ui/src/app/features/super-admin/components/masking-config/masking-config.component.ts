import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { MaskingConfigService, UpsertMaskingConfigDto } from '../../services/masking-config.service';
import { FieldMaskingConfigDto } from '../../models/super-admin.model';

interface EditRow extends FieldMaskingConfigDto { editing: boolean; }

@Component({
  selector: 'app-masking-config',
  standalone: true,
  imports: [CommonModule, FormsModule, MessageModule, SkeletonModule],
  templateUrl: './masking-config.component.html',
  styleUrl: './masking-config.component.scss'
})
export class MaskingConfigComponent implements OnInit {
  rows: EditRow[] = [];
  loading = true;
  error = '';
  globalMsg = '';
  globalError = '';

  newRow: UpsertMaskingConfigDto = this.emptyRow();
  addingNew = false;

  constructor(private service: MaskingConfigService) {}

  ngOnInit(): void {
    this.service.getAll().subscribe({
      next: (res) => {
        if (res.success && res.data) this.rows = res.data.map(r => ({ ...r, editing: false }));
        else this.error = res.message || 'Failed to load masking config.';
        this.loading = false;
      },
      error: () => { this.error = 'Failed to load masking config.'; this.loading = false; }
    });
  }

  startEdit(row: EditRow): void { row.editing = true; }

  cancelEdit(row: EditRow): void { row.editing = false; }

  saveEdit(row: EditRow): void {
    this.globalMsg = '';
    this.globalError = '';
    const dto: UpsertMaskingConfigDto = {
      entityName: row.entityName,
      fieldName: row.fieldName,
      maskingFormat: row.maskingFormat,
      maskPattern: row.maskPattern,
      appliesToPlans: row.appliesToPlans,
      isActive: row.isActive
    };
    this.service.update(row.configId, dto).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          Object.assign(row, res.data);
          row.editing = false;
        } else {
          this.globalError = res.message || 'Save failed.';
        }
      },
      error: () => { this.globalError = 'Save failed.'; }
    });
  }

  deleteRow(row: EditRow): void {
    if (!confirm(`Delete rule for ${row.entityName}.${row.fieldName}?`)) return;
    this.globalMsg = '';
    this.globalError = '';
    this.service.delete(row.configId).subscribe({
      next: (res) => {
        if (res.success) this.rows = this.rows.filter(r => r.configId !== row.configId);
        else this.globalError = res.message || 'Delete failed.';
      },
      error: () => { this.globalError = 'Delete failed.'; }
    });
  }

  startAdd(): void { this.addingNew = true; this.newRow = this.emptyRow(); }

  cancelAdd(): void { this.addingNew = false; }

  saveNew(): void {
    this.globalMsg = '';
    this.globalError = '';
    this.service.create(this.newRow).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.rows.push({ ...res.data, editing: false });
          this.addingNew = false;
          this.globalMsg = 'Rule added.';
        } else {
          this.globalError = res.message || 'Failed to add rule.';
        }
      },
      error: () => { this.globalError = 'Failed to add rule.'; }
    });
  }

  private emptyRow(): UpsertMaskingConfigDto {
    return { entityName: '', fieldName: '', maskingFormat: 'Partial', maskPattern: null, appliesToPlans: 'Free', isActive: true };
  }
}
