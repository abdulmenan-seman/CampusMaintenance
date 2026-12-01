import { LowerCasePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  CreateSlaPolicyRequest,
  SlaPolicyItem,
  UpdateSlaPolicyRequest,
} from '../../../../core/central-admin/central-admin.models';
import { CentralAdminService } from '../../../../core/central-admin/central-admin.service';
import { CampusItem, CategoryItem, TicketPriority } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-sla-policy-management',
  standalone: true,
  imports: [RouterLink, ReactiveFormsModule, LowerCasePipe],
  templateUrl: './sla-policy.component.html',
  styleUrl: './sla-policy.component.scss',
})
export class SlaPolicyManagementComponent implements OnInit {
  private readonly centralAdminService = inject(CentralAdminService);
  private readonly ticketService = inject(TicketService);
  private readonly fb = inject(FormBuilder);

  readonly policies = signal<SlaPolicyItem[]>([]);
  readonly campuses = signal<CampusItem[]>([]);
  readonly categories = signal<CategoryItem[]>([]);
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Modal State
  readonly isModalOpen = signal<boolean>(false);
  readonly editingPolicyId = signal<string | null>(null);
  readonly isSubmitting = signal<boolean>(false);

  readonly policyForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    priority: ['Medium' as TicketPriority, [Validators.required]],
    campusId: [''],
    categoryId: [''],
    responseTargetHours: [4, [Validators.required, Validators.min(1)]],
    resolutionTargetHours: [24, [Validators.required, Validators.min(1)]],
    warningThresholdPercentage: [75, [Validators.required, Validators.min(10), Validators.max(99)]],
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([
      this.loadPolicies(),
      this.loadCatalogs(),
    ]);
  }

  async loadCatalogs(): Promise<void> {
    try {
      const [camps, cats] = await Promise.all([
        this.ticketService.getCampuses(),
        this.ticketService.getCategories(),
      ]);
      this.campuses.set(camps);
      this.categories.set(cats);
    } catch {
      // Ignored non-critical failure
    }
  }

  async loadPolicies(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.centralAdminService.getSlaPolicies();
      this.policies.set(data);
    } catch {
      this.errorMessage.set('Failed to load SLA policies.');
    } finally {
      this.isLoading.set(false);
    }
  }

  getCampusName(campusId?: string | null): string {
    if (!campusId) return 'All Institutional Campuses';
    const c = this.campuses().find((camp) => camp.id === campusId);
    return c ? c.name : 'Institutional Scope';
  }

  getCategoryName(categoryId?: string | null): string {
    if (!categoryId) return 'All Maintenance Categories';
    const cat = this.categories().find((ct) => ct.id === categoryId);
    return cat ? cat.name : 'Category Scope';
  }

  openCreateModal(): void {
    this.editingPolicyId.set(null);
    this.policyForm.reset({
      name: '',
      priority: 'Medium',
      campusId: '',
      categoryId: '',
      responseTargetHours: 4,
      resolutionTargetHours: 24,
      warningThresholdPercentage: 75,
    });
    this.isModalOpen.set(true);
  }

  openEditModal(p: SlaPolicyItem): void {
    this.editingPolicyId.set(p.id);
    this.policyForm.patchValue({
      name: p.name,
      priority: p.priority,
      campusId: p.campusId || '',
      categoryId: p.categoryId || '',
      responseTargetHours: p.responseTargetHours,
      resolutionTargetHours: p.resolutionTargetHours,
      warningThresholdPercentage: p.warningThresholdPercentage,
    });
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  async onSubmit(): Promise<void> {
    if (this.policyForm.invalid) {
      this.policyForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    const formVal = this.policyForm.value;
    const editingId = this.editingPolicyId();

    try {
      if (editingId) {
        const payload: UpdateSlaPolicyRequest = {
          name: formVal.name!,
          responseTargetHours: formVal.responseTargetHours!,
          resolutionTargetHours: formVal.resolutionTargetHours!,
          warningThresholdPercentage: formVal.warningThresholdPercentage!,
          campusId: formVal.campusId ? formVal.campusId : null,
          categoryId: formVal.categoryId ? formVal.categoryId : null,
        };
        await this.centralAdminService.updateSlaPolicy(editingId, payload);
        this.successMessage.set(`SLA Policy "${formVal.name}" successfully updated.`);
      } else {
        const payload: CreateSlaPolicyRequest = {
          name: formVal.name!,
          priority: formVal.priority as TicketPriority,
          responseTargetHours: formVal.responseTargetHours!,
          resolutionTargetHours: formVal.resolutionTargetHours!,
          warningThresholdPercentage: formVal.warningThresholdPercentage!,
          campusId: formVal.campusId ? formVal.campusId : null,
          categoryId: formVal.categoryId ? formVal.categoryId : null,
        };
        await this.centralAdminService.createSlaPolicy(payload);
        this.successMessage.set(`New SLA Policy "${formVal.name}" successfully created.`);
      }
      this.closeModal();
      await this.loadPolicies();
    } catch {
      this.errorMessage.set('Failed to save SLA policy.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async deletePolicy(policy: SlaPolicyItem): Promise<void> {
    if (!confirm(`Are you sure you want to deactivate SLA policy "${policy.name}"?`)) {
      return;
    }

    try {
      await this.centralAdminService.deleteSlaPolicy(policy.id);
      this.successMessage.set(`SLA Policy "${policy.name}" deactivated.`);
      await this.loadPolicies();
    } catch {
      this.errorMessage.set('Failed to deactivate SLA policy.');
    }
  }
}
