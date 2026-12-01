import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiProblem } from '../../../core/auth/models/auth.models';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');
  readonly showPassword = signal(false);

  readonly form = this.formBuilder.nonNullable.group({
    credential: ['', Validators.required],
    password: ['', Validators.required],
  });

  togglePasswordVisibility(): void {
    this.showPassword.update((visible) => !visible);
  }

  async submit(): Promise<void> {
    this.errorMessage.set('');
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    const { credential, password } = this.form.getRawValue();
    const isEmail = credential.includes('@');

    try {
      const user = await this.auth.login({
        ...(isEmail ? { email: credential.trim() } : { universityId: credential.trim() }),
        password,
      });

      if (user.mustChangePassword) {
        await this.router.navigateByUrl('/auth/change-password');
        return;
      }

      const requestedUrl = this.route.snapshot.queryParamMap.get('returnUrl');
      const destination =
        requestedUrl && requestedUrl.startsWith('/') && !requestedUrl.startsWith('//')
          ? requestedUrl
          : this.defaultRoute(user.roles);
      await this.router.navigateByUrl(destination);
    } catch (error) {
      this.errorMessage.set(this.getErrorMessage(error));
    } finally {
      this.isSubmitting.set(false);
    }
  }

  private defaultRoute(roles: readonly string[]): string {
    if (roles.includes('SystemAdmin')) return '/system-admin/dashboard';
    if (roles.includes('CentralAdmin')) return '/central-admin/dashboard';
    if (roles.includes('CampusAdmin')) return '/campus-admin/dashboard';
    if (roles.includes('Technician')) return '/technician/dashboard';
    return '/reporter/dashboard';
  }

  private getErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error as ApiProblem;
      return problem.detail ?? problem.title ?? 'Sign-in failed. Check your credentials and try again.';
    }

    return 'Unable to reach the authentication service. Please try again.';
  }
}
