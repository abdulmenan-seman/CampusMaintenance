import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { catchError, from, map, of } from 'rxjs';
import { AuthService } from './auth.service';
import { AppRole } from './models/auth.models';

export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return from(auth.restoreSession()).pipe(
    map((user) => {
      if (!user) {
        return router.createUrlTree(['/auth/login'], {
          queryParams: { returnUrl: state.url },
        });
      }

      if (user.mustChangePassword && !state.url.startsWith('/auth/change-password')) {
        return router.createUrlTree(['/auth/change-password']);
      }

      return true;
    }),
    catchError(() => of(router.createUrlTree(['/auth/error']))),
  );
};

export const roleGuard: CanActivateFn = (route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const requiredRoles = route.data['roles'] as readonly AppRole[] | undefined;

  return from(auth.restoreSession()).pipe(
    map((user) => {
      if (!user) {
        return router.createUrlTree(['/auth/login'], {
          queryParams: { returnUrl: state.url },
        });
      }

      if (user.mustChangePassword && !state.url.startsWith('/auth/change-password')) {
        return router.createUrlTree(['/auth/change-password']);
      }

      if (!requiredRoles || auth.hasAnyRole(requiredRoles)) {
        return true;
      }

      return router.createUrlTree(['/auth/forbidden']);
    }),
    catchError(() => of(router.createUrlTree(['/auth/error']))),
  );
};

export const loginGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return from(auth.restoreSession()).pipe(
    map((user) => {
      if (!user) {
        return true;
      }

      if (user.mustChangePassword) {
        return router.createUrlTree(['/auth/change-password']);
      }

      const defaultRoute = user.roles.includes('SystemAdmin')
        ? '/system-admin/dashboard'
        : user.roles.includes('CentralAdmin')
          ? '/central-admin/dashboard'
          : user.roles.includes('CampusAdmin')
            ? '/campus-admin/dashboard'
            : user.roles.includes('Technician')
              ? '/technician/dashboard'
              : '/reporter/dashboard';

      return router.createUrlTree([defaultRoute]);
    }),
    catchError(() => of(true)),
  );
};
