import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { DropdownModule } from 'primeng/dropdown';
import { InputTextareaModule } from 'primeng/inputtextarea';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DataIntegrationService } from '../../../../core/services/data-integration.service';
import { SourceMappingDto, UpsertSourceMappingDto } from '../../../../core/models/data-integration.model';

interface MappingType {
  label: string;
  value: string;
}

@Component({
  selector: 'app-source-mapping',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    TableModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SkeletonModule,
    ToastModule,
    DropdownModule,
    InputTextareaModule,
    TagModule,
    TooltipModule,
    ConfirmDialogModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './source-mapping.component.html',
  styleUrls: ['./source-mapping.component.scss']
})
export class SourceMappingComponent implements OnInit {
  // Mappings
  sourceMappings: SourceMappingDto[] = [];
  loadingMappings = true;
  showMappingDialog = false;
  mappingForm!: FormGroup;
  editingMappingId: number | null = null;

  // Mapping Types
  mappingTypes: MappingType[] = [
    { label: 'CSV Column Profile', value: 'CSVColumnProfile' },
    { label: 'Source Label', value: 'SourceLabel' },
    { label: 'Lead Tag', value: 'LeadTag' },
    { label: 'Campaign Source', value: 'CampaignSource' }
  ];

  constructor(
    private dataIntegrationService: DataIntegrationService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService,
    private fb: FormBuilder
  ) {
    this.initializeForm();
  }

  ngOnInit(): void {
    this.loadMappings();
  }

  // ========== FORMS ==========

  initializeForm(): void {
    this.mappingForm = this.fb.group({
      mappingType: ['', Validators.required],
      name: ['', [Validators.required, Validators.minLength(2)]],
      targetId: [''],
      configJson: ['', Validators.required]
    });
  }

  // ========== MAPPINGS ==========

  loadMappings(): void {
    this.loadingMappings = true;
    this.dataIntegrationService.getSourceMappings().subscribe({
      next: (response) => {
        this.sourceMappings = response.data || [];
        this.loadingMappings = false;
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load mappings' });
        this.loadingMappings = false;
      }
    });
  }

  openMappingDialog(mapping?: SourceMappingDto): void {
    this.mappingForm.reset();
    if (mapping) {
      this.editingMappingId = mapping.mappingId;
      this.mappingForm.patchValue({
        mappingType: mapping.mappingType,
        name: mapping.name,
        targetId: mapping.targetId || '',
        configJson: this.formatJson(mapping.configJson)
      });
    } else {
      this.editingMappingId = null;
    }
    this.showMappingDialog = true;
  }

  saveMapping(): void {
    if (this.mappingForm.invalid) return;

    try {
      // Validate JSON before saving
      JSON.parse(this.mappingForm.value.configJson);
    } catch {
      this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Invalid JSON in configuration' });
      return;
    }

    const dto: UpsertSourceMappingDto = {
      ...this.mappingForm.value,
      mappingId: this.editingMappingId || undefined,
      targetId: this.mappingForm.value.targetId ? parseInt(this.mappingForm.value.targetId) : undefined
    };

    const isUpdate = !!this.editingMappingId;
    const request = isUpdate
      ? this.dataIntegrationService.upsertSourceMapping(dto)
      : this.dataIntegrationService.upsertSourceMapping(dto);

    request.subscribe({
      next: () => {
        this.loadMappings();
        this.showMappingDialog = false;
        const action = isUpdate ? 'updated' : 'created';
        this.messageService.add({ severity: 'success', summary: 'Success', detail: `Mapping ${action}` });
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save mapping' });
      }
    });
  }

  deleteMapping(id: number): void {
    this.confirmationService.confirm({
      message: 'Are you sure you want to delete this mapping?',
      header: 'Confirm Deletion',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.dataIntegrationService.deleteSourceMapping(id).subscribe({
          next: () => {
            this.loadMappings();
            this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Mapping deleted' });
          },
          error: () => {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete mapping' });
          }
        });
      }
    });
  }

  closeMappingDialog(): void {
    this.showMappingDialog = false;
    this.editingMappingId = null;
  }

  getMappingTypeLabel(value: string): string {
    return this.mappingTypes.find(mt => mt.value === value)?.label || value;
  }

  formatJson(jsonString: string): string {
    try {
      return JSON.stringify(JSON.parse(jsonString), null, 2);
    } catch {
      return jsonString;
    }
  }
}
