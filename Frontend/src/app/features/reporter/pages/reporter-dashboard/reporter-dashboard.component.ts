import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';
import { ReporterDashboardData } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-reporter-dashboard',
  standalone: true,
  imports: [RouterLink, DatePipe],
  templateUrl: './reporter-dashboard.component.html',
  styleUrl: './reporter-dashboard.component.scss',
})
export class ReporterDashboardComponent implements OnInit {
  private readonly ticketService = inject(TicketService);
  private readonly auth = inject(AuthService);

  readonly user = this.auth.user;
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly dashboard = signal<ReporterDashboardData | null>(null);

  async ngOnInit(): Promise<void> {
    await this.loadDashboard();
  }

  async loadDashboard(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.ticketService.getReporterDashboard();
      this.dashboard.set(data);
    } catch {
      this.errorMessage.set('Could not load dashboard data. Please try again.');
    } finally {
      this.isLoading.set(false);
    }
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'Submitted': return 'badge-submitted';
      case 'Approved': return 'badge-approved';
      case 'Assigned': return 'badge-assigned';
      case 'InProgress': return 'badge-progress';
      case 'OnHold': return 'badge-hold';
      case 'Resolved': return 'badge-resolved';
      case 'Rejected': return 'badge-rejected';
      case 'Closed': return 'badge-closed';
      default: return 'badge-default';
    }
  }

  getPriorityClass(priority: string): string {
    switch (priority) {
      case 'Critical': return 'priority-critical';
      case 'High': return 'priority-high';
      case 'Medium': return 'priority-medium';
      case 'Low': return 'priority-low';
      default: return '';
    }
  }
}
