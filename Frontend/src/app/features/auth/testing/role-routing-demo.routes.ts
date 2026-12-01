import { Routes } from '@angular/router';
import { AppRole } from '../../../core/auth/models/auth.models';
import { authGuard, roleGuard } from '../../../core/auth/auth.guards';

const demoRoleRoutes: ReadonlyArray<{
  path: string;
  role: AppRole;
}> = [
  { path: 'system-admin', role: 'SystemAdmin' },
  { path: 'central-admin', role: 'CentralAdmin' },
  { path: 'campus-admin', role: 'CampusAdmin' },
  { path: 'technician', role: 'Technician' },
  { path: 'staff', role: 'Staff' },
  { path: 'student', role: 'Student' },
];

export const roleRoutingDemoRoutes: Routes = [
  {
    path: 'auth/role-demo',
    canActivate: [authGuard],
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./role-demo-page.component').then(
            (module) => module.RoleDemoPageComponent,
          ),
      },
      ...demoRoleRoutes.map(({ path, role }) => ({
        path,
        canActivate: [roleGuard],
        data: { roles: [role], requiredRole: role },
        loadComponent: () =>
          import('./role-demo-page.component').then(
            (module) => module.RoleDemoPageComponent,
          ),
      })),
    ],
  },
];
