import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';
import { SystemAdminService } from '../../../../core/system-admin/system-admin.service';
import { ManagedUser } from '../../../user-management/models/user-management.models';

export const ASSIGNABLE_SECURITY_ROLES = [
  'Student',
  'Staff',
  'Technician',
  'CampusAdmin',
  'CentralAdmin',
] as const;

export interface RoleDefinition {
  title: string;
  scope: string;
  description: string;
  badgeClass: string;
  requiresCampus?: boolean;
}

export const ROLE_DEFINITIONS: Record<string, RoleDefinition> = {
  Student: {
    title: 'Student / Reporter',
    scope: 'Personal Requests',
    description: 'Submits facilities issues, tracks real-time progress timelines, and confirms resolution.',
    badgeClass: 'role-badge--student',
  },
  Staff: {
    title: 'University Staff',
    scope: 'Departmental Requests',
    description: 'University employee issue reporting with departmental equipment tracking.',
    badgeClass: 'role-badge--staff',
  },
  Technician: {
    title: 'Maintenance Technician',
    scope: 'Assigned Work Orders',
    description: 'Resolves tickets matched to assigned trade skills within authorized service campuses.',
    badgeClass: 'role-badge--technician',
  },
  CampusAdmin: {
    title: 'Campus Facility Administrator',
    scope: 'Designated Campus',
    description: 'Triages submitted campus tickets, dispatches technicians, and monitors local campus SLA compliance. Requires campus assignment in Campus Access Matrix.',
    badgeClass: 'role-badge--campusadmin',
    requiresCampus: true,
  },
  CentralAdmin: {
    title: 'Central Multi-Campus Director',
    scope: 'All Campuses',
    description: 'Cross-campus oversight, ticket escalation handling, global technician workload balancing, and SLA policies.',
    badgeClass: 'role-badge--centraladmin',
  },
  SystemAdmin: {
    title: 'System Administrator',
    scope: 'System-wide',
    description: 'Platform master governance, user identity lifecycle, audit trails, and infrastructure monitoring.',
    badgeClass: 'role-badge--systemadmin',
  },
};

@Component({
  selector: 'app-role-management',
  standalone: true,
  imports: [RouterLink, FormsModule],
  templateUrl: './role-management.component.html',
  styleUrl: './role-management.component.scss',
})
export class RoleManagementComponent implements OnInit {
  private readonly adminService = inject(SystemAdminService);
  private readonly auth = inject(AuthService);

  readonly assignableRoles = ASSIGNABLE_SECURITY_ROLES;
  readonly roleDefinitions = ROLE_DEFINITIONS;

  readonly users = signal<ManagedUser[]>([]);
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Filters & Search
  readonly searchTerm = signal<string>('');
  readonly activeFilter = signal<'all' | 'technician' | 'campus-admin' | 'central-admin' | 'system-admin'>('all');

  // Add Role Modal
  readonly isModalOpen = signal<boolean>(false);
  readonly selectedUser = signal<ManagedUser | null>(null);
  readonly roleToAdd = signal<string>('Technician');
  readonly isSubmitting = signal<boolean>(false);

  // Metrics
  readonly totalUsersCount = computed(() => this.users().length);
  readonly technicianCount = computed(() =>
    this.users().filter((u) => u.roles.includes('Technician')).length
  );
  readonly campusAdminCount = computed(() =>
    this.users().filter((u) => u.roles.includes('CampusAdmin')).length
  );
  readonly centralAdminCount = computed(() =>
    this.users().filter((u) => u.roles.includes('CentralAdmin')).length
  );
  readonly systemAdminCount = computed(() =>
    this.users().filter((u) => u.roles.includes('SystemAdmin')).length
  );

  // Computed Users List
  readonly filteredUsers = computed(() => {
    const term = this.searchTerm().trim().toLowerCase();
    const filter = this.activeFilter();
    const tokens = term.split(/\s+/).filter(Boolean);

    return this.users().filter((u) => {
      const haystack = `${u.firstName || ''} ${u.lastName || ''} ${u.email || ''} ${u.universityId || ''} ${(u.roles || []).join(' ')}`.toLowerCase();
      const matchesTerm =
        tokens.length === 0 || tokens.every((token) => haystack.includes(token));

      if (!matchesTerm) return false;

      if (filter === 'technician') return u.roles.includes('Technician');
      if (filter === 'campus-admin') return u.roles.includes('CampusAdmin');
      if (filter === 'central-admin') return u.roles.includes('CentralAdmin');
      if (filter === 'system-admin') return u.roles.includes('SystemAdmin');

      return true;
    });
  });

  async ngOnInit(): Promise<void> {
    await this.loadUsers();
  }

  async loadUsers(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const res = await this.adminService.getUsers(1, 100);
      this.users.set(res.items);
    } catch {
      this.errorMessage.set('Failed to load user directory.');
    } finally {
      this.isLoading.set(false);
    }
  }

  setFilter(filter: 'all' | 'technician' | 'campus-admin' | 'central-admin' | 'system-admin'): void {
    this.activeFilter.set(filter);
  }

  clearFilters(): void {
    this.searchTerm.set('');
    this.activeFilter.set('all');
  }

  getAvailableRolesForUser(user: ManagedUser): string[] {
    return this.assignableRoles.filter((role) => !user.roles.includes(role));
  }

  openAddRoleModal(user: ManagedUser): void {
    this.selectedUser.set(user);
    const available = this.getAvailableRolesForUser(user);
    this.roleToAdd.set(available[0] || 'Technician');
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
    this.selectedUser.set(null);
  }

  roleClass(role: string): string {
    const slug = role.toLowerCase().replace(/\s+/g, '');
    return `role-badge--${slug}`;
  }

  async addRole(): Promise<void> {
    const user = this.selectedUser();
    const role = this.roleToAdd();
    if (!user || !role) return;

    if (role === 'SystemAdmin') {
      this.errorMessage.set('SystemAdmin role cannot be assigned via the API.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      await this.adminService.assignRole(user.id, role);
      if (this.auth.user()?.userId === user.id) {
        try {
          await this.auth.refreshSession();
        } catch {
          // Session refresh best-effort
        }
      }
      this.successMessage.set(
        `Role "${role}" successfully assigned to ${user.firstName} ${user.lastName}.`
      );
      this.closeModal();
      await this.loadUsers();
    } catch {
      this.errorMessage.set(`Failed to assign role "${role}".`);
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async removeRole(user: ManagedUser, role: string): Promise<void> {
    if (role === 'SystemAdmin') {
      this.errorMessage.set('SystemAdmin role is protected and cannot be revoked via the UI.');
      return;
    }

    if (
      !confirm(
        `Are you sure you want to remove role "${role}" from ${user.firstName} ${user.lastName}?`
      )
    ) {
      return;
    }

    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      await this.adminService.removeRole(user.id, role);
      if (this.auth.user()?.userId === user.id) {
        try {
          await this.auth.refreshSession();
        } catch {
          // Session refresh best-effort
        }
      }
      this.successMessage.set(
        `Role "${role}" removed from ${user.firstName} ${user.lastName}.`
      );
      await this.loadUsers();
    } catch {
      this.errorMessage.set(`Failed to remove role "${role}".`);
    }
  }
}
