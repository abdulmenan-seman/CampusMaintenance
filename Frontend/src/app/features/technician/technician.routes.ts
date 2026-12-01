import { Routes } from '@angular/router';
import { TechnicianDashboardComponent } from './pages/technician-dashboard/technician-dashboard.component';
import { MyAssignmentsComponent } from './pages/my-assignments/my-assignments.component';
import { TechnicianJobDetailComponent } from './pages/job-detail/job-detail.component';
import { TechnicianHistoryComponent } from './pages/technician-history/technician-history.component';
import { TechnicianProfileComponent } from './pages/technician-profile/technician-profile.component';

export const technicianRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard',
  },
  {
    path: 'dashboard',
    component: TechnicianDashboardComponent,
  },
  {
    path: 'assignments',
    component: MyAssignmentsComponent,
  },
  {
    path: 'assignments/:ticketId',
    component: TechnicianJobDetailComponent,
  },
  {
    path: 'history',
    component: TechnicianHistoryComponent,
  },
  {
    path: 'profile',
    component: TechnicianProfileComponent,
  },
];
