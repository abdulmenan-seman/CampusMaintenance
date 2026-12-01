import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { SystemAdminDashboardData, AuditEventItem } from '../../../core/system-admin/system-admin.models';
import { SystemAdminService } from '../../../core/system-admin/system-admin.service';
import { UserManagementApi } from '../../user-management/data-access/user-management.api';
import {
  AccountStatus,
  ACCOUNT_STATUSES,
  ManagedUser,
} from '../../user-management/models/user-management.models';

@Component({
  selector: 'app-system-admin-dashboard',
  imports: [DatePipe, RouterLink],
  templateUrl: './system-admin-dashboard.component.html',
  styleUrl: './system-admin-dashboard.component.scss',
})
export class SystemAdminDashboardComponent implements OnInit {
  private readonly usersApi = inject(UserManagementApi);
  private readonly adminService = inject(SystemAdminService);
  private readonly auth = inject(AuthService);

  readonly currentUser = this.auth.user;

  readonly activeWorkspaces = computed(() => {
    const user = this.auth.user();
    if (!user) return [];
    const workspaces: Array<{
      role: string;
      title: string;
      description: string;
      route: string;
      badgeText: string;
      icon: string;
      variant: 'campus' | 'central' | 'tech' | 'portal';
    }> = [];

    if (user.roles.includes('CampusAdmin')) {
      workspaces.push({
        role: 'CampusAdmin',
        title: 'Campus Facility Operations',
        description: 'Local campus issue triage, building facilities, dispatch, and SLA tracking.',
        route: '/campus-admin',
        badgeText: 'Campus Admin Active',
        icon: '🏛️',
        variant: 'campus',
      });
    }

    if (user.roles.includes('CentralAdmin')) {
      workspaces.push({
        role: 'CentralAdmin',
        title: 'Central Multi-Campus Oversight',
        description: 'Cross-campus visibility, ticket escalation handling, and technician balancing.',
        route: '/central-admin',
        badgeText: 'Central Admin Active',
        icon: '🌐',
        variant: 'central',
      });
    }

    if (user.roles.includes('Technician')) {
      workspaces.push({
        role: 'Technician',
        title: 'Technician Work Orders',
        description: 'Assigned maintenance tasks, trade skill execution, and work updates.',
        route: '/technician',
        badgeText: 'Technician Active',
        icon: '🔧',
        variant: 'tech',
      });
    }

    if (user.roles.some((r) => ['Student', 'Staff'].includes(r))) {
      workspaces.push({
        role: 'Reporter',
        title: 'Facilities Service Portal',
        description: 'Submit campus maintenance requests and track live ticket progress.',
        route: '/tickets',
        badgeText: 'Service Portal Active',
        icon: '📋',
        variant: 'portal',
      });
    }

    return workspaces;
  });

  readonly totalUsers = signal<number | null>(null);
  readonly activeUsers = signal<number | null>(null);
  readonly suspendedUsers = signal<number | null>(null);
  readonly outboxQueueLength = signal<number | null>(null);
  readonly outboxFailedCount = signal<number | null>(null);
  readonly recentAudits = signal<AuditEventItem[]>([]);
  readonly recentUsers = signal<ManagedUser[]>([]);
  readonly isLoading = signal(true);
  readonly errorMessage = signal('');
  private readonly accountStatuses = ACCOUNT_STATUSES;

  ngOnInit(): void {
    void this.loadDashboard();
  }

  private async loadDashboard(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const [telemetry, userRes] = await Promise.all([
        this.adminService.getDashboard().catch(() => null),
        firstValueFrom(this.usersApi.getUsers(1, 5)).catch(() => null),
      ]);

      if (telemetry) {
        this.totalUsers.set(telemetry.totalUsers);
        this.activeUsers.set(telemetry.activeUsers);
        this.suspendedUsers.set(telemetry.suspendedUsers);
        this.outboxQueueLength.set(telemetry.outboxQueueLength);
        this.outboxFailedCount.set(telemetry.outboxFailedCount);
        this.recentAudits.set(telemetry.recentAuditEvents || []);
      } else if (userRes) {
        this.totalUsers.set(userRes.totalCount);
      }

      if (userRes) {
        this.recentUsers.set(userRes.items);
      }
    } catch (error) {
      this.errorMessage.set(this.getErrorMessage(error));
    } finally {
      this.isLoading.set(false);
    }
  }

  statusLabel(status: ManagedUser['accountStatus']): AccountStatus | 'Unknown' {
    if (typeof status === 'number') {
      return ({ 1: 'Active', 2: 'Suspended', 3: 'Deactivated' } as const)[status] ?? 'Unknown';
    }

    return this.accountStatuses.includes(status as AccountStatus)
      ? (status as AccountStatus)
      : 'Unknown';
  }

  statusClass(status: ManagedUser['accountStatus']): string {
    return `status-badge--${this.statusLabel(status).toLowerCase()}`;
  }

  private getErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 403) {
        return 'Your account is not permitted to manage users.';
      }

      return error.error?.detail ?? error.error?.title ?? 'Could not load dashboard data.';
    }

    return 'Could not load dashboard data.';
  }
}
