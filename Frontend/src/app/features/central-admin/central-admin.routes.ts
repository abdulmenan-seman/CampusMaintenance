import { Routes } from '@angular/router';
import { CentralDashboardComponent } from './pages/central-dashboard/central-dashboard.component';
import { EscalatedTicketsComponent } from './pages/escalated-tickets/escalated-tickets.component';
import { SlaPolicyManagementComponent } from './pages/sla-policy/sla-policy.component';
import { CentralReportsComponent } from './pages/reports/reports.component';
import { CampusManagementComponent } from './pages/campus-management/campus-management.component';
import { TechnicianManagementComponent } from '../campus-admin/pages/technician-management/technician-management.component';
import { CategoryManagementComponent } from './pages/category-management/category-management.component';

export const centralAdminRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard',
  },
  {
    path: 'dashboard',
    component: CentralDashboardComponent,
  },
  {
    path: 'campuses',
    component: CampusManagementComponent,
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
    path: 'tickets',
    component: EscalatedTicketsComponent,
    data: { isAllTicketsMode: true },
  },
  {
    path: 'escalations',
    component: EscalatedTicketsComponent,
  },
  {
    path: 'sla',
    component: SlaPolicyManagementComponent,
  },
  {
    path: 'reports',
    component: CentralReportsComponent,
  },
];
