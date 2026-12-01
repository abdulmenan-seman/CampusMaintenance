import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url.token';
import { CsrfTokenService } from './csrf-token.service';
import { AppRole, AuthUser, LoginRequest } from './models/auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);
  private readonly csrfToken = inject(CsrfTokenService);
  private readonly userState = signal<AuthUser | null>(null);

  readonly user = this.userState.asReadonly();
  readonly isAuthenticated = computed(() => this.userState() !== null);

  private sessionChecked = false;
  private restoreRequest: Promise<AuthUser | null> | null = null;

  async login(credentials: LoginRequest): Promise<AuthUser> {
    await this.csrfToken.getToken();
    const user = await firstValueFrom(
      this.http.post<AuthUser>(
        `${this.apiBaseUrl}/auth/cookie/login`,
        credentials,
      ),
    );
    this.csrfToken.clear();
    await this.csrfToken.getToken(true);
    return this.setUser(user);
  }

  async restoreSession(): Promise<AuthUser | null> {
    if (this.sessionChecked) {
      return this.userState();
    }

    if (!this.restoreRequest) {
      this.restoreRequest = this.loadSession().finally(() => {
        this.restoreRequest = null;
      });
    }

    return this.restoreRequest;
  }

  async refreshSession(): Promise<AuthUser> {
    this.csrfToken.clear();
    await this.csrfToken.getToken(true);
    const user = await firstValueFrom(
      this.http.post<AuthUser>(`${this.apiBaseUrl}/auth/cookie/refresh`, {}),
    );
    return this.setUser(user);
  }

  async logout(): Promise<void> {
    try {
      await this.csrfToken.getToken();
      await firstValueFrom(
        this.http.post<void>(`${this.apiBaseUrl}/auth/cookie/logout`, {}),
      );
    } finally {
      this.csrfToken.clear();
      this.userState.set(null);
      this.sessionChecked = true;
    }
  }

  async changePassword(request: { currentPassword: string; newPassword: string; confirmNewPassword: string }): Promise<void> {
    await this.csrfToken.getToken(true);
    await firstValueFrom(
      this.http.put<void>(`${this.apiBaseUrl}/auth/change-password`, request),
    );
    const user = this.userState();
    if (user) {
      this.setUser({ ...user, mustChangePassword: false });
    }
  }

  hasAnyRole(roles: readonly AppRole[]): boolean {
    const user = this.userState();
    return user !== null && roles.some((role) => user.roles.includes(role));
  }

  clearSession(): void {
    this.userState.set(null);
    this.sessionChecked = true;
    this.csrfToken.clear();
  }

  private async loadSession(): Promise<AuthUser | null> {
    try {
      this.csrfToken.clear();
      await this.csrfToken.getToken(true);

      const user = await firstValueFrom(
        this.http.get<AuthUser>(`${this.apiBaseUrl}/auth/cookie/session`),
      );
      return this.setUser(user);
    } catch (error) {
      if (!this.isUnauthorized(error)) {
        this.userState.set(null);
        this.sessionChecked = true;
        return null;
      }
    }

    try {
      return await this.refreshSession();
    } catch {
      this.userState.set(null);
      this.sessionChecked = true;
      return null;
    }
  }

  private setUser(user: AuthUser): AuthUser {
    this.userState.set(user);
    this.sessionChecked = true;
    return user;
  }

  private isUnauthorized(error: unknown): boolean {
    return error instanceof HttpErrorResponse && error.status === 401;
  }
}
