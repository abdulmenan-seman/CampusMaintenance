import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';

@Component({
  selector: 'app-reporter-profile',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './reporter-profile.component.html',
  styleUrl: './reporter-profile.component.scss',
})
export class ReporterProfileComponent {
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly user = this.auth.user;
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  readonly passwordForm = this.fb.nonNullable.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmNewPassword: ['', Validators.required],
  });

  async changePassword(): Promise<void> {
    this.errorMessage.set('');
    this.successMessage.set('');

    if (this.passwordForm.invalid || this.isSubmitting()) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    const { currentPassword, newPassword, confirmNewPassword } = this.passwordForm.getRawValue();

    if (newPassword !== confirmNewPassword) {
      this.errorMessage.set('New password and confirmation do not match.');
      return;
    }

    this.isSubmitting.set(true);
    try {
      await this.auth.changePassword({
        currentPassword,
        newPassword,
        confirmNewPassword,
      });

      this.successMessage.set('Password updated successfully.');
      this.passwordForm.reset();
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ?? err?.error?.title ?? 'Failed to update password. Verify your current password.'
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }
}
