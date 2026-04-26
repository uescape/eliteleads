import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ThemeToggleComponent } from '../../shared/components/theme-toggle/theme-toggle.component';
import { ContactService } from '../../core/services/contact.service';

@Component({
  selector: 'app-contact',
  standalone: true,
  imports: [CommonModule, FormsModule, ThemeToggleComponent],
  templateUrl: './contact.component.html',
  styleUrls: ['./contact.component.scss']
})
export class ContactComponent {
  name = '';
  email = '';
  message = '';
  submitted = false;
  loading = false;
  errors: Record<string, string> = {};

  constructor(private contactService: ContactService) {}

  submitForm(event: Event): void {
    event.preventDefault();
    this.errors = {};

    if (!this.validateForm()) {
      return;
    }

    this.loading = true;
    this.contactService.submitForm({
      name: this.name,
      email: this.email,
      message: this.message
    }).subscribe({
      next: () => {
        this.submitted = true;
        this.loading = false;
        this.name = '';
        this.email = '';
        this.message = '';
        setTimeout(() => {
          this.submitted = false;
        }, 5000);
      },
      error: () => {
        this.loading = false;
        this.errors['submit'] = 'Failed to send message. Please try again.';
      }
    });
  }

  private validateForm(): boolean {
    let isValid = true;

    if (!this.name.trim()) {
      this.errors['name'] = 'Please enter your name';
      isValid = false;
    }

    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!this.email.trim() || !emailRegex.test(this.email)) {
      this.errors['email'] = 'Please enter a valid email';
      isValid = false;
    }

    if (!this.message.trim()) {
      this.errors['message'] = 'Please enter a message';
      isValid = false;
    }

    return isValid;
  }
}
