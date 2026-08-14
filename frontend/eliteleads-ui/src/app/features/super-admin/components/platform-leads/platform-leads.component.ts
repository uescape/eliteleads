import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FileUploadModule } from 'primeng/fileupload';
import { ButtonModule } from 'primeng/button';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { PlatformLeadsService, ImportResult } from '../../../../core/services/platform-leads.service';

@Component({
  selector: 'app-platform-leads',
  standalone: true,
  imports: [CommonModule, FileUploadModule, ButtonModule, MessageModule, ToastModule],
  providers: [MessageService],
  templateUrl: './platform-leads.component.html'
})
export class PlatformLeadsComponent {
  uploading = false;
  lastResult: ImportResult | null = null;

  constructor(
    private platformLeadsService: PlatformLeadsService,
    private messageService: MessageService
  ) {}

  onUpload(event: { files: File[] }): void {
    const file = event.files?.[0];
    if (!file) return;

    this.uploading = true;
    this.lastResult = null;
    this.platformLeadsService.upload(file).subscribe({
      next: (res) => {
        this.uploading = false;
        this.lastResult = res.data ?? null;
        this.messageService.add({
          severity: 'success',
          summary: 'Import Complete',
          detail: res.message
        });
      },
      error: (err) => {
        this.uploading = false;
        this.messageService.add({
          severity: 'error',
          summary: 'Import Failed',
          detail: err?.error?.message ?? 'Could not import the file.'
        });
      }
    });
  }
}
