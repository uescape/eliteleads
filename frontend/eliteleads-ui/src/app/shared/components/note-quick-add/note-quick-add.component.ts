import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DrawerModule } from 'primeng/drawer';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { DividerModule } from 'primeng/divider';
import { LeadService } from '../../../core/services/lead.service';

@Component({
  selector: 'app-note-quick-add',
  standalone: true,
  imports: [CommonModule, FormsModule, DrawerModule, ButtonModule, TextareaModule, MessageModule, SkeletonModule, DividerModule],
  templateUrl: './note-quick-add.component.html',
  styleUrls: ['./note-quick-add.component.scss']
})
export class NoteQuickAddComponent implements OnChanges {
  @Input() leadId: number | null = null;
  @Input() leadName = '';
  @Input() visible = false;
  @Output() visibleChange = new EventEmitter<boolean>();
  @Output() noteSaved = new EventEmitter<void>();

  noteText = '';
  saving = false;
  errorMsg = '';
  currentNote = '';
  loading = false;

  constructor(private leadService: LeadService) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['visible'] && this.visible && this.leadId) {
      this.noteText = '';
      this.errorMsg = '';
      this.loadCurrentNote();
    }
  }

  private loadCurrentNote(): void {
    this.loading = true;
    this.leadService.getById(this.leadId!).subscribe({
      next: (res) => { this.currentNote = res.data?.notes ?? ''; this.loading = false; },
      error: () => { this.loading = false; }
    });
  }

  save(): void {
    if (!this.noteText.trim()) return;
    this.saving = true;
    this.errorMsg = '';
    const timestamp = new Date().toLocaleString('en-US', { dateStyle: 'short', timeStyle: 'short' });
    const combined = `[${timestamp}] ${this.noteText.trim()}${this.currentNote ? '\n\n' + this.currentNote : ''}`;
    this.leadService.updateNotes(this.leadId!, combined).subscribe({
      next: () => {
        this.saving = false;
        this.noteText = '';
        this.noteSaved.emit();
        this.close();
      },
      error: () => {
        this.saving = false;
        this.errorMsg = 'Failed to save note. Please try again.';
      }
    });
  }

  close(): void {
    this.visible = false;
    this.visibleChange.emit(false);
  }
}
