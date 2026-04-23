import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { InputGroupModule } from 'primeng/inputgroup';
import { PasswordModule } from 'primeng/password';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { TagModule } from 'primeng/tag';
import { DividerModule } from 'primeng/divider';
import { CheckboxModule } from 'primeng/checkbox';
import { ConfirmationService } from 'primeng/api';
import { DataIntegrationService } from '../../../../core/services/data-integration.service';
import { ApiKeyResponseDto, ApiKeyCreatedDto, OutboundCredentialDto, UpsertCredentialDto } from '../../../../core/models/data-integration.model';

@Component({
  selector: 'app-api-config',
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
    InputGroupModule,
    PasswordModule,
    ConfirmDialogModule,
    TagModule,
    DividerModule,
    CheckboxModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './api-config.component.html',
  styleUrls: ['./api-config.component.scss']
})
export class ApiConfigComponent implements OnInit {
  // API Keys
  apiKeys: ApiKeyResponseDto[] = [];
  loadingApiKeys = true;
  showApiKeyDialog = false;
  apiKeyForm!: FormGroup;
  newApiKey: ApiKeyCreatedDto | null = null;
  showNewKeyAlert = false;

  // Credentials
  credentials: OutboundCredentialDto[] = [];
  loadingCredentials = true;
  showCredentialDialog = false;
  credentialForm!: FormGroup;
  editingCredentialId: number | null = null;

  constructor(
    private dataIntegrationService: DataIntegrationService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService,
    private fb: FormBuilder
  ) {
    this.initializeForms();
  }

  ngOnInit(): void {
    this.loadApiKeys();
    this.loadCredentials();
  }

  // ========== FORMS ==========

  initializeForms(): void {
    this.apiKeyForm = this.fb.group({
      keyName: ['', [Validators.required, Validators.minLength(3)]]
    });

    this.credentialForm = this.fb.group({
      serviceName: ['', [Validators.required, Validators.minLength(2)]],
      credentialValue: ['', [Validators.required, Validators.minLength(5)]],
      isActive: [true]
    });
  }

  // ========== API KEYS ==========

  loadApiKeys(): void {
    this.loadingApiKeys = true;
    this.dataIntegrationService.getApiKeys().subscribe({
      next: (response) => {
        this.apiKeys = response.data || [];
        this.loadingApiKeys = false;
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load API keys' });
        this.loadingApiKeys = false;
      }
    });
  }

  openApiKeyDialog(): void {
    this.apiKeyForm.reset();
    this.newApiKey = null;
    this.showNewKeyAlert = false;
    this.showApiKeyDialog = true;
  }

  createApiKey(): void {
    if (this.apiKeyForm.invalid) return;

    this.dataIntegrationService.createApiKey(this.apiKeyForm.value).subscribe({
      next: (response) => {
        this.newApiKey = response.data;
        this.showNewKeyAlert = true;
        this.loadApiKeys();
        this.messageService.add({ severity: 'success', summary: 'Success', detail: 'API key created' });
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to create API key' });
      }
    });
  }

  copyApiKey(key: string): void {
    navigator.clipboard.writeText(key);
    this.messageService.add({ severity: 'info', summary: 'Copied', detail: 'API key copied to clipboard' });
  }

  revokeApiKey(id: number): void {
    this.confirmationService.confirm({
      message: 'Are you sure you want to revoke this API key?',
      header: 'Confirm Revocation',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.dataIntegrationService.revokeApiKey(id).subscribe({
          next: () => {
            this.loadApiKeys();
            this.messageService.add({ severity: 'success', summary: 'Success', detail: 'API key revoked' });
          },
          error: () => {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to revoke API key' });
          }
        });
      }
    });
  }

  closeApiKeyDialog(): void {
    this.showApiKeyDialog = false;
    this.newApiKey = null;
    this.showNewKeyAlert = false;
  }

  // ========== CREDENTIALS ==========

  loadCredentials(): void {
    this.loadingCredentials = true;
    this.dataIntegrationService.getCredentials().subscribe({
      next: (response) => {
        this.credentials = response.data || [];
        this.loadingCredentials = false;
      },
      error: (err) => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load credentials' });
        this.loadingCredentials = false;
      }
    });
  }

  openCredentialDialog(credential?: OutboundCredentialDto): void {
    this.credentialForm.reset({ isActive: true });
    if (credential) {
      this.editingCredentialId = credential.credentialId;
      this.credentialForm.patchValue({
        serviceName: credential.serviceName,
        isActive: credential.isActive
      });
    } else {
      this.editingCredentialId = null;
    }
    this.showCredentialDialog = true;
  }

  saveCredential(): void {
    if (this.credentialForm.invalid) return;

    const dto: UpsertCredentialDto = {
      ...this.credentialForm.value,
      credentialId: this.editingCredentialId || undefined
    };

    this.dataIntegrationService.upsertCredential(dto).subscribe({
      next: () => {
        this.loadCredentials();
        this.showCredentialDialog = false;
        const action = this.editingCredentialId ? 'updated' : 'created';
        this.messageService.add({ severity: 'success', summary: 'Success', detail: `Credential ${action}` });
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save credential' });
      }
    });
  }

  deleteCredential(id: number): void {
    this.confirmationService.confirm({
      message: 'Are you sure you want to delete this credential?',
      header: 'Confirm Deletion',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.dataIntegrationService.deleteCredential(id).subscribe({
          next: () => {
            this.loadCredentials();
            this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Credential deleted' });
          },
          error: () => {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete credential' });
          }
        });
      }
    });
  }

  closeCredentialDialog(): void {
    this.showCredentialDialog = false;
    this.editingCredentialId = null;
  }
}
