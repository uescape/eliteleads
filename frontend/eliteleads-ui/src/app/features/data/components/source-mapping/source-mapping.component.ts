import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  OnInit
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  FormsModule,
  ReactiveFormsModule,
  FormBuilder,
  FormGroup,
  Validators
} from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DividerModule } from 'primeng/divider';
import { PanelModule } from 'primeng/panel';
import { InputNumberModule } from 'primeng/inputnumber';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ProgressBarModule } from 'primeng/progressbar';
import { MessageModule } from 'primeng/message';
import { DataIntegrationService } from '../../../../core/services/data-integration.service';
import {
  SourceMappingDto,
  UpsertSourceMappingDto,
  SourceDetectionRuleDto,
  CreateSourceDetectionRuleDto,
  UpdateSourceDetectionRuleDto,
  DetectionResultDto,
  TestDetectionRequestDto
} from '../../../../core/models/data-integration.model';

interface SelectOption {
  label: string;
  value: string;
}

@Component({
  selector: 'app-source-mapping',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    TableModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    TextareaModule,
    SkeletonModule,
    ToastModule,
    SelectModule,
    TagModule,
    TooltipModule,
    ConfirmDialogModule,
    DividerModule,
    PanelModule,
    InputNumberModule,
    ToggleSwitchModule,
    ProgressBarModule,
    MessageModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './source-mapping.component.html',
  styleUrls: ['./source-mapping.component.scss']
})
export class SourceMappingComponent implements OnInit {

  // ─── Mappings ─────────────────────────────────────────────────────────────
  sourceMappings: SourceMappingDto[] = [];
  loadingMappings = true;
  showMappingDialog = false;
  mappingForm!: FormGroup;
  editingMappingId: number | null = null;

  mappingTypes: SelectOption[] = [
    { label: 'CSV Column Profile', value: 'CSVColumnProfile' },
    { label: 'Source Label',       value: 'SourceLabel' },
    { label: 'Lead Tag',           value: 'LeadTag' },
    { label: 'Campaign Source',    value: 'CampaignSource' }
  ];

  // ─── Detection Rules ──────────────────────────────────────────────────────
  selectedMappingForRules: SourceMappingDto | null = null;
  detectionRules: SourceDetectionRuleDto[] = [];
  loadingRules = false;
  showRuleDialog = false;
  ruleForm!: FormGroup;
  editingRuleId: number | null = null;

  ruleTypeOptions: SelectOption[] = [
    { label: 'Field Match',    value: 'FieldMatch' },
    { label: 'Pattern Match',  value: 'PatternMatch' },
    { label: 'Custom Script',  value: 'CustomScript' }
  ];

  fieldNameOptions: SelectOption[] = [
    { label: 'Email',   value: 'Email' },
    { label: 'Phone',   value: 'Phone' },
    { label: 'Company', value: 'Company' },
    { label: 'Notes',   value: 'Notes' },
    { label: 'Custom',  value: 'Custom' }
  ];

  operatorOptions: SelectOption[] = [
    { label: 'Contains',    value: 'Contains' },
    { label: 'Equals',      value: 'Equals' },
    { label: 'Starts With', value: 'StartsWith' },
    { label: 'Regex Match', value: 'RegexMatch' }
  ];

  // ─── Test Panel ───────────────────────────────────────────────────────────
  showTestPanel = false;
  testFields = { email: '', phone: '', company: '', notes: '' };
  testResult: DetectionResultDto | null = null;
  testing = false;

  // ─── Saving indicator ─────────────────────────────────────────────────────
  saving = false;

  constructor(
    private dataIntegrationService: DataIntegrationService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService,
    private fb: FormBuilder,
    private cdr: ChangeDetectorRef
  ) {
    this.initForms();
  }

  ngOnInit(): void {
    this.loadMappings();
  }

  // ========== FORMS ==========

  initForms(): void {
    this.mappingForm = this.fb.group({
      mappingType: ['', Validators.required],
      name: ['', [Validators.required, Validators.minLength(2)]],
      targetId: [''],
      configJson: ['{}', Validators.required]
    });

    this.ruleForm = this.fb.group({
      ruleType:  ['FieldMatch',  Validators.required],
      fieldName: ['Email',       Validators.required],
      operator:  ['Contains',    Validators.required],
      value:     ['',            [Validators.required, Validators.maxLength(500)]],
      priority:  [100,           [Validators.required, Validators.min(1), Validators.max(9999)]],
      isActive:  [true]
    });
  }

  // ========== MAPPINGS ==========

  loadMappings(): void {
    this.loadingMappings = true;
    this.dataIntegrationService.getSourceMappings().subscribe({
      next: (response) => {
        this.sourceMappings = response.data || [];
        this.loadingMappings = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load mappings' });
        this.loadingMappings = false;
        this.cdr.markForCheck();
      }
    });
  }

  openMappingDialog(mapping?: SourceMappingDto): void {
    this.mappingForm.reset({ configJson: '{}' });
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
    if (this.mappingForm.invalid || this.saving) return;

    try {
      JSON.parse(this.mappingForm.value.configJson);
    } catch {
      this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Invalid JSON in configuration' });
      return;
    }

    this.saving = true;
    const dto: UpsertSourceMappingDto = {
      ...this.mappingForm.value,
      mappingId: this.editingMappingId || undefined,
      targetId: this.mappingForm.value.targetId ? parseInt(this.mappingForm.value.targetId) : undefined
    };

    const isUpdate = !!this.editingMappingId;
    this.dataIntegrationService.upsertSourceMapping(dto).subscribe({
      next: () => {
        this.loadMappings();
        this.showMappingDialog = false;
        this.saving = false;
        const action = isUpdate ? 'updated' : 'created';
        this.messageService.add({ severity: 'success', summary: 'Success', detail: `Mapping ${action}` });
        this.cdr.markForCheck();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save mapping' });
        this.saving = false;
        this.cdr.markForCheck();
      }
    });
  }

  deleteMapping(id: number): void {
    this.confirmationService.confirm({
      message: 'Delete this mapping? All associated detection rules will also be deleted.',
      header: 'Confirm Deletion',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.dataIntegrationService.deleteSourceMapping(id).subscribe({
          next: () => {
            if (this.selectedMappingForRules?.mappingId === id) {
              this.selectedMappingForRules = null;
              this.detectionRules = [];
            }
            this.loadMappings();
            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Mapping deleted' });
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

  // ========== DETECTION RULES ==========

  selectMappingForRules(mapping: SourceMappingDto): void {
    this.selectedMappingForRules = mapping;
    this.showTestPanel = false;
    this.testResult = null;
    this.loadRules();
  }

  loadRules(): void {
    if (!this.selectedMappingForRules) return;
    this.loadingRules = true;
    this.dataIntegrationService.getDetectionRules(this.selectedMappingForRules.mappingId).subscribe({
      next: (response) => {
        this.detectionRules = response.data || [];
        this.loadingRules = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load detection rules' });
        this.loadingRules = false;
        this.cdr.markForCheck();
      }
    });
  }

  openRuleDialog(rule?: SourceDetectionRuleDto): void {
    this.ruleForm.reset({
      ruleType: 'FieldMatch', fieldName: 'Email', operator: 'Contains',
      value: '', priority: 100, isActive: true
    });
    if (rule) {
      this.editingRuleId = rule.sourceDetectionRuleId;
      this.ruleForm.patchValue({
        ruleType:  rule.ruleType,
        fieldName: rule.fieldName,
        operator:  rule.operator,
        value:     rule.value,
        priority:  rule.priority,
        isActive:  rule.isActive
      });
    } else {
      this.editingRuleId = null;
    }
    this.showRuleDialog = true;
  }

  saveRule(): void {
    if (this.ruleForm.invalid || !this.selectedMappingForRules || this.saving) return;

    this.saving = true;
    const fv = this.ruleForm.value;

    if (this.editingRuleId !== null) {
      const dto: UpdateSourceDetectionRuleDto = {
        ruleType: fv.ruleType, fieldName: fv.fieldName,
        operator: fv.operator, value: fv.value,
        priority: fv.priority, isActive: fv.isActive
      };
      this.dataIntegrationService.updateDetectionRule(this.editingRuleId, dto).subscribe({
        next: () => this.onRuleSaved('updated'),
        error: () => this.onRuleError()
      });
    } else {
      const dto: CreateSourceDetectionRuleDto = {
        mappingId: this.selectedMappingForRules.mappingId,
        ruleType: fv.ruleType, fieldName: fv.fieldName,
        operator: fv.operator, value: fv.value,
        priority: fv.priority, isActive: fv.isActive
      };
      this.dataIntegrationService.createDetectionRule(this.selectedMappingForRules.mappingId, dto).subscribe({
        next: () => this.onRuleSaved('created'),
        error: () => this.onRuleError()
      });
    }
  }

  private onRuleSaved(action: string): void {
    this.loadRules();
    this.showRuleDialog = false;
    this.saving = false;
    this.messageService.add({ severity: 'success', summary: 'Success', detail: `Rule ${action}` });
    this.cdr.markForCheck();
  }

  private onRuleError(): void {
    this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save rule' });
    this.saving = false;
    this.cdr.markForCheck();
  }

  deleteRule(ruleId: number): void {
    this.confirmationService.confirm({
      message: 'Delete this detection rule?',
      header: 'Confirm',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.dataIntegrationService.deleteDetectionRule(ruleId).subscribe({
          next: () => {
            this.loadRules();
            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Rule deleted' });
          },
          error: () => {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete rule' });
          }
        });
      }
    });
  }

  closeRuleDialog(): void {
    this.showRuleDialog = false;
    this.editingRuleId = null;
  }

  // ========== TEST PANEL ==========

  toggleTestPanel(): void {
    this.showTestPanel = !this.showTestPanel;
    if (!this.showTestPanel) this.testResult = null;
  }

  runTest(): void {
    this.testing = true;
    this.testResult = null;
    const request: TestDetectionRequestDto = {
      email:   this.testFields.email   || undefined,
      phone:   this.testFields.phone   || undefined,
      company: this.testFields.company || undefined,
      notes:   this.testFields.notes   || undefined,
      customFields: {}
    };
    this.dataIntegrationService.testDetection(request).subscribe({
      next: (response) => {
        this.testResult = response.data;
        this.testing = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Test failed' });
        this.testing = false;
        this.cdr.markForCheck();
      }
    });
  }

  clearTest(): void {
    this.testFields = { email: '', phone: '', company: '', notes: '' };
    this.testResult = null;
  }

  // ========== HELPERS ==========

  trackByMappingId(_: number, m: SourceMappingDto): number { return m.mappingId; }
  trackByRuleId(_: number, r: SourceDetectionRuleDto): number { return r.sourceDetectionRuleId; }

  getMappingTypeLabel(value: string): string {
    return this.mappingTypes.find(mt => mt.value === value)?.label || value;
  }

  getOperatorLabel(value: string): string {
    return this.operatorOptions.find(o => o.value === value)?.label || value;
  }

  getRuleTypeSeverity(type: string): 'info' | 'success' | 'warn' {
    return type === 'RegexMatch' ? 'warn' : type === 'PatternMatch' ? 'success' : 'info';
  }

  getConfidenceColor(conf: number): string {
    if (conf >= 1.0) return '#22c55e';
    if (conf >= 0.7) return '#f59e0b';
    return '#ef4444';
  }

  getConfidenceSeverity(conf: number): 'success' | 'warn' | 'danger' {
    if (conf >= 1.0) return 'success';
    if (conf >= 0.7) return 'warn';
    return 'danger';
  }

  formatJson(jsonString: string): string {
    try {
      return JSON.stringify(JSON.parse(jsonString), null, 2);
    } catch {
      return jsonString;
    }
  }
}
