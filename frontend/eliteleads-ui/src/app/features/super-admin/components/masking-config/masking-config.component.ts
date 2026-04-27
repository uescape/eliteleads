import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import {
  MaskingConfigService,
  UpsertMaskingConfigDto,
} from '../../services/masking-config.service';
import { FieldMaskingConfigDto } from '../../models/super-admin.model';

interface EditRow extends FieldMaskingConfigDto {
  editing: boolean;
}

@Component({
  selector: 'app-masking-config',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    DialogModule,
    CardModule,
    InputTextModule,
    SelectModule,
    CheckboxModule,
    MessageModule,
    SkeletonModule,
  ],
  templateUrl: './masking-config.component.html',
  styleUrl: './masking-config.component.scss',
})
export class MaskingConfigComponent implements OnInit {
  rows: EditRow[] = [];
  loading = true;
  error = '';
  globalMsg = '';
  globalError = '';

  displayDialog: boolean = false;
  selectedRow: EditRow | null = null;
  isNew = false;

  maskingFormats = ['Partial', 'Full', 'Custom'];
  appliesToPlansOptions = [
    { label: 'Free', value: 'Free' },
    { label: 'Pro', value: 'Pro' },
    { label: 'Enterprise', value: 'Enterprise' },
    { label: 'All', value: 'All' },
  ];

  constructor(private service: MaskingConfigService) {}

  ngOnInit(): void {
    this.loadConfigs();
  }

  loadConfigs(): void {
    this.service.getAll().subscribe({
      next: (res) => {
        if (res.success && res.data)
          this.rows = res.data.map((r) => ({ ...r, editing: false }));
        else this.error = res.message || 'Failed to load masking config.';
        this.loading = false;
      },
      error: () => {
        this.error = 'Failed to load masking config.';
        this.loading = false;
      },
    });
  }

  editRow(row: EditRow): void {
    this.selectedRow = { ...row };
    this.isNew = false;
    this.displayDialog = true;
  }

  addNew(): void {
    this.selectedRow = {
      configId: 0,
      entityName: '',
      fieldName: '',
      maskingFormat: 'Partial',
      maskPattern: null,
      appliesToPlans: 'Free',
      isActive: true,
      editing: false,
    };
    this.isNew = true;
    this.displayDialog = true;
  }

  saveRow(): void {
    if (!this.selectedRow) return;
    this.globalMsg = '';
    this.globalError = '';

    const dto: UpsertMaskingConfigDto = {
      entityName: this.selectedRow.entityName,
      fieldName: this.selectedRow.fieldName,
      maskingFormat: this.selectedRow.maskingFormat,
      maskPattern: this.selectedRow.maskPattern,
      appliesToPlans: this.selectedRow.appliesToPlans,
      isActive: this.selectedRow.isActive,
    };

    const request = this.isNew
      ? this.service.create(dto)
      : this.service.update(this.selectedRow.configId, dto);

    request.subscribe({
      next: (res) => {
        if (res.success && res.data) {
          if (this.isNew) {
            this.rows.push({ ...res.data, editing: false });
          } else {
            const index = this.rows.findIndex(
              (r) => r.configId === this.selectedRow!.configId,
            );
            if (index > -1) this.rows[index] = { ...res.data, editing: false };
          }
          this.displayDialog = false;
        } else {
          this.globalError = res.message || 'Save failed.';
        }
      },
      error: () => {
        this.globalError = 'Save failed.';
      },
    });
  }

  deleteRow(row: EditRow): void {
    if (!confirm(`Delete rule for ${row.entityName}.${row.fieldName}?`)) return;
    this.globalMsg = '';
    this.globalError = '';
    this.service.delete(row.configId).subscribe({
      next: (res) => {
        if (res.success) {
          this.rows = this.rows.filter((r) => r.configId !== row.configId);
          this.globalMsg = 'Rule deleted.';
        } else {
          this.globalError = res.message || 'Delete failed.';
        }
      },
      error: () => {
        this.globalError = 'Delete failed.';
      },
    });
  }
}
