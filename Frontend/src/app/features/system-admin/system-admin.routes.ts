import { Routes } from '@angular/router';
import { SystemAdminDashboardComponent } from './pages/system-admin-dashboard.component';
import { UserListComponent } from '../user-management/pages/user-list.component';
import { UserDetailComponent } from '../user-management/pages/user-detail.component';
import { RoleManagementComponent } from './pages/role-management/role-management.component';
import { CampusAccessManagementComponent } from './pages/campus-access-management/campus-access-management.component';
import { TechnicalMonitoringComponent } from './pages/technical-monitoring/technical-monitoring.component';
import { SecurityAuditRecordsComponent } from './pages/security-audit/security-audit.component';
import { CampusManagementComponent } from '../central-admin/pages/campus-management/campus-management.component';

export const systemAdminRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard',
  },
  {
    path: 'dashboard',
    component: SystemAdminDashboardComponent,
  },
  {
    path: 'campuses',
    component: CampusManagementComponent,
  },
  {
    path: 'users',
    component: UserListComponent,
  },
  {
    path: 'users/:id',
    component: UserDetailComponent,
  },
  {
    path: 'roles',
    component: RoleManagementComponent,
  },
  {
    path: 'campus-access',
    component: CampusAccessManagementComponent,
  },
  {
    path: 'monitoring',
    component: TechnicalMonitoringComponent,
  },
  {
    path: 'audit',
    component: SecurityAuditRecordsComponent,
  },
];
