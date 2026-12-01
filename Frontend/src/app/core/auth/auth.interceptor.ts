import {
  HttpErrorResponse,
  HttpHandlerFn,
  HttpInterceptorFn,
  HttpRequest,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { from, catchError, finalize, Observable, switchMap, throwError } from 'rxjs';
import { API_BASE_URL } from './api-base-url.token';
import { AuthService } from './auth.service';
import { CsrfTokenService } from './csrf-token.service';

let refreshInFlight: Promise<unknown> | null = null;

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const apiBaseUrl = inject(API_BASE_URL);
  const csrfToken = inject(CsrfTokenService);
  const auth = inject(AuthService);
  const router = inject(Router);
  const isApiRequest =
    request.url.startsWith(apiBaseUrl) || request.url.startsWith('/api/');

  if (!isApiRequest) {
    return next(request);
  }

  const isSafeMethod = ['GET', 'HEAD', 'OPTIONS'].includes(request.method);
  const isCsrfEndpoint = request.url.includes('/auth/cookie/csrf');
  const token = csrfToken.currentToken();

  if (!isSafeMethod && !isCsrfEndpoint && !token) {
    return from(csrfToken.getToken()).pipe(
      switchMap((freshToken) => {
        const cloned = request.clone({
          withCredentials: true,
          setHeaders: { 'X-XSRF-TOKEN': freshToken },
        });
        return executeWithRetry(cloned, next, auth, router, csrfToken);
      }),
      catchError((err) => throwError(() => err))
    );
  }

  const requestWithCredentials = request.clone({
    withCredentials: true,
    ...(token && !isSafeMethod
      ? { setHeaders: { 'X-XSRF-TOKEN': token } }
      : {}),
  });

  return executeWithRetry(requestWithCredentials, next, auth, router, csrfToken);
};

function executeWithRetry(
  request: HttpRequest<unknown>,
  next: HttpHandlerFn,
  auth: AuthService,
  router: Router,
  csrfToken: CsrfTokenService
): Observable<any> {
  const isAuthEndpoint = request.url.includes('/auth/cookie/');

  return next(request).pipe(
    catchError((error: unknown) => {
      // 1. Auto-recover from CSRF token expiry/mismatch (400 Antiforgery validation failed)
      if (
        error instanceof HttpErrorResponse &&
        error.status === 400 &&
        error.error?.title === 'Antiforgery validation failed.' &&
        !request.headers.has('X-Csrf-Retried')
      ) {
        return from(csrfToken.getToken(true)).pipe(
          switchMap((newToken) =>
            next(
              request.clone({
                setHeaders: {
                  'X-XSRF-TOKEN': newToken,
                  'X-Csrf-Retried': 'true',
                },
              })
            )
          )
        );
      }

      // 2. Auto-recover from expired session (401 Unauthorized)
      const isRetry = request.headers.has('X-Auth-Retried');
      if (
        !(error instanceof HttpErrorResponse) ||
        error.status !== 401 ||
        isAuthEndpoint ||
        isRetry
      ) {
        return throwError(() => error);
      }

      const refreshRequest =
        refreshInFlight ?? (refreshInFlight = auth.refreshSession());

      return from(refreshRequest).pipe(
        catchError((refreshError: unknown) => {
          if (
            refreshError instanceof HttpErrorResponse &&
            refreshError.status === 401
          ) {
            auth.clearSession();
            void router.navigate(['/auth/login'], {
              queryParams: { returnUrl: router.url },
            });
          }

          return throwError(() => refreshError);
        }),
        switchMap(() =>
          next(
            request.clone({
              setHeaders: { 'X-Auth-Retried': 'true' },
            })
          )
        ),
        finalize(() => {
          if (refreshInFlight === refreshRequest) {
            refreshInFlight = null;
          }
        })
      );
    })
  );
}
