import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { UserManagementApi } from '../data-access/user-management.api';
import {
  ACCOUNT_STATUSES,
  AccountStatus,
  ASSIGNABLE_ROLES,
  CreateUserRequest,
  ManagedUser,
  PaginatedResponse,
} from '../models/user-management.models';

@Component({
  selector: 'app-user-list',
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './user-list.component.html',
  styleUrl: './user-list.component.scss',
})
export class UserListComponent implements OnInit {
  private readonly usersApi = inject(UserManagementApi);
  private readonly route = inject(ActivatedRoute);

  readonly users = signal<ManagedUser[]>([]);
  readonly totalCount = signal(0);
  readonly page = signal(1);
  readonly pageSize = 10;
  readonly searchTerm = signal('');
  readonly selectedRole = signal('');
  readonly activeFilter = signal<'all' | 'active' | 'suspended' | 'technician' | 'campus-admin' | 'central-admin'>('all');
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly createDialogOpen = signal(false);
  readonly roles = ASSIGNABLE_ROLES;
  readonly statuses = ACCOUNT_STATUSES;

  readonly activeCount = computed(() =>
    this.users().filter((u) => this.statusLabel(u.accountStatus) === 'Active').length
  );
  readonly suspendedCount = computed(() =>
    this.users().filter((u) => this.statusLabel(u.accountStatus) !== 'Active').length
  );
  readonly technicianCount = computed(() =>
    this.users().filter((u) => u.roles.includes('Technician')).length
  );
  readonly adminCount = computed(() =>
    this.users().filter((u) =>
      u.roles.some((r) => ['CampusAdmin', 'CentralAdmin', 'SystemAdmin'].includes(r))
    ).length
  );

  readonly createForm = {
    firstName: '',
    lastName: '',
    email: '',
    universityId: '',
    password: '',
    role: 'Student' as CreateUserRequest['role'],
    department: '',
  };

  ngOnInit(): void {
    void this.loadUsers();
    if (this.route.snapshot.queryParamMap.get('create') === 'true') {
      this.createDialogOpen.set(true);
    }
  }

  get filteredUsers(): ManagedUser[] {
    const term = this.searchTerm().trim().toLowerCase();
    const filter = this.activeFilter();
    const role = this.selectedRole();
    const tokens = term.split(/\s+/).filter(Boolean);

    return this.users().filter((user) => {
      const haystack = `${user.firstName || ''} ${user.lastName || ''} ${user.email || ''} ${user.universityId || ''} ${(user.roles || []).join(' ')} ${user.id || ''}`.toLowerCase();
      const matchesTerm =
        tokens.length === 0 || tokens.every((token) => haystack.includes(token));

      if (!matchesTerm) return false;

      if (role && !user.roles.includes(role as any)) {
        return false;
      }

      if (filter === 'active') {
        return this.statusLabel(user.accountStatus) === 'Active';
      }
      if (filter === 'suspended') {
        return (
          this.statusLabel(user.accountStatus) === 'Suspended' ||
          this.statusLabel(user.accountStatus) === 'Deactivated'
        );
      }
      if (filter === 'technician') {
        return user.roles.includes('Technician');
      }
      if (filter === 'campus-admin') {
        return user.roles.includes('CampusAdmin');
      }
      if (filter === 'central-admin') {
        return user.roles.includes('CentralAdmin');
      }

      return true;
    });
  }

  setFilter(filter: 'all' | 'active' | 'suspended' | 'technician' | 'campus-admin' | 'central-admin'): void {
    this.activeFilter.set(filter);
  }

  clearFilters(): void {
    this.searchTerm.set('');
    this.selectedRole.set('');
    this.activeFilter.set('all');
  }

  roleClass(role: string): string {
    const slug = role.toLowerCase().replace(/\s+/g, '');
    return `role-chip--${slug}`;
  }

  async confirmStatusChange(user: ManagedUser, event: Event): Promise<void> {
    const target = event.target as HTMLSelectElement;
    const newStatus = target.value as AccountStatus;
    if (newStatus !== 'Active') {
      const confirmed = window.confirm(
        `Are you sure you want to change ${user.firstName} ${user.lastName}'s account status to ${newStatus}? They will be blocked from logging in.`
      );
      if (!confirmed) {
        target.value = this.statusLabel(user.accountStatus);
        return;
      }
    }
    await this.updateStatus(user, event);
  }

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount() / this.pageSize));
  }

  get firstVisibleUser(): number {
    return this.totalCount() === 0 ? 0 : (this.page() - 1) * this.pageSize + 1;
  }

  get lastVisibleUser(): number {
    return Math.min(this.page() * this.pageSize, this.totalCount());
  }

  async loadUsers(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const response = await firstValueFrom(
        this.usersApi.getUsers(this.page(), this.pageSize),
      );
      this.applyPage(response);
    } catch (error) {
      this.errorMessage.set(this.getErrorMessage(error, 'Could not load user accounts.'));
    } finally {
      this.isLoading.set(false);
    }
  }

  async goToPage(page: number): Promise<void> {
    if (page < 1 || page > this.totalPages || page === this.page()) {
      return;
    }
    this.page.set(page);
    await this.loadUsers();
  }

  openCreateDialog(): void {
    this.errorMessage.set('');
    this.successMessage.set('');
    this.createDialogOpen.set(true);
  }

  closeCreateDialog(): void {
    if (!this.isSaving()) {
      this.createDialogOpen.set(false);
    }
  }

  async createUser(event: SubmitEvent): Promise<void> {
    event.preventDefault();
    if (this.isSaving()) {
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    const request: CreateUserRequest = {
      firstName: this.createForm.firstName.trim(),
      lastName: this.createForm.lastName.trim(),
      email: this.createForm.email.trim(),
      universityId: this.createForm.universityId.trim(),
      password: this.createForm.password,
      role: this.createForm.role,
      department: this.createForm.department.trim() || null,
    };

    try {
      await firstValueFrom(this.usersApi.createUser(request));
      this.createDialogOpen.set(false);
      this.createForm.firstName = '';
      this.createForm.lastName = '';
      this.createForm.email = '';
      this.createForm.universityId = '';
      this.createForm.password = '';
      this.createForm.role = 'Student';
      this.createForm.department = '';
      this.successMessage.set('User account created. The user must change their password at first sign-in.');
      this.page.set(1);
      await this.loadUsers();
    } catch (error) {
      this.errorMessage.set(this.getErrorMessage(error, 'Could not create the user account.'));
    } finally {
      this.isSaving.set(false);
    }
  }

  async updateStatus(user: ManagedUser, event: Event): Promise<void> {
    const status = (event.target as HTMLSelectElement).value as AccountStatus;
    if (user.roles.includes('SystemAdmin') || !this.statuses.includes(status)) {
      return;
    }

    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      await firstValueFrom(this.usersApi.updateStatus(user.id, status));
      await this.loadUsers();
      this.successMessage.set(`${user.firstName} ${user.lastName}'s account status was updated.`);
    } catch (error) {
      this.errorMessage.set(this.getErrorMessage(error, 'Could not update account status.'));
    }
  }

  statusLabel(status: ManagedUser['accountStatus']): AccountStatus | 'Unknown' {
    if (typeof status === 'number') {
      return ({ 1: 'Active', 2: 'Suspended', 3: 'Deactivated' } as const)[status] ?? 'Unknown';
    }

    return this.statuses.includes(status as AccountStatus)
      ? (status as AccountStatus)
      : 'Unknown';
  }

  statusClass(status: ManagedUser['accountStatus']): string {
    return `status-badge--${this.statusLabel(status).toLowerCase()}`;
  }

  private applyPage(response: PaginatedResponse<ManagedUser>): void {
    this.users.set(response.items);
    this.totalCount.set(response.totalCount);
    this.page.set(response.page);
  }

  private getErrorMessage(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 403) {
        return 'Your account is not permitted to manage users.';
      }

      if (error.error?.errors && typeof error.error.errors === 'object') {
        const msgs = (Object.values(error.error.errors) as unknown[][]).flat().filter(Boolean);
        if (msgs.length > 0) return msgs.join(' ');
      }

      return error.error?.detail ?? error.error?.title ?? fallback;
    }

    return fallback;
  }
}
