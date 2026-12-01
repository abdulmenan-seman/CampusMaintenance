import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  CategoryDetails,
  CategoryListItem,
  CreateCategoryRequest,
  CreateSkillRequest,
  SkillDetails,
  SkillListItem,
  UpdateCategoryRequest,
  UpdateSkillRequest,
} from '../../../../core/categories/category.models';
import { CategoryService } from '../../../../core/categories/category.service';
import { TicketPriority } from '../../../../core/tickets/ticket.models';

@Component({
  selector: 'app-category-management',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './category-management.component.html',
  styleUrl: './category-management.component.scss',
})
export class CategoryManagementComponent implements OnInit {
  private readonly categoryService = inject(CategoryService);

  // Active Tab
  readonly activeTab = signal<'categories' | 'skills'>('categories');

  // Master Data Signals
  readonly categories = signal<CategoryListItem[]>([]);
  readonly categoryDetailsMap = signal<Map<string, CategoryDetails>>(new Map());
  readonly skills = signal<SkillListItem[]>([]);

  // State Signals
  readonly isLoading = signal<boolean>(true);
  readonly isSaving = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Category Filters
  readonly categorySearchTerm = signal<string>('');
  readonly categoryStatusFilter = signal<'all' | 'active' | 'inactive'>('all');

  // Skill Filters
  readonly skillSearchTerm = signal<string>('');
  readonly skillStatusFilter = signal<'all' | 'active' | 'inactive'>('all');

  // Modals - Category
  readonly isCategoryModalOpen = signal<boolean>(false);
  readonly isEditingCategory = signal<boolean>(false);
  readonly editingCategoryId = signal<string | null>(null);
  readonly categoryFormName = signal<string>('');
  readonly categoryFormDescription = signal<string>('');
  readonly categoryFormDefaultPriority = signal<TicketPriority | ''>('');
  readonly categoryFormRequiredSkillIds = signal<Set<string>>(new Set());
  private originalCategorySkillIds: string[] = [];

  // Modals - Skill
  readonly isSkillModalOpen = signal<boolean>(false);
  readonly isEditingSkill = signal<boolean>(false);
  readonly editingSkillId = signal<string | null>(null);
  readonly skillFormName = signal<string>('');
  readonly skillFormDescription = signal<string>('');

  // Fast Lookups
  readonly skillsMap = computed(() => {
    return new Map(this.skills().map((s) => [s.id, s.name]));
  });

  readonly filteredCategories = computed(() => {
    const term = this.categorySearchTerm().trim().toLowerCase();
    const status = this.categoryStatusFilter();

    return this.categories().filter((cat) => {
      if (status === 'active' && !cat.isActive) return false;
      if (status === 'inactive' && cat.isActive) return false;

      if (term) {
        const matchesName = (cat.name || '').toLowerCase().includes(term);
        const details = this.categoryDetailsMap().get(cat.id);
        const matchesDesc = (details?.description || '').toLowerCase().includes(term);
        if (!matchesName && !matchesDesc) return false;
      }

      return true;
    });
  });

  readonly filteredSkills = computed(() => {
    const term = this.skillSearchTerm().trim().toLowerCase();
    const status = this.skillStatusFilter();

    return this.skills().filter((skill) => {
      if (status === 'active' && !skill.isActive) return false;
      if (status === 'inactive' && skill.isActive) return false;

      if (term) {
        return (skill.name || '').toLowerCase().includes(term);
      }

      return true;
    });
  });

  ngOnInit(): void {
    this.loadData();
  }

  async loadData(): Promise<void> {
    this.isLoading.set(true);
    this.clearMessages();

    try {
      const [catsRes, skillsRes] = await Promise.all([
        this.categoryService.getCategories(1, 100),
        this.categoryService.getSkills(1, 100),
      ]);

      this.categories.set(catsRes.items || []);
      this.skills.set(skillsRes.items || []);

      // Load category details in parallel for required skills mapping
      await this.loadCategoryDetails(catsRes.items || []);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to load categories and skills.';
      this.errorMessage.set(msg);
    } finally {
      this.isLoading.set(false);
    }
  }

  private async loadCategoryDetails(categoryList: CategoryListItem[]): Promise<void> {
    const detailPromises = categoryList.map(async (cat) => {
      try {
        const details = await this.categoryService.getCategoryById(cat.id);
        return { id: cat.id, details };
      } catch {
        return null;
      }
    });

    const results = await Promise.all(detailPromises);
    const newMap = new Map<string, CategoryDetails>();
    for (const res of results) {
      if (res) {
        newMap.set(res.id, res.details);
      }
    }
    this.categoryDetailsMap.set(newMap);
  }

  // ----------------------------------------------------
  // Category Modal Handlers
  // ----------------------------------------------------

  openCreateCategoryModal(): void {
    this.clearMessages();
    this.isEditingCategory.set(false);
    this.editingCategoryId.set(null);
    this.categoryFormName.set('');
    this.categoryFormDescription.set('');
    this.categoryFormDefaultPriority.set('');
    this.categoryFormRequiredSkillIds.set(new Set());
    this.originalCategorySkillIds = [];
    this.isCategoryModalOpen.set(true);
  }

  async openEditCategoryModal(cat: CategoryListItem): Promise<void> {
    this.clearMessages();
    this.isEditingCategory.set(true);
    this.editingCategoryId.set(cat.id);
    this.categoryFormName.set(cat.name);
    this.categoryFormDefaultPriority.set(cat.defaultPriority ?? '');

    let details = this.categoryDetailsMap().get(cat.id);
    if (!details) {
      try {
        details = await this.categoryService.getCategoryById(cat.id);
        const map = new Map(this.categoryDetailsMap());
        map.set(cat.id, details);
        this.categoryDetailsMap.set(map);
      } catch {
        details = undefined;
      }
    }

    this.categoryFormDescription.set(details?.description || '');
    const skillIds = details?.requiredSkillIds || [];
    this.categoryFormRequiredSkillIds.set(new Set(skillIds));
    this.originalCategorySkillIds = [...skillIds];

    this.isCategoryModalOpen.set(true);
  }

  toggleCategorySkill(skillId: string): void {
    const current = new Set(this.categoryFormRequiredSkillIds());
    if (current.has(skillId)) {
      current.delete(skillId);
    } else {
      current.add(skillId);
    }
    this.categoryFormRequiredSkillIds.set(current);
  }

  async saveCategory(): Promise<void> {
    const name = this.categoryFormName().trim();
    if (!name) {
      this.errorMessage.set('Category name is required.');
      return;
    }

    this.isSaving.set(true);
    this.clearMessages();

    const priorityValue = this.categoryFormDefaultPriority() || null;
    const descValue = this.categoryFormDescription().trim() || null;
    const targetSkills = Array.from(this.categoryFormRequiredSkillIds());

    try {
      if (this.isEditingCategory()) {
        const id = this.editingCategoryId()!;
        const req: UpdateCategoryRequest = {
          name,
          description: descValue,
          defaultPriority: priorityValue,
        };
        const updated = await this.categoryService.updateCategory(id, req);

        // Sync required skills
        await this.categoryService.syncCategorySkills(
          id,
          this.originalCategorySkillIds,
          targetSkills
        );

        // Refresh details
        const refreshedDetails = await this.categoryService.getCategoryById(id);
        const map = new Map(this.categoryDetailsMap());
        map.set(id, refreshedDetails);
        this.categoryDetailsMap.set(map);

        // Update list
        this.categories.update((cats) =>
          cats.map((c) => (c.id === id ? { ...c, name: updated.name, defaultPriority: updated.defaultPriority } : c))
        );

        this.successMessage.set(`Category "${name}" updated successfully.`);
      } else {
        const req: CreateCategoryRequest = {
          name,
          description: descValue,
          defaultPriority: priorityValue,
        };
        const created = await this.categoryService.createCategory(req);

        // Link required skills if any were selected
        if (targetSkills.length > 0) {
          await this.categoryService.syncCategorySkills(created.id, [], targetSkills);
        }

        const refreshedDetails = await this.categoryService.getCategoryById(created.id);
        const map = new Map(this.categoryDetailsMap());
        map.set(created.id, refreshedDetails);
        this.categoryDetailsMap.set(map);

        this.categories.update((cats) => [
          ...cats,
          {
            id: created.id,
            name: created.name,
            defaultPriority: created.defaultPriority,
            isActive: created.isActive ?? true,
          },
        ]);

        this.successMessage.set(`Category "${name}" created successfully.`);
      }

      this.isCategoryModalOpen.set(false);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to save category.';
      this.errorMessage.set(msg);
    } finally {
      this.isSaving.set(false);
    }
  }

  async toggleCategoryActive(cat: CategoryListItem): Promise<void> {
    this.clearMessages();
    this.isSaving.set(true);

    try {
      if (cat.isActive) {
        await this.categoryService.deactivateCategory(cat.id);
        this.categories.update((cats) =>
          cats.map((c) => (c.id === cat.id ? { ...c, isActive: false } : c))
        );
        this.successMessage.set(`Category "${cat.name}" deactivated.`);
      } else {
        await this.categoryService.activateCategory(cat.id);
        this.categories.update((cats) =>
          cats.map((c) => (c.id === cat.id ? { ...c, isActive: true } : c))
        );
        this.successMessage.set(`Category "${cat.name}" activated.`);
      }
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to update category status.';
      this.errorMessage.set(msg);
    } finally {
      this.isSaving.set(false);
    }
  }

  // ----------------------------------------------------
  // Skill Modal Handlers
  // ----------------------------------------------------

  openCreateSkillModal(): void {
    this.clearMessages();
    this.isEditingSkill.set(false);
    this.editingSkillId.set(null);
    this.skillFormName.set('');
    this.skillFormDescription.set('');
    this.isSkillModalOpen.set(true);
  }

  async openEditSkillModal(skill: SkillListItem): Promise<void> {
    this.clearMessages();
    this.isEditingSkill.set(true);
    this.editingSkillId.set(skill.id);
    this.skillFormName.set(skill.name);

    try {
      const details = await this.categoryService.getSkillById(skill.id);
      this.skillFormDescription.set(details.description || '');
    } catch {
      this.skillFormDescription.set('');
    }

    this.isSkillModalOpen.set(true);
  }

  async saveSkill(): Promise<void> {
    const name = this.skillFormName().trim();
    if (!name) {
      this.errorMessage.set('Skill name is required.');
      return;
    }

    this.isSaving.set(true);
    this.clearMessages();

    const descValue = this.skillFormDescription().trim() || null;

    try {
      if (this.isEditingSkill()) {
        const id = this.editingSkillId()!;
        const req: UpdateSkillRequest = { name, description: descValue };
        const updated = await this.categoryService.updateSkill(id, req);

        this.skills.update((items) =>
          items.map((s) => (s.id === id ? { ...s, name: updated.name } : s))
        );

        this.successMessage.set(`Skill "${name}" updated successfully.`);
      } else {
        const req: CreateSkillRequest = { name, description: descValue };
        const created = await this.categoryService.createSkill(req);

        this.skills.update((items) => [
          ...items,
          {
            id: created.id,
            name: created.name,
            isActive: created.isActive,
          },
        ]);

        this.successMessage.set(`Skill "${name}" created successfully.`);
      }

      this.isSkillModalOpen.set(false);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to save skill.';
      this.errorMessage.set(msg);
    } finally {
      this.isSaving.set(false);
    }
  }

  async toggleSkillActive(skill: SkillListItem): Promise<void> {
    this.clearMessages();
    this.isSaving.set(true);

    try {
      if (skill.isActive) {
        await this.categoryService.deactivateSkill(skill.id);
        this.skills.update((items) =>
          items.map((s) => (s.id === skill.id ? { ...s, isActive: false } : s))
        );
        this.successMessage.set(`Skill "${skill.name}" deactivated.`);
      } else {
        await this.categoryService.activateSkill(skill.id);
        this.skills.update((items) =>
          items.map((s) => (s.id === skill.id ? { ...s, isActive: true } : s))
        );
        this.successMessage.set(`Skill "${skill.name}" activated.`);
      }
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to update skill status.';
      this.errorMessage.set(msg);
    } finally {
      this.isSaving.set(false);
    }
  }

  // ----------------------------------------------------
  // Helpers
  // ----------------------------------------------------

  getCategorySkills(categoryId: string): string[] {
    const details = this.categoryDetailsMap().get(categoryId);
    return details?.requiredSkillIds || [];
  }

  getSkillName(skillId: string): string {
    return this.skillsMap().get(skillId) ?? 'Skill';
  }

  closeCategoryModal(): void {
    if (!this.isSaving()) {
      this.isCategoryModalOpen.set(false);
    }
  }

  closeSkillModal(): void {
    if (!this.isSaving()) {
      this.isSkillModalOpen.set(false);
    }
  }

  private clearMessages(): void {
    this.errorMessage.set('');
    this.successMessage.set('');
  }
}
