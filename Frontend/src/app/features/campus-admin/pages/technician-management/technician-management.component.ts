import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../../core/auth/auth.service';
import {
  TechnicianListItem,
} from '../../../../core/technicians/technician.models';
import { TechnicianService } from '../../../../core/technicians/technician.service';
import { CampusItem } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-technician-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './technician-management.component.html',
  styleUrl: './technician-management.component.scss',
})
export class TechnicianManagementComponent implements OnInit {
  private readonly technicianService = inject(TechnicianService);
  private readonly ticketService = inject(TicketService);
  private readonly authService = inject(AuthService);

  // Authority role check (§2.5: only Central and System Admin manage campus authorizations)
  readonly canManageCampuses = computed(() => {
    return this.authService.hasAnyRole(['CentralAdmin', 'SystemAdmin']);
  });

  // Data signals
  readonly technicians = signal<TechnicianListItem[]>([]);
  readonly allSkills = signal<Array<{ id: string; name: string }>>([]);
  readonly allCampuses = signal<CampusItem[]>([]);

  // State signals
  readonly isLoading = signal<boolean>(true);
  readonly isSaving = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Filters
  readonly searchTerm = signal<string>('');
  readonly filterSkillId = signal<string>('');
  readonly filterCampusId = signal<string>('');
  readonly filterDutyStatus = signal<string>('all'); // 'all' | 'active' | 'inactive'
  readonly filterMultiCampusOnly = signal<boolean>(false);

  // Edit Qualifications Modal
  readonly isEditModalOpen = signal<boolean>(false);
  readonly selectedTech = signal<TechnicianListItem | null>(null);
  readonly editSelectedSkillIds = signal<Set<string>>(new Set());
  readonly editSelectedCampusIds = signal<Set<string>>(new Set());
  readonly editEmployeeId = signal<string>('');
  readonly editIsActive = signal<boolean>(true);

  // Map lookups for fast rendering
  readonly skillsMap = computed(() => {
    return new Map(this.allSkills().map((s) => [s.id, s.name]));
  });

  readonly campusesMap = computed(() => {
    return new Map(this.allCampuses().map((c) => [c.id, c]));
  });

  // Filtered roster
  readonly filteredTechnicians = computed(() => {
    const term = this.searchTerm().trim().toLowerCase();
    const skill = this.filterSkillId();
    const campus = this.filterCampusId();
    const duty = this.filterDutyStatus();

    return this.technicians().filter((tech) => {
      // Search term
      if (term) {
        const matchesName = (tech.fullName || '').toLowerCase().includes(term);
        const matchesEmail = (tech.email || '').toLowerCase().includes(term);
        const matchesBadge = (tech.employeeIdentifier || '').toLowerCase().includes(term);
        if (!matchesName && !matchesEmail && !matchesBadge) return false;
      }

      // Skill filter
      if (skill && (!tech.skillIds || !tech.skillIds.includes(skill))) {
        return false;
      }

      // Campus filter
      if (campus && (!tech.authorizedCampusIds || !tech.authorizedCampusIds.includes(campus))) {
        return false;
      }

      // Campus Admin Scope Enforcer (§2.4, §3.4, §15.6):
      // Campus Administrators must only view technicians authorized for their assigned campus(es)
      if (!this.canManageCampuses()) {
        const myCampusIds = new Set(this.allCampuses().map((c) => c.id));
        const isAuthorizedForAdminCampus = (tech.authorizedCampusIds || []).some((id) =>
          myCampusIds.has(id)
        );
        if (!isAuthorizedForAdminCampus) {
          return false;
        }
      }

      // Multi-campus filter (§15.5 item 4)
      if (this.filterMultiCampusOnly() && (!tech.authorizedCampusIds || tech.authorizedCampusIds.length <= 1)) {
        return false;
      }

      // Duty status filter
      if (duty === 'active' && !tech.isActive) return false;
      if (duty === 'inactive' && tech.isActive) return false;

      return true;
    });
  });

  toggleMultiCampusFilter(): void {
    this.filterMultiCampusOnly.update((v) => !v);
  }

  async ngOnInit(): Promise<void> {
    await this.loadAllData();
  }

  async loadAllData(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');

    try {
      const campusesPromise = this.canManageCampuses()
        ? this.ticketService.getCampuses().catch(() => [])
        : this.ticketService.getMyCampuses().catch(() => []);

      const [techRes, skills, campuses] = await Promise.all([
        this.technicianService.getTechnicians(1, 100),
        this.technicianService.getSkills().catch(() => []),
        campusesPromise,
      ]);

      this.technicians.set(techRes.items || []);
      this.allSkills.set(skills || []);
      this.allCampuses.set(campuses || []);

      // Pre-select campus for single-campus administrators (§2.4)
      if (!this.canManageCampuses() && campuses.length === 1 && !this.filterCampusId()) {
        this.filterCampusId.set(campuses[0].id);
      }
    } catch {
      this.errorMessage.set('Failed to load technician roster and qualifications.');
    } finally {
      this.isLoading.set(false);
    }
  }

  getSkillName(skillId: string): string {
    return this.skillsMap().get(skillId) ?? 'Skill';
  }

  getCampusLabel(campusId: string): string {
    const c = this.campusesMap().get(campusId);
    return c ? `${c.name} (${c.code})` : 'Campus';
  }

  openEditModal(tech: TechnicianListItem): void {
    this.selectedTech.set(tech);
    this.editEmployeeId.set(tech.employeeIdentifier || '');
    this.editIsActive.set(tech.isActive);

    // Populate selected sets
    this.editSelectedSkillIds.set(new Set(tech.skillIds || []));
    this.editSelectedCampusIds.set(new Set(tech.authorizedCampusIds || []));

    this.errorMessage.set('');
    this.successMessage.set('');
    this.isEditModalOpen.set(true);
  }

  closeEditModal(): void {
    if (!this.isSaving()) {
      this.isEditModalOpen.set(false);
      this.selectedTech.set(null);
    }
  }

  toggleSkillSelection(skillId: string): void {
    const updated = new Set(this.editSelectedSkillIds());
    if (updated.has(skillId)) {
      updated.delete(skillId);
    } else {
      updated.add(skillId);
    }
    this.editSelectedSkillIds.set(updated);
  }

  toggleCampusSelection(campusId: string): void {
    const updated = new Set(this.editSelectedCampusIds());
    if (updated.has(campusId)) {
      updated.delete(campusId);
    } else {
      updated.add(campusId);
    }
    this.editSelectedCampusIds.set(updated);
  }

  async saveQualifications(): Promise<void> {
    const tech = this.selectedTech();
    if (!tech || this.isSaving()) return;

    this.isSaving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      const skillIds = Array.from(this.editSelectedSkillIds());
      const campusIds = Array.from(this.editSelectedCampusIds());

      // 1. Sync skills
      const syncOps: Promise<any>[] = [
        this.technicianService.syncSkills(tech.id, skillIds),
      ];

      // 2. Only Central Admin and System Admin can synchronize campus authorizations (§2.5)
      if (this.canManageCampuses()) {
        syncOps.push(this.technicianService.syncCampuses(tech.id, campusIds));
      }

      await Promise.all(syncOps);

      // 3. Sync duty status if toggled
      if (this.editIsActive() !== tech.isActive) {
        if (this.editIsActive()) {
          await this.technicianService.activate(tech.id);
        } else {
          await this.technicianService.deactivate(tech.id);
        }
      }

      this.successMessage.set(
        this.canManageCampuses()
          ? `Qualifications and campus authorizations saved for ${tech.fullName || 'Technician'}.`
          : `Qualifications and operational status saved for ${tech.fullName || 'Technician'}.`
      );
      this.isEditModalOpen.set(false);
      await this.loadAllData();
    } catch {
      this.errorMessage.set('Failed to save technician qualifications.');
    } finally {
      this.isSaving.set(false);
    }
  }

  async toggleDutyStatusDirect(tech: TechnicianListItem, event: Event): Promise<void> {
    event.stopPropagation();
    try {
      if (tech.isActive) {
        await this.technicianService.deactivate(tech.id);
      } else {
        await this.technicianService.activate(tech.id);
      }
      this.successMessage.set(
        `${tech.fullName || 'Technician'} is now ${!tech.isActive ? 'Active on duty' : 'Off-duty'}.`
      );
      await this.loadAllData();
    } catch {
      this.errorMessage.set('Could not update duty status.');
    }
  }
}
