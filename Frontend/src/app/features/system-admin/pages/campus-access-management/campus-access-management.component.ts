import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { SystemAdminService } from '../../../../core/system-admin/system-admin.service';
import {
  GrantCampusAccessRequest,
  UserCampusAccessItem,
} from '../../../../core/system-admin/system-admin.models';
import { CampusItem } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';
import { ManagedUser } from '../../../user-management/models/user-management.models';

@Component({
  selector: 'app-campus-access-management',
  standalone: true,
  imports: [RouterLink, FormsModule, DatePipe],
  templateUrl: './campus-access-management.component.html',
  styleUrl: './campus-access-management.component.scss',
})
export class CampusAccessManagementComponent implements OnInit {
  private readonly adminService = inject(SystemAdminService);
  private readonly ticketService = inject(TicketService);
  private readonly route = inject(ActivatedRoute);

  readonly users = signal<ManagedUser[]>([]);
  readonly campuses = signal<CampusItem[]>([]);
  readonly selectedUserId = signal<string>('');
  readonly accessList = signal<UserCampusAccessItem[]>([]);

  // Search & Role Filtering (§15.6)
  readonly roleFilter = signal<string>('CampusAdmin');
  readonly userSearchTerm = signal<string>('');

  readonly filteredUsers = computed(() => {
    const role = this.roleFilter();
    const term = this.userSearchTerm().trim().toLowerCase();
    const tokens = term.split(/\s+/).filter(Boolean);

    return this.users().filter((u) => {
      const matchesRole = role === 'All' || (u.roles && u.roles.includes(role as any));
      if (!matchesRole) return false;

      if (tokens.length === 0) return true;
      const haystack = `${u.firstName || ''} ${u.lastName || ''} ${u.email || ''} ${u.universityId || ''} ${(u.roles || []).join(' ')}`.toLowerCase();
      return tokens.every((token) => haystack.includes(token));
    });
  });

  readonly selectedUser = computed(() =>
    this.users().find((u) => u.id === this.selectedUserId()) || null
  );

  readonly isLoading = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Grant Modal
  readonly isModalOpen = signal<boolean>(false);
  readonly selectedCampusId = signal<string>('');
  readonly selectedAccessType = signal<number>(1); // 1 = CampusAdmin, 2 = Staff, 3 = Student
  readonly isSubmitting = signal<boolean>(false);

  // Metrics
  readonly totalCampusesCount = computed(() => this.campuses().length);
  readonly campusAdminsCount = computed(() =>
    this.users().filter((u) => u.roles.includes('CampusAdmin')).length
  );
  readonly staffCount = computed(() =>
    this.users().filter((u) => u.roles.includes('Staff')).length
  );
  readonly activeGrantsCount = computed(() =>
    this.accessList().filter((a) => a.isActive).length
  );

  async ngOnInit(): Promise<void> {
    this.isLoading.set(true);
    try {
      const [userRes, campusRes] = await Promise.all([
        this.adminService.getUsers(1, 100),
        this.ticketService.getCampuses(),
      ]);
      this.users.set(userRes.items);
      this.campuses.set(campusRes);

      const targetUserId = this.route.snapshot.queryParamMap.get('userId');
      if (targetUserId) {
        this.selectedUserId.set(targetUserId);
        const inFiltered = this.filteredUsers().some((u) => u.id === targetUserId);
        if (!inFiltered) {
          this.roleFilter.set('All');
        }
        await this.loadUserAccess(targetUserId);
      } else {
        const initialList = this.filteredUsers();
        if (initialList.length > 0) {
          this.selectedUserId.set(initialList[0].id);
          await this.loadUserAccess(initialList[0].id);
        } else if (userRes.items.length > 0) {
          this.roleFilter.set('All');
          this.selectedUserId.set(userRes.items[0].id);
          await this.loadUserAccess(userRes.items[0].id);
        }
      }
    } catch {
      this.errorMessage.set('Failed to initialize campus access manager.');
    } finally {
      this.isLoading.set(false);
    }
  }

  onRoleFilterChange(role: string): void {
    this.roleFilter.set(role);
    const list = this.filteredUsers();
    if (list.length > 0) {
      this.selectedUserId.set(list[0].id);
      void this.loadUserAccess(list[0].id);
    } else {
      this.selectedUserId.set('');
      this.accessList.set([]);
    }
  }

  selectUser(user: ManagedUser): void {
    if (this.selectedUserId() === user.id) return;
    this.selectedUserId.set(user.id);
    void this.loadUserAccess(user.id);
  }

  async onUserChange(): Promise<void> {
    const uid = this.selectedUserId();
    if (uid) {
      await this.loadUserAccess(uid);
    } else {
      this.accessList.set([]);
    }
  }

  async loadUserAccess(userId: string): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const res = await this.adminService.getCampusAccess(userId);
      this.accessList.set(res.items);
    } catch {
      this.errorMessage.set('Failed to load campus permissions for the selected user.');
    } finally {
      this.isLoading.set(false);
    }
  }

  openGrantModal(): void {
    const user = this.selectedUser();
    if (user) {
      if (user.roles.includes('CampusAdmin')) {
        this.selectedAccessType.set(1);
      } else if (user.roles.includes('Staff')) {
        this.selectedAccessType.set(2);
      } else {
        this.selectedAccessType.set(3);
      }
    } else {
      this.selectedAccessType.set(1);
    }

    // Auto-select first campus that the user does not currently hold active access to
    const activeCampusIds = new Set(
      this.accessList()
        .filter((a) => a.isActive)
        .map((a) => a.campusId)
    );
    const unassigned = this.campuses().find((c) => !activeCampusIds.has(c.id));
    if (unassigned) {
      this.selectedCampusId.set(unassigned.id);
    } else if (this.campuses().length > 0) {
      this.selectedCampusId.set(this.campuses()[0].id);
    }

    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  async submitGrant(): Promise<void> {
    const userId = this.selectedUserId();
    const campusId = this.selectedCampusId();
    const accessType = Number(this.selectedAccessType());

    if (!userId || !campusId) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      const payload: GrantCampusAccessRequest = {
        userId,
        campusId,
        accessType,
      };
      await this.adminService.grantCampusAccess(payload);
      this.successMessage.set('Campus access granted successfully.');
      this.closeModal();
      await this.loadUserAccess(userId);
    } catch {
      this.errorMessage.set(
        'Failed to grant campus access. User may already have active access to this campus.'
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async revokeAccess(item: UserCampusAccessItem): Promise<void> {
    if (
      !confirm(
        `Are you sure you want to revoke campus access to ${this.getCampusName(item)}?`
      )
    ) {
      return;
    }

    try {
      await this.adminService.revokeCampusAccess(item.id);
      this.successMessage.set('Campus access revoked.');
      await this.loadUserAccess(this.selectedUserId());
    } catch {
      this.errorMessage.set('Failed to revoke campus access.');
    }
  }

  async reactivateAccess(item: UserCampusAccessItem): Promise<void> {
    try {
      await this.adminService.reactivateCampusAccess(item.id);
      this.successMessage.set('Campus access reactivated.');
      await this.loadUserAccess(this.selectedUserId());
    } catch {
      this.errorMessage.set('Failed to reactivate campus access.');
    }
  }

  getCampusName(item: UserCampusAccessItem): string {
    if (item.campusName) {
      return item.campusCode ? `${item.campusName} (${item.campusCode})` : item.campusName;
    }
    const c = this.campuses().find((x) => x.id === item.campusId);
    return c ? `${c.name} (${c.code})` : item.campusId;
  }

  getAccessTypeLabel(type: number | string): string {
    const num = Number(type);
    if (num === 1 || type === 'CampusAdmin') return 'Campus Administrator';
    if (num === 2 || type === 'Staff') return 'Staff Member';
    if (num === 3 || type === 'Student') return 'Student';
    return String(type);
  }

  roleClass(role: string): string {
    const slug = role.toLowerCase().replace(/\s+/g, '');
    return `role-chip--${slug}`;
  }

  statusLabel(status: ManagedUser['accountStatus']): string {
    if (typeof status === 'number') {
      return ({ 1: 'Active', 2: 'Suspended', 3: 'Deactivated' } as const)[status] ?? 'Unknown';
    }
    return String(status || 'Active');
  }
}
