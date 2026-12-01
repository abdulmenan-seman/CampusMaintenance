import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { BuildingManageItem } from '../../../../core/campus-admin/campus-admin.models';
import { CampusAdminService } from '../../../../core/campus-admin/campus-admin.service';
import { CampusItem } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-building-management',
  standalone: true,
  imports: [FormsModule, ReactiveFormsModule],
  templateUrl: './building-management.component.html',
  styleUrl: './building-management.component.scss',
})
export class CampusBuildingManagementComponent implements OnInit {
  private readonly campusAdminService = inject(CampusAdminService);
  private readonly ticketService = inject(TicketService);
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);

  readonly buildings = signal<BuildingManageItem[]>([]);
  readonly campuses = signal<CampusItem[]>([]);
  readonly selectedCampusId = signal<string>('');

  // Filters & Search
  readonly searchQuery = signal<string>('');
  readonly statusFilter = signal<'all' | 'active' | 'inactive'>('all');

  // Async States
  readonly isLoading = signal<boolean>(true);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Modals & Selection
  readonly createModalOpen = signal<boolean>(false);
  readonly editModalOpen = signal<boolean>(false);
  readonly deactivateModalOpen = signal<boolean>(false);
  readonly selectedBuilding = signal<BuildingManageItem | null>(null);

  // Forms
  readonly buildingForm = this.fb.nonNullable.group({
    campusId: ['', Validators.required],
    name: ['', [Validators.required, Validators.minLength(2)]],
    code: ['', [Validators.required, Validators.maxLength(20)]],
    description: [''],
    location: [''],
  });

  readonly editForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    code: ['', [Validators.required, Validators.maxLength(20)]],
    description: [''],
    location: [''],
  });

  // KPI Metrics
  readonly totalBuildingsCount = computed(() => this.buildings().length);
  readonly activeBuildingsCount = computed(
    () => this.buildings().filter((b) => b.isActive !== false).length
  );
  readonly inactiveBuildingsCount = computed(
    () => this.buildings().filter((b) => b.isActive === false).length
  );

  // Filtered List
  readonly filteredBuildings = computed(() => {
    const query = this.searchQuery().trim().toLowerCase();
    const status = this.statusFilter();

    return this.buildings().filter((b) => {
      // Status filter
      if (status === 'active' && b.isActive === false) return false;
      if (status === 'inactive' && b.isActive !== false) return false;

      // Search query (multi-token matching)
      if (query) {
        const tokens = query.split(/\s+/).filter(Boolean);
        const text = `${b.code} ${b.name} ${b.description ?? ''} ${b.location ?? ''}`.toLowerCase();
        return tokens.every((token) => text.includes(token));
      }

      return true;
    });
  });

  async ngOnInit(): Promise<void> {
    await this.loadInitial();
  }

  async loadInitial(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const campuses = await this.ticketService.getMyCampuses();
      this.campuses.set(campuses);
      if (campuses.length > 0) {
        const queryCampusId = this.route.snapshot.queryParamMap.get('campusId');
        const matched = campuses.find((c) => c.id === queryCampusId);
        const targetId = matched ? matched.id : campuses[0].id;
        this.selectedCampusId.set(targetId);
        this.buildingForm.controls.campusId.setValue(targetId);
        await this.loadBuildings(targetId);
      }
    } catch {
      this.errorMessage.set('Could not load campuses.');
    } finally {
      this.isLoading.set(false);
    }
  }

  async onCampusChange(campusId: string): Promise<void> {
    this.selectedCampusId.set(campusId);
    this.buildingForm.controls.campusId.setValue(campusId);
    this.searchQuery.set('');
    this.statusFilter.set('all');
    await this.loadBuildings(campusId);
  }

  async loadBuildings(campusId: string): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.campusAdminService.getBuildings(campusId);
      this.buildings.set(data);
    } catch {
      this.errorMessage.set('Could not load buildings for this campus.');
    } finally {
      this.isLoading.set(false);
    }
  }

  // --- Create Modal ---
  openCreateModal(): void {
    this.buildingForm.patchValue({
      campusId: this.selectedCampusId(),
      name: '',
      code: '',
      description: '',
      location: '',
    });
    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    this.createModalOpen.set(false);
  }

  async submitBuilding(): Promise<void> {
    if (this.buildingForm.invalid || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    const raw = this.buildingForm.getRawValue();

    try {
      const created = await this.campusAdminService.createBuilding(
        raw.campusId,
        raw.name,
        raw.code,
        raw.description || undefined,
        raw.location || undefined
      );

      this.buildings.update((list) => [...list, created]);
      this.closeCreateModal();
      this.successMessage.set(`Building "${created.name}" created successfully.`);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to create building.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // --- Edit Modal ---
  async openEditModal(building: BuildingManageItem): Promise<void> {
    this.selectedBuilding.set(building);
    this.editForm.patchValue({
      name: building.name,
      code: building.code,
      description: building.description ?? '',
      location: building.location ?? '',
    });
    this.editModalOpen.set(true);

    // Optionally fetch full details to ensure description & location are complete
    try {
      const details = await this.campusAdminService.getBuildingDetails(building.id);
      if (details) {
        this.editForm.patchValue({
          name: details.name || building.name,
          code: details.code || building.code,
          description: details.description ?? '',
          location: details.location ?? '',
        });
      }
    } catch {
      // Use existing item values
    }
  }

  closeEditModal(): void {
    this.editModalOpen.set(false);
    this.selectedBuilding.set(null);
  }

  async submitEditBuilding(): Promise<void> {
    const building = this.selectedBuilding();
    if (!building || this.editForm.invalid || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    const raw = this.editForm.getRawValue();

    try {
      const updated = await this.campusAdminService.updateBuilding(
        building.id,
        raw.name,
        raw.code,
        raw.description || undefined,
        raw.location || undefined
      );

      this.buildings.update((list) =>
        list.map((b) => (b.id === building.id ? { ...b, ...updated } : b))
      );
      this.closeEditModal();
      this.successMessage.set(`Building "${raw.name}" updated successfully.`);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to update building details.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // --- Activate / Deactivate ---
  openDeactivateModal(building: BuildingManageItem): void {
    this.selectedBuilding.set(building);
    this.deactivateModalOpen.set(true);
  }

  closeDeactivateModal(): void {
    this.deactivateModalOpen.set(false);
    this.selectedBuilding.set(null);
  }

  async confirmDeactivateBuilding(): Promise<void> {
    const building = this.selectedBuilding();
    if (!building || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    try {
      await this.campusAdminService.deactivateBuilding(building.id);
      this.buildings.update((list) =>
        list.map((b) => (b.id === building.id ? { ...b, isActive: false } : b))
      );
      this.closeDeactivateModal();
      this.successMessage.set(`Building "${building.name}" has been deactivated.`);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to deactivate building.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async activateBuilding(building: BuildingManageItem): Promise<void> {
    if (this.isSubmitting()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    try {
      await this.campusAdminService.activateBuilding(building.id);
      this.buildings.update((list) =>
        list.map((b) => (b.id === building.id ? { ...b, isActive: true } : b))
      );
      this.successMessage.set(`Building "${building.name}" has been activated.`);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to activate building.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Reset Filters
  resetFilters(): void {
    this.searchQuery.set('');
    this.statusFilter.set('all');
  }
}
