import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../auth/api-base-url.token';
import {
  CategoryDetails,
  CategoryListItem,
  CreateCategoryRequest,
  CreateSkillRequest,
  PaginatedResult,
  SkillDetails,
  SkillListItem,
  UpdateCategoryRequest,
  UpdateSkillRequest,
} from './category.models';

@Injectable({
  providedIn: 'root',
})
export class CategoryService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  // ----------------------------------------------------
  // Categories API
  // ----------------------------------------------------

  async getCategories(page = 1, pageSize = 100): Promise<PaginatedResult<CategoryListItem>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    return firstValueFrom(
      this.http.get<PaginatedResult<CategoryListItem>>(`${this.apiBaseUrl}/categories`, {
        params,
        withCredentials: true,
      })
    );
  }

  async getCategoryById(id: string): Promise<CategoryDetails> {
    return firstValueFrom(
      this.http.get<CategoryDetails>(`${this.apiBaseUrl}/categories/${id}`, {
        withCredentials: true,
      })
    );
  }

  async createCategory(request: CreateCategoryRequest): Promise<CategoryDetails> {
    return firstValueFrom(
      this.http.post<CategoryDetails>(`${this.apiBaseUrl}/categories`, request, {
        withCredentials: true,
      })
    );
  }

  async updateCategory(id: string, request: UpdateCategoryRequest): Promise<CategoryDetails> {
    return firstValueFrom(
      this.http.put<CategoryDetails>(`${this.apiBaseUrl}/categories/${id}`, request, {
        withCredentials: true,
      })
    );
  }

  async activateCategory(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch(`${this.apiBaseUrl}/categories/${id}/activate`, {}, {
        withCredentials: true,
      })
    );
  }

  async deactivateCategory(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch(`${this.apiBaseUrl}/categories/${id}/deactivate`, {}, {
        withCredentials: true,
      })
    );
  }

  async addRequiredSkill(categoryId: string, skillId: string): Promise<void> {
    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });
    await firstValueFrom(
      this.http.post(
        `${this.apiBaseUrl}/categories/${categoryId}/skills`,
        JSON.stringify(skillId),
        { headers, withCredentials: true }
      )
    );
  }

  async removeRequiredSkill(categoryId: string, skillId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete(`${this.apiBaseUrl}/categories/${categoryId}/skills/${skillId}`, {
        withCredentials: true,
      })
    );
  }

  async syncCategorySkills(
    categoryId: string,
    currentSkillIds: string[],
    targetSkillIds: string[]
  ): Promise<void> {
    const toAdd = targetSkillIds.filter((id) => !currentSkillIds.includes(id));
    const toRemove = currentSkillIds.filter((id) => !targetSkillIds.includes(id));

    // Process removals first
    for (const skillId of toRemove) {
      await this.removeRequiredSkill(categoryId, skillId);
    }

    // Process additions
    for (const skillId of toAdd) {
      await this.addRequiredSkill(categoryId, skillId);
    }
  }

  // ----------------------------------------------------
  // Skills API
  // ----------------------------------------------------

  async getSkills(page = 1, pageSize = 100): Promise<PaginatedResult<SkillListItem>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    return firstValueFrom(
      this.http.get<PaginatedResult<SkillListItem>>(`${this.apiBaseUrl}/skills`, {
        params,
        withCredentials: true,
      })
    );
  }

  async getSkillById(id: string): Promise<SkillDetails> {
    return firstValueFrom(
      this.http.get<SkillDetails>(`${this.apiBaseUrl}/skills/${id}`, {
        withCredentials: true,
      })
    );
  }

  async createSkill(request: CreateSkillRequest): Promise<SkillDetails> {
    return firstValueFrom(
      this.http.post<SkillDetails>(`${this.apiBaseUrl}/skills`, request, {
        withCredentials: true,
      })
    );
  }

  async updateSkill(id: string, request: UpdateSkillRequest): Promise<SkillDetails> {
    return firstValueFrom(
      this.http.put<SkillDetails>(`${this.apiBaseUrl}/skills/${id}`, request, {
        withCredentials: true,
      })
    );
  }

  async activateSkill(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch(`${this.apiBaseUrl}/skills/${id}/activate`, {}, {
        withCredentials: true,
      })
    );
  }

  async deactivateSkill(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch(`${this.apiBaseUrl}/skills/${id}/deactivate`, {}, {
        withCredentials: true,
      })
    );
  }
}
