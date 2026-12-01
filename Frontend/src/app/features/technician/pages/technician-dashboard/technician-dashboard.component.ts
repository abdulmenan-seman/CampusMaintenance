import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';
import { TechnicianDashboardData } from '../../../../core/technicians/technician.models';
import { TechnicianService } from '../../../../core/technicians/technician.service';

@Component({
  selector: 'app-technician-dashboard',
  standalone: true,
  imports: [RouterLink, DatePipe],
  templateUrl: './technician-dashboard.component.html',
  styleUrl: './technician-dashboard.component.scss',
})
export class TechnicianDashboardComponent implements OnInit {
  private readonly technicianService = inject(TechnicianService);
  private readonly auth = inject(AuthService);

  readonly user = this.auth.user;
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly dashboard = signal<TechnicianDashboardData | null>(null);

  async ngOnInit(): Promise<void> {
    await this.loadDashboard();
  }

  async loadDashboard(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.technicianService.getDashboard();
      this.dashboard.set(data);
    } catch {
      this.errorMessage.set('Could not load technician dashboard. Please try again.');
    } finally {
      this.isLoading.set(false);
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

  getAssignmentStatusClass(status: string): string {
    switch (status) {
      case 'Active': return 'badge-active';
      case 'CompletionSubmitted': return 'badge-pending-verify';
      case 'ReturnedForRework': return 'badge-rework';
      case 'Verified': return 'badge-verified';
      default: return 'badge-default';
    }
  }
}
