import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { SystemAdminService } from '../../../core/system-admin/system-admin.service';
import { UserCampusAccessItem } from '../../../core/system-admin/system-admin.models';
import { TechnicianDetails } from '../../../core/technicians/technician.models';
import { TechnicianService } from '../../../core/technicians/technician.service';
import { CampusItem } from '../../../core/tickets/ticket.models';
import { TicketService } from '../../../core/tickets/ticket.service';
import { UserManagementApi } from '../data-access/user-management.api';
import {
  ACCOUNT_STATUSES,
  AccountStatus,
  ASSIGNABLE_ROLES,
  ManagedUser,
} from '../models/user-management.models';

const ROLE_DETAILS: Record<
  string,
  { title: string; badgeClass: string; description: string; scope: string }
> = {
  Student: {
    title: 'Student / Reporter',
    badgeClass: 'role-chip--student',
    description: 'Submits facilities issues, tracks progress timelines, and confirms resolution.',
    scope: 'Personal Requests',
  },
  Staff: {
    title: 'University Staff',
    badgeClass: 'role-chip--staff',
    description: 'Campus employee reporting with departmental equipment tracking.',
    scope: 'Departmental Requests',
  },
  Technician: {
    title: 'Maintenance Technician',
    badgeClass: 'role-chip--technician',
    description: 'Field service technician. Assigned to work orders matched to verified trade skills within authorized campuses.',
    scope: 'Assigned Work Orders',
  },
  CampusAdmin: {
    title: 'Campus Facility Administrator',
    badgeClass: 'role-chip--campusadmin',
    description: 'Triages submitted campus tickets, dispatches technicians, and monitors local campus SLA compliance.',
    scope: 'Authorized Campus',
  },
  CentralAdmin: {
    title: 'Central Multi-Campus Director',
    badgeClass: 'role-chip--centraladmin',
    description: 'Cross-campus visibility, ticket escalation handling, technician workload balancing, and SLA policies.',
    scope: 'All Campuses',
  },
  SystemAdmin: {
    title: 'System Administrator',
    badgeClass: 'role-chip--systemadmin',
    description: 'Platform master governance, user identity lifecycle, role provisioning, audit trails, and technical health monitoring.',
    scope: 'System-wide',
  },
};

const STATUS_DESCRIPTIONS: Record<AccountStatus, { title: string; detail: string }> = {
  Active: {
    title: 'Active Account',
    detail: 'User can sign in and perform all authorized actions across web and mobile.',
  },
  Suspended: {
    title: 'Suspended (Temporary)',
    detail: 'Sign-in is blocked immediately. Work orders and historical audit records are preserved.',
  },
  Deactivated: {
    title: 'Deactivated (Archived)',
    detail: 'Account is permanently archived. All active sessions are terminated.',
  },
};

@Component({
  selector: 'app-user-detail',
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './user-detail.component.html',
  styleUrl: './user-detail.component.scss',
})
export class UserDetailComponent implements OnInit {
  private readonly usersApi = inject(UserManagementApi);
  private readonly technicianService = inject(TechnicianService);
  private readonly ticketService = inject(TicketService);
  private readonly adminService = inject(SystemAdminService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);

  readonly user = signal<ManagedUser | null>(null);
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly statuses = ACCOUNT_STATUSES;
  readonly availableRoles = ASSIGNABLE_ROLES;
  readonly selectedRole = signal<(typeof ASSIGNABLE_ROLES)[number]>('Student');
  readonly copied = signal<boolean>(false);

  readonly roleDetails = ROLE_DETAILS;
  readonly statusDescriptions = STATUS_DESCRIPTIONS;

  // Campus Access Signals (§15.6)
  readonly campusAccess = signal<UserCampusAccessItem[]>([]);
  readonly isLoadingCampusAccess = signal<boolean>(false);

  // Technician Specific Signals (§4.10, §4.11, §3.3)
  readonly techProfile = signal<TechnicianDetails | null>(null);
  readonly allSkills = signal<Array<{ id: string; name: string }>>([]);
  readonly allCampuses = signal<CampusItem[]>([]);
  readonly selectedSkillToAdd = signal<string>('');
  readonly selectedCampusToAuthorize = signal<string>('');
  readonly isLoadingTech = signal<boolean>(false);
  readonly isSavingTech = signal<boolean>(false);

  ngOnInit(): void {
    void this.loadUser();
  }

  async loadUser(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.errorMessage.set('No user ID was provided.');
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const userData = await firstValueFrom(this.usersApi.getUser(id));
      this.user.set(userData);

      const tasks: Promise<void>[] = [this.loadCampusAccess(userData.id)];
      if (userData.roles.includes('Technician')) {
        tasks.push(this.loadTechProfile(userData.id));
      } else {
        this.techProfile.set(null);
      }
      await Promise.all(tasks);
    } catch (error) {
      this.errorMessage.set(this.getErrorMessage(error, 'Could not load this user.'));
    } finally {
      this.isLoading.set(false);
    }
  }

  async loadCampusAccess(userId: string): Promise<void> {
    this.isLoadingCampusAccess.set(true);
    try {
      const res = await this.adminService.getCampusAccess(userId);
      this.campusAccess.set(res.items.filter((item) => item.isActive));
    } catch {
      this.campusAccess.set([]);
    } finally {
      this.isLoadingCampusAccess.set(false);
    }
  }

  copyUserId(id: string): void {
    if (navigator?.clipboard) {
      navigator.clipboard.writeText(id);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    }
  }

  accessTypeLabel(type: number | string): string {
    if (type === 1 || type === 'CampusAdmin') return 'Campus Administrator';
    if (type === 2 || type === 'Staff') return 'Staff Member';
    if (type === 3 || type === 'Student') return 'Student / Resident';
    return 'Authorized User';
  }

  async loadTechProfile(userId: string): Promise<void> {
    this.isLoadingTech.set(true);
    try {
      const [profileData, skillsData, campusesData] = await Promise.all([
        this.technicianService.getProfileByUserId(userId),
        this.allSkills().length > 0
          ? Promise.resolve(this.allSkills())
          : this.technicianService.getSkills().catch(() => []),
        this.allCampuses().length > 0
          ? Promise.resolve(this.allCampuses())
          : this.ticketService.getCampuses().catch(() => []),
      ]);
      this.techProfile.set(profileData);
      this.allSkills.set(skillsData);
      this.allCampuses.set(campusesData);
    } catch {
      this.techProfile.set(null);
    } finally {
      this.isLoadingTech.set(false);
    }
  }

  get assignedSkills(): Array<{ id: string; name: string }> {
    const profile = this.techProfile();
    if (!profile) return [];
    const skillIds = new Set(profile.skillIds || []);
    return this.allSkills().filter((s) => skillIds.has(s.id));
  }

  get unassignedSkills(): Array<{ id: string; name: string }> {
    const profile = this.techProfile();
    if (!profile) return this.allSkills();
    const skillIds = new Set(profile.skillIds || []);
    return this.allSkills().filter((s) => !skillIds.has(s.id));
  }

  get authorizedCampuses(): CampusItem[] {
    const profile = this.techProfile();
    if (!profile) return [];
    const authCampusIds = new Set(
      (profile.campusAuthorizations || [])
        .filter((ca: any) => !ca.authorizationStatus || ca.authorizationStatus === 'Active')
        .map((ca: any) => ca.campusId)
    );
    return this.allCampuses().filter((c) => authCampusIds.has(c.id));
  }

  get unauthorizedCampuses(): CampusItem[] {
    const profile = this.techProfile();
    if (!profile) return this.allCampuses();
    const authCampusIds = new Set(
      (profile.campusAuthorizations || [])
        .filter((ca: any) => !ca.authorizationStatus || ca.authorizationStatus === 'Active')
        .map((ca: any) => ca.campusId)
    );
    return this.allCampuses().filter((c) => !authCampusIds.has(c.id));
  }

  async assignSkill(): Promise<void> {
    const profile = this.techProfile();
    const skillId = this.selectedSkillToAdd();
    if (!profile || !skillId || this.isSavingTech()) return;

    this.isSavingTech.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      await this.technicianService.addSkill(profile.id, skillId);
      this.successMessage.set('Trade skill successfully assigned.');
      this.selectedSkillToAdd.set('');
      await this.loadTechProfile(this.user()!.id);
    } catch (err) {
      this.errorMessage.set(this.getErrorMessage(err, 'Could not assign skill.'));
    } finally {
      this.isSavingTech.set(false);
    }
  }

  async removeSkill(skillId: string): Promise<void> {
    const profile = this.techProfile();
    if (!profile || this.isSavingTech()) return;

    this.isSavingTech.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      await this.technicianService.removeSkill(profile.id, skillId);
      this.successMessage.set('Trade skill removed.');
      await this.loadTechProfile(this.user()!.id);
    } catch (err) {
      this.errorMessage.set(this.getErrorMessage(err, 'Could not remove skill.'));
    } finally {
      this.isSavingTech.set(false);
    }
  }

  async authorizeCampus(): Promise<void> {
    const profile = this.techProfile();
    const campusId = this.selectedCampusToAuthorize();
    if (!profile || !campusId || this.isSavingTech()) return;

    this.isSavingTech.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      await this.technicianService.authorizeCampus(profile.id, campusId);
      this.successMessage.set('Campus authorization granted.');
      this.selectedCampusToAuthorize.set('');
      await this.loadTechProfile(this.user()!.id);
    } catch (err) {
      this.errorMessage.set(this.getErrorMessage(err, 'Could not authorize campus.'));
    } finally {
      this.isSavingTech.set(false);
    }
  }

  async revokeCampus(campusId: string): Promise<void> {
    const profile = this.techProfile();
    if (!profile || this.isSavingTech()) return;

    this.isSavingTech.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      await this.technicianService.revokeCampus(profile.id, campusId);
      this.successMessage.set('Campus authorization revoked.');
      await this.loadTechProfile(this.user()!.id);
    } catch (err) {
      this.errorMessage.set(this.getErrorMessage(err, 'Could not revoke campus.'));
    } finally {
      this.isSavingTech.set(false);
    }
  }

  async initializeTechProfile(): Promise<void> {
    const user = this.user();
    if (!user || this.isSavingTech()) return;

    this.isSavingTech.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      await this.technicianService.createProfile(
        user.id,
        user.universityId,
        `${user.firstName} ${user.lastName} - Maintenance Technician`
      );
      this.successMessage.set('Technician profile initialized successfully.');
      await this.loadTechProfile(user.id);
    } catch (err) {
      this.errorMessage.set(this.getErrorMessage(err, 'Could not initialize technician profile.'));
    } finally {
      this.isSavingTech.set(false);
    }
  }

  async updateStatus(event: Event): Promise<void> {
    const user = this.user();
    const select = event.target as HTMLSelectElement;
    const status = select.value as AccountStatus;
    if (!user || user.roles.includes('SystemAdmin') || !this.statuses.includes(status)) {
      return;
    }

    if (status !== 'Active') {
      const ok = window.confirm(
        `Are you sure you want to change ${user.firstName} ${user.lastName}'s account status to ${status}? Sign-in privileges will be immediately revoked.`
      );
      if (!ok) {
        select.value = this.statusLabel(user.accountStatus);
        return;
      }
    }

    await this.runAction(
      () => this.usersApi.updateStatus(user.id, status),
      `Account status successfully changed to ${status}.`,
    );
  }

  roleClass(role: string): string {
    const slug = role.toLowerCase().replace(/\s+/g, '');
    return `role-chip--${slug}`;
  }

  async addRole(): Promise<void> {
    const user = this.user();
    if (!user || user.roles.includes(this.selectedRole())) {
      return;
    }

    await this.runAction(
      () => this.usersApi.assignRole(user.id, this.selectedRole()),
      `${this.selectedRole()} role assigned.`,
    );
  }

  async removeRole(role: string): Promise<void> {
    const user = this.user();
    if (!user || role === 'SystemAdmin') {
      return;
    }

    if (!window.confirm(`Remove the ${role} role from ${user.firstName} ${user.lastName}?`)) {
      return;
    }

    await this.runAction(
      () => this.usersApi.removeRole(user.id, role),
      `${role} role removed.`,
    );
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

  private async runAction(
    action: () => ReturnType<UserManagementApi['updateStatus']>,
    successMessage: string,
  ): Promise<void> {
    if (this.isSaving()) {
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      const targetUserId = this.user()?.id;
      await firstValueFrom(action());
      if (targetUserId && this.auth.user()?.userId === targetUserId) {
        try {
          await this.auth.refreshSession();
        } catch {
          // Session refresh best-effort
        }
      }
      await this.loadUser();
      if (!this.errorMessage()) {
        this.successMessage.set(successMessage);
      }
    } catch (error) {
      this.errorMessage.set(this.getErrorMessage(error, 'The requested change could not be saved.'));
    } finally {
      this.isSaving.set(false);
    }
  }

  private getErrorMessage(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 403) {
        return 'Your account is not permitted to perform this action.';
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
