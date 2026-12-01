import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi, beforeEach } from 'vitest';
import {
  CategoryDetails,
  CategoryListItem,
  PaginatedResult,
  SkillDetails,
  SkillListItem,
} from '../../../../core/categories/category.models';
import { CategoryService } from '../../../../core/categories/category.service';
import { CategoryManagementComponent } from './category-management.component';

describe('CategoryManagementComponent', () => {
  let fixture: ComponentFixture<CategoryManagementComponent>;
  let component: CategoryManagementComponent;

  const mockCategories: CategoryListItem[] = [
    { id: 'cat-1', name: 'Plumbing Leak', defaultPriority: 'High', isActive: true },
    { id: 'cat-2', name: 'Electrical Failure', defaultPriority: 'Critical', isActive: true },
    { id: 'cat-3', name: 'Broken Furniture', defaultPriority: 'Low', isActive: false },
  ];

  const mockCategoryDetails: CategoryDetails = {
    id: 'cat-1',
    name: 'Plumbing Leak',
    description: 'Pipes, taps, and drains',
    defaultPriority: 'High',
    isActive: true,
    requiredSkillIds: ['skill-1'],
    createdAt: new Date().toISOString(),
  };

  const mockSkills: SkillListItem[] = [
    { id: 'skill-1', name: 'Plumbing Certified', isActive: true },
    { id: 'skill-2', name: 'High-Voltage Electrical', isActive: true },
  ];

  const mockSkillDetails: SkillDetails = {
    id: 'skill-1',
    name: 'Plumbing Certified',
    description: 'Master pipefitting and plumbing diagnostics',
    isActive: true,
    createdAt: new Date().toISOString(),
  };

  const fakeCategoryService = {
    getCategories: vi.fn().mockResolvedValue({
      items: mockCategories,
      totalCount: mockCategories.length,
      page: 1,
      pageSize: 100,
    } as PaginatedResult<CategoryListItem>),
    getCategoryById: vi.fn().mockImplementation((id: string) => {
      if (id === 'cat-1') return Promise.resolve(mockCategoryDetails);
      return Promise.resolve({
        id,
        name: 'Generic Category',
        description: 'Test description',
        defaultPriority: 'Medium',
        isActive: true,
        requiredSkillIds: [],
        createdAt: new Date().toISOString(),
      });
    }),
    createCategory: vi.fn().mockResolvedValue({
      id: 'cat-new',
      name: 'HVAC Malfunction',
      description: 'AC and heating repairs',
      defaultPriority: 'High',
      isActive: true,
      requiredSkillIds: [],
      createdAt: new Date().toISOString(),
    }),
    updateCategory: vi.fn().mockResolvedValue({
      id: 'cat-1',
      name: 'Plumbing & Drainage Leak',
      description: 'Updated description',
      defaultPriority: 'Critical',
      isActive: true,
      requiredSkillIds: ['skill-1', 'skill-2'],
      createdAt: new Date().toISOString(),
    }),
    activateCategory: vi.fn().mockResolvedValue(undefined),
    deactivateCategory: vi.fn().mockResolvedValue(undefined),
    syncCategorySkills: vi.fn().mockResolvedValue(undefined),
    getSkills: vi.fn().mockResolvedValue({
      items: mockSkills,
      totalCount: mockSkills.length,
      page: 1,
      pageSize: 100,
    } as PaginatedResult<SkillListItem>),
    getSkillById: vi.fn().mockResolvedValue(mockSkillDetails),
    createSkill: vi.fn().mockResolvedValue({
      id: 'skill-new',
      name: 'Carpentry',
      description: 'Woodwork and furniture',
      isActive: true,
      createdAt: new Date().toISOString(),
    }),
    updateSkill: vi.fn().mockResolvedValue({
      id: 'skill-1',
      name: 'Master Plumbing',
      description: 'Updated skill',
      isActive: true,
      createdAt: new Date().toISOString(),
    }),
    activateSkill: vi.fn().mockResolvedValue(undefined),
    deactivateSkill: vi.fn().mockResolvedValue(undefined),
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    await TestBed.configureTestingModule({
      imports: [CategoryManagementComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        { provide: CategoryService, useValue: fakeCategoryService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CategoryManagementComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should initialize and load categories and skills', () => {
    expect(component).toBeTruthy();
    expect(fakeCategoryService.getCategories).toHaveBeenCalled();
    expect(fakeCategoryService.getSkills).toHaveBeenCalled();
    expect(component.categories().length).toBe(3);
    expect(component.skills().length).toBe(2);
  });

  it('should filter categories by search keyword', () => {
    component.categorySearchTerm.set('Plumbing');
    expect(component.filteredCategories().length).toBe(1);
    expect(component.filteredCategories()[0].name).toBe('Plumbing Leak');

    component.categorySearchTerm.set('Nonexistent');
    expect(component.filteredCategories().length).toBe(0);
  });

  it('should filter categories by active/inactive status', () => {
    component.categoryStatusFilter.set('inactive');
    expect(component.filteredCategories().length).toBe(1);
    expect(component.filteredCategories()[0].name).toBe('Broken Furniture');

    component.categoryStatusFilter.set('active');
    expect(component.filteredCategories().length).toBe(2);
  });

  it('should open create category modal and submit new category', async () => {
    component.openCreateCategoryModal();
    expect(component.isCategoryModalOpen()).toBe(true);
    expect(component.isEditingCategory()).toBe(false);

    component.categoryFormName.set('HVAC Malfunction');
    component.categoryFormDescription.set('AC and heating repairs');
    component.categoryFormDefaultPriority.set('High');

    await component.saveCategory();

    expect(fakeCategoryService.createCategory).toHaveBeenCalledWith({
      name: 'HVAC Malfunction',
      description: 'AC and heating repairs',
      defaultPriority: 'High',
    });
    expect(component.isCategoryModalOpen()).toBe(false);
    expect(component.successMessage()).toContain('created successfully');
  });

  it('should open edit category modal and update category details and skills', async () => {
    const targetCat = mockCategories[0];
    await component.openEditCategoryModal(targetCat);

    expect(component.isCategoryModalOpen()).toBe(true);
    expect(component.isEditingCategory()).toBe(true);
    expect(component.categoryFormName()).toBe('Plumbing Leak');

    // Toggle a second skill
    component.toggleCategorySkill('skill-2');
    expect(component.categoryFormRequiredSkillIds().has('skill-2')).toBe(true);

    component.categoryFormName.set('Plumbing & Drainage Leak');
    await component.saveCategory();

    expect(fakeCategoryService.updateCategory).toHaveBeenCalled();
    expect(fakeCategoryService.syncCategorySkills).toHaveBeenCalledWith(
      'cat-1',
      ['skill-1'],
      expect.arrayContaining(['skill-1', 'skill-2'])
    );
    expect(component.isCategoryModalOpen()).toBe(false);
  });

  it('should toggle category active and deactivation status', async () => {
    const activeCat = mockCategories[0];
    await component.toggleCategoryActive(activeCat);
    expect(fakeCategoryService.deactivateCategory).toHaveBeenCalledWith('cat-1');

    const inactiveCat = mockCategories[2];
    await component.toggleCategoryActive(inactiveCat);
    expect(fakeCategoryService.activateCategory).toHaveBeenCalledWith('cat-3');
  });

  it('should switch to skills tab and toggle skill active status', async () => {
    component.activeTab.set('skills');
    expect(component.activeTab()).toBe('skills');

    const skill = mockSkills[0];
    await component.toggleSkillActive(skill);
    expect(fakeCategoryService.deactivateSkill).toHaveBeenCalledWith('skill-1');
  });
});
