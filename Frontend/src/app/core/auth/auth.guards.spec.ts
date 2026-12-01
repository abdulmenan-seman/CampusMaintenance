import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { firstValueFrom, isObservable, Observable } from 'rxjs';
import { authGuard, roleGuard } from './auth.guards';
import { AuthService } from './auth.service';
import { AppRole, AuthUser } from './models/auth.models';

describe('Auth & Role Guards (§20.4)', () => {
  let mockAuthService: {
    restoreSession: ReturnType<typeof vi.fn>;
    hasAnyRole: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  beforeEach(() => {
    mockAuthService = {
      restoreSession: vi.fn(),
      hasAnyRole: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: mockAuthService },
      ],
    });

    router = TestBed.inject(Router);
  });

  async function executeGuard(guardResult: ReturnType<typeof authGuard>): Promise<unknown> {
    if (isObservable(guardResult)) {
      return await firstValueFrom(guardResult);
    }
    return await guardResult;
  }

  describe('authGuard', () => {
    it('redirects unauthenticated user to /auth/login with returnUrl', async () => {
      mockAuthService.restoreSession.mockResolvedValue(null);

      const state = { url: '/tickets/submit' } as RouterStateSnapshot;
      const route = {} as ActivatedRouteSnapshot;

      const result = await executeGuard(
        TestBed.runInInjectionContext(() => authGuard(route, state))
      );

      expect(result instanceof UrlTree).toBe(true);
      const urlTree = result as UrlTree;
      expect(urlTree.toString()).toContain('/auth/login?returnUrl=%2Ftickets%2Fsubmit');
    });

    it('redirects user flagged with mustChangePassword to /auth/change-password', async () => {
      const user: AuthUser = {
        userId: 'u1',
        email: 'user@fixmycampus.dev',
        roles: ['Student'],
        accessTokenExpiry: null,
        mustChangePassword: true,
      };
      mockAuthService.restoreSession.mockResolvedValue(user);

      const state = { url: '/tickets' } as RouterStateSnapshot;
      const route = {} as ActivatedRouteSnapshot;

      const result = await executeGuard(
        TestBed.runInInjectionContext(() => authGuard(route, state))
      );

      expect(result instanceof UrlTree).toBe(true);
      const urlTree = result as UrlTree;
      expect(urlTree.toString()).toBe('/auth/change-password');
    });

    it('allows access for authenticated user without password reset requirement', async () => {
      const user: AuthUser = {
        userId: 'u1',
        email: 'user@fixmycampus.dev',
        roles: ['Student'],
        accessTokenExpiry: null,
        mustChangePassword: false,
      };
      mockAuthService.restoreSession.mockResolvedValue(user);

      const state = { url: '/tickets' } as RouterStateSnapshot;
      const route = {} as ActivatedRouteSnapshot;

      const result = await executeGuard(
        TestBed.runInInjectionContext(() => authGuard(route, state))
      );

      expect(result).toBe(true);
    });
  });

  describe('roleGuard', () => {
    it('redirects user lacking required roles to /auth/forbidden', async () => {
      const user: AuthUser = {
        userId: 'u-student',
        email: 'student@campus.edu',
        roles: ['Student'],
        accessTokenExpiry: null,
      };
      mockAuthService.restoreSession.mockResolvedValue(user);
      mockAuthService.hasAnyRole.mockReturnValue(false);

      const route = {
        data: { roles: ['CampusAdmin'] as readonly AppRole[] },
      } as unknown as ActivatedRouteSnapshot;
      const state = { url: '/campus-admin/triage' } as RouterStateSnapshot;

      const result = await executeGuard(
        TestBed.runInInjectionContext(() => roleGuard(route, state))
      );

      expect(result instanceof UrlTree).toBe(true);
      const urlTree = result as UrlTree;
      expect(urlTree.toString()).toBe('/auth/forbidden');
    });

    it('permits user holding authorized role', async () => {
      const user: AuthUser = {
        userId: 'u-admin',
        email: 'admin@campus.edu',
        roles: ['CampusAdmin'],
        accessTokenExpiry: null,
      };
      mockAuthService.restoreSession.mockResolvedValue(user);
      mockAuthService.hasAnyRole.mockReturnValue(true);

      const route = {
        data: { roles: ['CampusAdmin'] as readonly AppRole[] },
      } as unknown as ActivatedRouteSnapshot;
      const state = { url: '/campus-admin/triage' } as RouterStateSnapshot;

      const result = await executeGuard(
        TestBed.runInInjectionContext(() => roleGuard(route, state))
      );

      expect(result).toBe(true);
    });
  });
});
