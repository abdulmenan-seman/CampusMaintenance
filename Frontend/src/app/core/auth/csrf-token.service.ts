import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url.token';
import { CsrfTokenResponse } from './models/auth.models';

@Injectable({ providedIn: 'root' })
export class CsrfTokenService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);
  private token: string | null = null;
  private pendingRequest: Promise<string> | null = null;

  currentToken(): string | null {
    return this.token;
  }

  async getToken(forceRefresh = false): Promise<string> {
    if (this.token && !forceRefresh) {
      return this.token;
    }

    if (!this.pendingRequest || forceRefresh) {
      this.pendingRequest = firstValueFrom(
        this.http.get<CsrfTokenResponse>(
          `${this.apiBaseUrl}/auth/cookie/csrf`,
          { withCredentials: true },
        ),
      )
        .then((response) => {
          if (!response.requestToken) {
            throw new Error('The API did not return an antiforgery request token.');
          }

          this.token = response.requestToken;
          return response.requestToken;
        })
        .finally(() => {
          this.pendingRequest = null;
        });
    }

    return this.pendingRequest!;
  }

  clear(): void {
    this.token = null;
    this.pendingRequest = null;
  }
}
