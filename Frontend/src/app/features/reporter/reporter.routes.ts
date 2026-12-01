import { Routes } from '@angular/router';
import { ReporterDashboardComponent } from './pages/reporter-dashboard/reporter-dashboard.component';
import { SubmitTicketComponent } from './pages/submit-ticket/submit-ticket.component';
import { MyTicketsComponent } from './pages/my-tickets/my-tickets.component';
import { TicketDetailComponent } from './pages/ticket-detail/ticket-detail.component';
import { ReporterProfileComponent } from './pages/reporter-profile/reporter-profile.component';

export const reporterRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard',
  },
  {
    path: 'dashboard',
    component: ReporterDashboardComponent,
  },
  {
    path: 'submit',
    component: SubmitTicketComponent,
  },
  {
    path: 'tickets',
    component: MyTicketsComponent,
  },
  {
    path: 'tickets/:id',
    component: TicketDetailComponent,
  },
  {
    path: 'profile',
    component: ReporterProfileComponent,
  },
];
