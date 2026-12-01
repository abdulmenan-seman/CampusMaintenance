import { InjectionToken } from '@angular/core';

declare global {
  interface Window {
    fixMyCampusConfig?: {
      apiBaseUrl?: string;
    };
  }
}

export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () =>
    (typeof window !== 'undefined' && window.fixMyCampusConfig?.apiBaseUrl) ||
    'http://localhost:5117/api',
});
