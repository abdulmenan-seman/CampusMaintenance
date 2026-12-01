import { Routes } from '@angular/router';
import { CampusAdminDashboardComponent } from './pages/campus-admin-dashboard/campus-admin-dashboard.component';
import { TicketTriageQueueComponent } from './pages/triage-queue/triage-queue.component';
import { CampusBuildingManagementComponent } from './pages/building-management/building-management.component';
import { TechnicianManagementComponent } from './pages/technician-management/technician-management.component';
import { CentralReportsComponent } from '../central-admin/pages/reports/reports.component';
import { CategoryManagementComponent } from '../central-admin/pages/category-management/category-management.component';

export const campusAdminRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard',
  },
  {
    path: 'dashboard',
    component: CampusAdminDashboardComponent,
  },
  {
    path: 'triage',
    component: TicketTriageQueueComponent,
  },
  {
    path: 'buildings',
    component: CampusBuildingManagementComponent,
  },
  {
    path: 'categories',
    component: CategoryManagementComponent,
  },
  {
    path: 'technicians',
    component: TechnicianManagementComponent,
  },
  {
    path: 'reports',
    component: CentralReportsComponent,
  },
];
