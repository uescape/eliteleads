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
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { InputGroupModule } from 'primeng/inputgroup';
import { MultiSelectModule } from 'primeng/multiselect';
import { TagModule } from 'primeng/tag';
import { CheckboxModule } from 'primeng/checkbox';
import { TooltipModule } from 'primeng/tooltip';
import { DividerModule } from 'primeng/divider';
import { DataIntegrationService } from '../../../../core/services/data-integration.service';
import { WebhookConfigDto, UpsertWebhookDto, WebhookLogDto } from '../../../../core/models/data-integration.model';

interface EventType {
  label: string;
  value: string;
}

@Component({
  selector: 'app-webhook-monitor',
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
    ConfirmDialogModule,
    InputGroupModule,
    MultiSelectModule,
    TagModule,
    TooltipModule,
    CheckboxModule,
    DividerModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './webhook-monitor.component.html',
  styleUrls: ['./webhook-monitor.component.scss']
})
export class WebhookMonitorComponent implements OnInit {
  // Webhooks
  webhooks: WebhookConfigDto[] = [];
  loadingWebhooks = true;
  showWebhookDialog = false;
  webhookForm!: FormGroup;
  editingWebhookId: number | null = null;

  // Event Logs
  webhookLogs: WebhookLogDto[] = [];
  loadingLogs = true;
  currentPage = 1;
  pageSize = 20;
  totalLogs = 0;
  selectedLogTab = 0; // 0=Outbound, 1=Inbound, 2=All
  expandedLogId: number | null = null;

  // Event Types
  eventTypes: EventType[] = [
    { label: 'Lead Acquired', value: 'LeadAcquired' },
    { label: 'Stage Changed', value: 'StageChanged' },
    { label: 'Task Completed', value: 'TaskCompleted' },
    { label: 'Campaign Status Changed', value: 'CampaignStatusChanged' },
    { label: 'Lead Imported', value: 'LeadImported' }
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
    this.loadWebhooks();
    this.loadLogs();
  }

  // ========== FORMS ==========

  initializeForm(): void {
    this.webhookForm = this.fb.group({
      url: ['', [Validators.required, Validators.pattern(/^https?:\/\/.+/)]],
      eventTypes: [[], Validators.required],
      secret: [''],
      isActive: [true]
    });
  }

  // ========== WEBHOOKS ==========

  loadWebhooks(): void {
    this.loadingWebhooks = true;
    this.dataIntegrationService.getWebhooks().subscribe({
      next: (response) => {
        this.webhooks = response.data || [];
        this.loadingWebhooks = false;
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load webhooks' });
        this.loadingWebhooks = false;
      }
    });
  }

  openWebhookDialog(webhook?: WebhookConfigDto): void {
    this.webhookForm.reset({ isActive: true });
    if (webhook) {
      this.editingWebhookId = webhook.webhookId;
      this.webhookForm.patchValue({
        url: webhook.url,
        eventTypes: webhook.eventTypes,
        isActive: webhook.isActive
      });
    } else {
      this.editingWebhookId = null;
    }
    this.showWebhookDialog = true;
  }

  saveWebhook(): void {
    if (this.webhookForm.invalid) return;

    const dto: UpsertWebhookDto = {
      ...this.webhookForm.value,
      webhookId: this.editingWebhookId || undefined
    };

    const isUpdate = !!this.editingWebhookId;
    const request = isUpdate
      ? this.dataIntegrationService.updateWebhook(this.editingWebhookId!, dto)
      : this.dataIntegrationService.createWebhook(dto);

    request.subscribe({
      next: () => {
        this.loadWebhooks();
        this.showWebhookDialog = false;
        const action = isUpdate ? 'updated' : 'created';
        this.messageService.add({ severity: 'success', summary: 'Success', detail: `Webhook ${action}` });
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save webhook' });
      }
    });
  }

  testWebhook(id: number): void {
    this.dataIntegrationService.testWebhook(id).subscribe({
      next: () => {
        this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Test webhook sent' });
        this.loadLogs();
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to test webhook' });
      }
    });
  }

  deleteWebhook(id: number): void {
    this.confirmationService.confirm({
      message: 'Are you sure you want to delete this webhook?',
      header: 'Confirm Deletion',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.dataIntegrationService.deleteWebhook(id).subscribe({
          next: () => {
            this.loadWebhooks();
            this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Webhook deleted' });
          },
          error: () => {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete webhook' });
          }
        });
      }
    });
  }

  closeWebhookDialog(): void {
    this.showWebhookDialog = false;
    this.editingWebhookId = null;
  }

  getEventTypeLabel(value: string): string {
    return this.eventTypes.find(et => et.value === value)?.label || value;
  }

  // ========== LOGS ==========

  loadLogs(): void {
    this.loadingLogs = true;
    this.dataIntegrationService.getWebhookLogs(this.currentPage, this.pageSize).subscribe({
      next: (response) => {
        this.webhookLogs = response.data.items || [];
        this.totalLogs = response.data.totalCount;
        this.loadingLogs = false;
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load logs' });
        this.loadingLogs = false;
      }
    });
  }

  onPageChange(event: any): void {
    this.currentPage = event.first / event.rows + 1;
    this.pageSize = event.rows;
    this.loadLogs();
  }

  getStatusSeverity(isSuccess: boolean): 'success' | 'danger' {
    return isSuccess ? 'success' : 'danger';
  }

  getStatusLabel(isSuccess: boolean): string {
    return isSuccess ? 'Success' : 'Failed';
  }

  toggleLogDetails(logId: number): void {
    this.expandedLogId = this.expandedLogId === logId ? null : logId;
  }

  getPayloadDisplay(payload: string): string {
    try {
      const parsed = JSON.parse(payload);
      return JSON.stringify(parsed, null, 2);
    } catch {
      return payload;
    }
  }
}
