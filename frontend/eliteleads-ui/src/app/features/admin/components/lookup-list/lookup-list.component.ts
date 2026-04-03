import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ConfirmationService, MessageService } from 'primeng/api';
import { LookupService } from '../../../../core/services/lookup.service';
import { Lookup, CreateLookupRequest, UpdateLookupRequest } from '../../../../core/models/lookup.model';

@Component({
  selector: 'app-lookup-list',
  imports: [
    CommonModule, FormsModule, TableModule, ButtonModule, InputTextModule,
    SelectModule, TagModule, DialogModule, MessageModule, ToastModule,
    ConfirmDialogModule, ToggleSwitchModule
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './lookup-list.component.html',
  styleUrl: './lookup-list.component.scss'
})
export class LookupListComponent implements OnInit {
  typeCodes: string[] = [];
  selectedTypeCode: string | null = null;
  typeCodeOptions: { label: string; value: string }[] = [];

  lookups: Lookup[] = [];
  loading = false;

  // Create/Edit dialog
  showDialog = false;
  isEditMode = false;
  editId: number | null = null;
  dialogError = '';
  formData: CreateLookupRequest = {
    typeCode: '', displayText: '', isActive: true
  };

  constructor(
    private lookupService: LookupService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadTypeCodes();
  }

  loadTypeCodes(): void {
    this.lookupService.getTypeCodes().subscribe({
      next: (res) => {
        this.typeCodes = res.data || [];
        this.typeCodeOptions = this.typeCodes.map(tc => ({
          label: tc.replace(/_/g, ' '),
          value: tc
        }));
        if (this.typeCodes.length > 0 && !this.selectedTypeCode) {
          this.selectedTypeCode = this.typeCodes[0];
          this.loadLookups();
        }
      }
    });
  }

  onTypeCodeChange(): void {
    this.loadLookups();
  }

  loadLookups(): void {
    if (!this.selectedTypeCode) return;
    this.loading = true;
    this.lookupService.getByTypeCode(this.selectedTypeCode, false).subscribe({
      next: (res) => {
        this.lookups = res.data || [];
        this.loading = false;
      },
      error: () => {
        this.loading = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load lookups' });
      }
    });
  }

  openCreateDialog(): void {
    this.isEditMode = false;
    this.editId = null;
    this.dialogError = '';
    this.formData = {
      typeCode: this.selectedTypeCode || '',
      displayText: '',
      isActive: true
    };
    this.showDialog = true;
  }

  openEditDialog(lookup: Lookup): void {
    this.isEditMode = true;
    this.editId = lookup.id;
    this.dialogError = '';
    this.formData = {
      typeCode: lookup.typeCode,
      subTypeCode: lookup.subTypeCode,
      displayText: lookup.displayText,
      valueText: lookup.valueText,
      description: lookup.description,
      customParam: lookup.customParam,
      parentId: lookup.parentId,
      isActive: lookup.isActive
    };
    this.showDialog = true;
  }

  saveLookup(): void {
    this.dialogError = '';

    if (this.isEditMode && this.editId) {
      const update: UpdateLookupRequest = {
        subTypeCode: this.formData.subTypeCode,
        displayText: this.formData.displayText,
        valueText: this.formData.valueText,
        description: this.formData.description,
        customParam: this.formData.customParam,
        parentId: this.formData.parentId,
        isActive: this.formData.isActive
      };
      this.lookupService.update(this.editId, update).subscribe({
        next: (res) => {
          if (res.success) {
            this.showDialog = false;
            this.loadLookups();
            this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Lookup updated' });
          } else {
            this.dialogError = res.message;
          }
        },
        error: (err) => { this.dialogError = err.error?.message || 'Update failed'; }
      });
    } else {
      this.lookupService.create(this.formData).subscribe({
        next: (res) => {
          if (res.success) {
            this.showDialog = false;
            this.loadLookups();
            this.loadTypeCodes();
            this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Lookup created' });
          } else {
            this.dialogError = res.message;
          }
        },
        error: (err) => { this.dialogError = err.error?.message || 'Create failed'; }
      });
    }
  }

  confirmDelete(lookup: Lookup): void {
    this.confirmationService.confirm({
      message: `Delete "${lookup.displayText}"?`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.lookupService.delete(lookup.id).subscribe({
          next: () => {
            this.loadLookups();
            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Lookup removed' });
          }
        });
      }
    });
  }
}
