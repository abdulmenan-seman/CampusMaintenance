import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NotificationService } from '../../../../core/notifications/notification.service';
import { SystemAdminDashboardData } from '../../../../core/system-admin/system-admin.models';
import { SystemAdminService } from '../../../../core/system-admin/system-admin.service';

@Component({
  selector: 'app-technical-monitoring',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './technical-monitoring.component.html',
  styleUrl: './technical-monitoring.component.scss',
})
export class TechnicalMonitoringComponent implements OnInit {
  private readonly adminService = inject(SystemAdminService);
  readonly notifService = inject(NotificationService);

  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly dashboard = signal<SystemAdminDashboardData | null>(null);

  async ngOnInit(): Promise<void> {
    await this.loadMonitoring();
  }

  async loadMonitoring(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.adminService.getDashboard();
      this.dashboard.set(data);
    } catch {
      this.errorMessage.set('Failed to fetch system operational telemetry.');
    } finally {
      this.isLoading.set(false);
    }
  }
}
