import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';
import { CampusItem } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

export const MAJOR_TIMEZONES = [
  { value: 'UTC', label: 'UTC — Universal Coordinated Time' },
  { value: 'Eastern Standard Time', label: 'EST / America/New_York (Eastern)' },
  { value: 'Central Standard Time', label: 'CST / America/Chicago (Central)' },
  { value: 'Mountain Standard Time', label: 'MST / America/Denver (Mountain)' },
  { value: 'Pacific Standard Time', label: 'PST / America/Los_Angeles (Pacific)' },
  { value: 'Europe/London', label: 'GMT / Europe/London' },
  { value: 'Africa/Nairobi', label: 'EAT / Africa/Nairobi (East Africa)' },
  { value: 'Asia/Dubai', label: 'GST / Asia/Dubai (Gulf)' },
  { value: 'Asia/Kolkata', label: 'IST / Asia/Kolkata (India)' },
  { value: 'Asia/Singapore', label: 'SGT / Asia/Singapore' },
  { value: 'Australia/Sydney', label: 'AEST / Australia/Sydney' },
] as const;

@Component({
  selector: 'app-campus-management',
  standalone: true,
  imports: [ReactiveFormsModule, FormsModule, RouterLink],
  templateUrl: './campus-management.component.html',
  styleUrl: './campus-management.component.scss',
})
export class CampusManagementComponent implements OnInit {
  private readonly ticketService = inject(TicketService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly timezones = MAJOR_TIMEZONES;

  readonly canManageBuildings = computed(() =>
    this.auth.hasAnyRole(['CampusAdmin', 'CentralAdmin', 'SystemAdmin'])
  );

  readonly campuses = signal<CampusItem[]>([]);
  readonly isLoading = signal<boolean>(true);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Filters & Search
  readonly searchTerm = signal<string>('');
  readonly statusFilter = signal<'all' | 'active' | 'inactive'>('all');

  // Modals
  readonly createModalOpen = signal<boolean>(false);
  readonly editModalOpen = signal<boolean>(false);
  readonly selectedCampusForEdit = signal<CampusItem | null>(null);

  // Metrics
  readonly totalCampusesCount = computed(() => this.campuses().length);
  readonly activeCampusesCount = computed(() => this.campuses().filter((c) => c.isActive).length);
  readonly inactiveCampusesCount = computed(() => this.campuses().filter((c) => !c.isActive).length);

  // Computed Filtered Campuses
  readonly filteredCampuses = computed(() => {
    const term = this.searchTerm().trim().toLowerCase();
    const filter = this.statusFilter();
    const tokens = term.split(/\s+/).filter(Boolean);

    return this.campuses().filter((c) => {
      const haystack = `${c.name || ''} ${c.code || ''} ${c.address || ''} ${c.description || ''} ${c.timeZoneId || ''}`.toLowerCase();
      const matchesTerm = tokens.length === 0 || tokens.every((token) => haystack.includes(token));
      if (!matchesTerm) return false;

      if (filter === 'active') return c.isActive;
      if (filter === 'inactive') return !c.isActive;
      return true;
    });
  });

  readonly campusForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(200)]],
    code: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(20)]],
    description: [''],
    address: [''],
    timeZoneId: ['UTC', Validators.required],
  });

  readonly editForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(200)]],
    code: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(20)]],
    description: [''],
    address: [''],
    timeZoneId: ['UTC', Validators.required],
  });

  async ngOnInit(): Promise<void> {
    await this.loadCampuses();
  }

  async loadCampuses(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.ticketService.getCampuses();
      this.campuses.set(data);
    } catch {
      this.errorMessage.set('Failed to load campuses.');
    } finally {
      this.isLoading.set(false);
    }
  }

  setFilter(filter: 'all' | 'active' | 'inactive'): void {
    this.statusFilter.set(filter);
  }

  clearFilters(): void {
    this.searchTerm.set('');
    this.statusFilter.set('all');
  }

  openCreateModal(): void {
    this.campusForm.reset({
      name: '',
      code: '',
      description: '',
      address: '',
      timeZoneId: 'UTC',
    });
    this.errorMessage.set('');
    this.successMessage.set('');
    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    this.createModalOpen.set(false);
  }

  async openEditModal(campus: CampusItem): Promise<void> {
    this.selectedCampusForEdit.set(campus);
    this.errorMessage.set('');
    this.successMessage.set('');

    this.editForm.reset({
      name: campus.name,
      code: campus.code,
      description: campus.description || '',
      address: campus.address || '',
      timeZoneId: campus.timeZoneId || 'UTC',
    });

    this.editModalOpen.set(true);

    try {
      const full = await this.ticketService.getCampusById(campus.id);
      this.editForm.patchValue({
        name: full.name,
        code: full.code,
        description: full.description || '',
        address: full.address || '',
        timeZoneId: full.timeZoneId || 'UTC',
      });
    } catch {
      // Use prefilled fallback
    }
  }

  closeEditModal(): void {
    this.editModalOpen.set(false);
    this.selectedCampusForEdit.set(null);
  }

  async submitCreate(): Promise<void> {
    if (this.campusForm.invalid || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    const val = this.campusForm.getRawValue();

    try {
      const created = await this.ticketService.createCampus({
        name: val.name.trim(),
        code: val.code.trim().toUpperCase(),
        description: val.description.trim() || undefined,
        address: val.address.trim() || undefined,
        timeZoneId: val.timeZoneId.trim() || 'UTC',
      });

      this.closeCreateModal();
      this.successMessage.set(`Campus "${created.name}" (${created.code}) created successfully.`);
      await this.loadCampuses();
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? err?.error?.message ?? 'Failed to create campus.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async submitEdit(): Promise<void> {
    const campus = this.selectedCampusForEdit();
    if (!campus || this.editForm.invalid || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    const val = this.editForm.getRawValue();

    try {
      const updated = await this.ticketService.updateCampus(campus.id, {
        name: val.name.trim(),
        code: val.code.trim().toUpperCase(),
        description: val.description.trim() || undefined,
        address: val.address.trim() || undefined,
        timeZoneId: val.timeZoneId.trim() || 'UTC',
      });

      this.closeEditModal();
      this.successMessage.set(`Campus "${updated.name}" (${updated.code}) updated successfully.`);
      await this.loadCampuses();
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? err?.error?.message ?? 'Failed to update campus.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async toggleStatus(campus: CampusItem): Promise<void> {
    if (campus.isActive) {
      const confirmed = window.confirm(
        `Are you sure you want to deactivate "${campus.name}" (${campus.code})?\n\nDeactivating this campus will prevent users from submitting new tickets and disable service operations for this location.`
      );
      if (!confirmed) return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      if (campus.isActive) {
        await this.ticketService.deactivateCampus(campus.id);
        this.successMessage.set(`Campus "${campus.name}" deactivated.`);
      } else {
        await this.ticketService.activateCampus(campus.id);
        this.successMessage.set(`Campus "${campus.name}" activated.`);
      }
      await this.loadCampuses();
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? err?.error?.message ?? 'Failed to update campus status.');
    } finally {
      this.isSubmitting.set(false);
    }
  }
}
