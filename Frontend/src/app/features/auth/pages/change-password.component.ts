import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { ApiProblem } from '../../../core/auth/models/auth.models';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <main class="auth-page">
      <section class="auth-card" aria-labelledby="change-pwd-title">
        <p class="eyebrow">SECURITY REQUIREMENT</p>
        <h1 id="change-pwd-title">Update Your Password</h1>
        <p class="intro">
          Your account was provisioned with a temporary password. You must set a new secure password before continuing.
        </p>

        @if (successMessage()) {
          <div class="success-banner" role="status">
            <svg viewBox="0 0 20 20" fill="currentColor" width="20" height="20">
              <path fill-rule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm3.707-9.293a1 1 0 00-1.414-1.414L9 10.586 7.707 9.293a1 1 0 00-1.414 1.414l2 2a1 1 0 001.414 0l4-4z" clip-rule="evenodd"/>
            </svg>
            <span>{{ successMessage() }}</span>
          </div>
        } @else {
          <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
            <label for="currentPassword">Current (Temporary) Password</label>
            <input
              id="currentPassword"
              type="password"
              autocomplete="current-password"
              formControlName="currentPassword"
              placeholder="Enter temporary password"
            />

            <label for="newPassword">New Password</label>
            <input
              id="newPassword"
              type="password"
              autocomplete="new-password"
              formControlName="newPassword"
              placeholder="At least 8 characters"
            />
            @if (form.controls.newPassword.errors?.['minlength'] && form.controls.newPassword.touched) {
              <span class="field-error">New password must be at least 8 characters.</span>
            }

            <label for="confirmNewPassword">Confirm New Password</label>
            <input
              id="confirmNewPassword"
              type="password"
              autocomplete="new-password"
              formControlName="confirmNewPassword"
              placeholder="Re-enter new password"
            />
            @if (passwordsMismatch && form.controls.confirmNewPassword.touched) {
              <span class="field-error">Passwords do not match.</span>
            }

            @if (errorMessage()) {
              <p class="error" role="alert">{{ errorMessage() }}</p>
            }

            <button type="submit" [disabled]="form.invalid || passwordsMismatch || isSubmitting()">
              {{ isSubmitting() ? 'Updating Password…' : 'Set New Password' }}
            </button>
          </form>

          <div class="footer-actions">
            <button type="button" class="btn-link" (click)="signOut()">Sign in as a different user</button>
          </div>
        }
      </section>
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; color: #17212b; }
    .auth-page { min-height: 100vh; display: grid; place-items: center; padding: 24px; background: #f3f6f8; }
    .auth-card { width: min(100%, 460px); padding: 40px; border: 1px solid #e1e7eb; border-radius: 18px; background: #fff; box-shadow: 0 18px 50px #19344a12; }
    .eyebrow { margin: 0 0 14px; color: #b45309; font-size: 12px; font-weight: 800; letter-spacing: .14em; }
    h1 { margin: 0; font-size: 26px; letter-spacing: -.03em; }
    .intro { margin: 10px 0 24px; color: #65717a; line-height: 1.5; font-size: 14px; }
    form { display: grid; gap: 8px; }
    label { margin-top: 8px; font-size: 13px; font-weight: 650; }
    input { width: 100%; box-sizing: border-box; padding: 11px 14px; border: 1px solid #cbd5da; border-radius: 9px; font: inherit; font-size: 14px; }
    input:focus { outline: 3px solid #2563eb26; border-color: #2563eb; }
    button[type="submit"] { margin-top: 16px; padding: 13px; border: 0; border-radius: 9px; background: #2563eb; color: white; font: inherit; font-weight: 700; cursor: pointer; transition: background .15s; }
    button[type="submit"]:hover:not(:disabled) { background: #1d4ed8; }
    button:disabled { opacity: .58; cursor: not-allowed; }
    .field-error { color: #dc2626; font-size: 12px; margin-top: 2px; }
    .error { margin: 10px 0 0; color: #b42318; font-size: 14px; }
    .success-banner { display: flex; align-items: center; gap: 10px; padding: 14px 18px; border-radius: 10px; background: #ecfdf5; border: 1px solid #a7f3d0; color: #065f46; font-size: 14px; font-weight: 500; }
    .footer-actions { margin-top: 20px; text-align: center; }
    .btn-link { background: none; border: none; color: #64748b; font-size: 13px; cursor: pointer; text-decoration: underline; }
    .btn-link:hover { color: #0f172a; }
  `,
})
export class ChangePasswordComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');

  readonly form = this.fb.nonNullable.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmNewPassword: ['', Validators.required],
  });

  get passwordsMismatch(): boolean {
    const { newPassword, confirmNewPassword } = this.form.getRawValue();
    return !!confirmNewPassword && newPassword !== confirmNewPassword;
  }

  async submit(): Promise<void> {
    this.errorMessage.set('');
    if (this.form.invalid || this.passwordsMismatch || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    const { currentPassword, newPassword, confirmNewPassword } = this.form.getRawValue();

    try {
      await this.auth.changePassword({
        currentPassword,
        newPassword,
        confirmNewPassword,
      });

      this.successMessage.set('Password updated successfully! Redirecting to your workspace...');
      const user = this.auth.user();
      const targetRoute = this.defaultRoute(user?.roles || []);
      setTimeout(() => {
        void this.router.navigateByUrl(targetRoute);
      }, 1500);
    } catch (error) {
      if (error instanceof HttpErrorResponse) {
        const problem = error.error as ApiProblem;
        this.errorMessage.set(
          problem?.detail ?? problem?.title ?? 'Failed to update password. Please check your current password.'
        );
      } else {
        this.errorMessage.set('Could not contact the security service. Please try again.');
      }
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async signOut(): Promise<void> {
    await this.auth.logout();
    await this.router.navigateByUrl('/auth/login');
  }

  private defaultRoute(roles: readonly string[]): string {
    if (roles.includes('SystemAdmin')) return '/system-admin/dashboard';
    if (roles.includes('CentralAdmin')) return '/central-admin/dashboard';
    if (roles.includes('CampusAdmin')) return '/campus-admin/dashboard';
    if (roles.includes('Technician')) return '/technician/dashboard';
    return '/reporter/dashboard';
  }
}
