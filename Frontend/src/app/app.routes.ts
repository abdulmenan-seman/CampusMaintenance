import { Routes } from '@angular/router';
import { authGuard, loginGuard, roleGuard } from './core/auth/auth.guards';
import { MainLayoutComponent } from './core/layout/main-layout.component';
import { AuthStatusComponent } from './features/auth/pages/auth-status.component';
import { LoginComponent } from './features/auth/pages/login.component';
import { roleRoutingDemoRoutes } from './features/auth/testing/role-routing-demo.routes';
import { NotificationPreferencesComponent } from './features/profile/pages/notification-preferences/notification-preferences.component';
import { TicketDetailComponent } from './features/reporter/pages/ticket-detail/ticket-detail.component';
import { reporterRoutes } from './features/reporter/reporter.routes';
import { technicianRoutes } from './features/technician/technician.routes';
import { campusAdminRoutes } from './features/campus-admin/campus-admin.routes';
import { centralAdminRoutes } from './features/central-admin/central-admin.routes';
import { systemAdminRoutes } from './features/system-admin/system-admin.routes';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () =>
      import('./features/landing/landing-page.component').then(
        (m) => m.LandingPageComponent
      ),
  },
  {
    path: 'auth/login',
    component: LoginComponent,
    canActivate: [loginGuard],
  },
  {
    path: 'auth/change-password',
    loadComponent: () =>
      import('./features/auth/pages/change-password.component').then(
        (m) => m.ChangePasswordComponent
      ),
  },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'reporter',
        canActivate: [roleGuard],
        data: { roles: ['Student', 'Staff'] },
        children: reporterRoutes,
      },
      {
        path: 'technician',
        canActivate: [roleGuard],
        data: { roles: ['Technician'] },
        children: technicianRoutes,
      },
      {
        path: 'campus-admin',
        canActivate: [roleGuard],
        data: { roles: ['CampusAdmin', 'CentralAdmin', 'SystemAdmin'] },
        children: campusAdminRoutes,
      },
      {
        path: 'central-admin',
        canActivate: [roleGuard],
        data: { roles: ['CentralAdmin', 'SystemAdmin'] },
        children: centralAdminRoutes,
      },
      {
        path: 'system-admin',
        canActivate: [roleGuard],
        data: { roles: ['SystemAdmin'] },
        children: systemAdminRoutes,
      },
      {
        path: 'profile/notifications',
        component: NotificationPreferencesComponent,
      },
      {
        path: 'tickets/:id',
        component: TicketDetailComponent,
      },
    ],
  },
  {
    path: 'auth/forbidden',
    component: AuthStatusComponent,
    data: {
      title: 'Access denied',
      message: 'Your account does not have the role required for this page.',
    },
  },
  {
    path: 'auth/error',
    component: AuthStatusComponent,
    data: {
      title: 'Authentication unavailable',
      message: 'The authentication service could not be reached. Please try again.',
    },
  },
  ...roleRoutingDemoRoutes,
  {
    path: '**',
    redirectTo: 'auth/login',
  },
];
