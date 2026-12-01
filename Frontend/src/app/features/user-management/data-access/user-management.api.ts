import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/auth/api-base-url.token';
import {
  AccountStatus,
  CreateUserRequest,
  ManagedUser,
  PaginatedResponse,
} from '../models/user-management.models';

@Injectable({ providedIn: 'root' })
export class UserManagementApi {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);
  private readonly usersUrl = `${this.apiBaseUrl}/users`;

  getUsers(page: number, pageSize: number): Observable<PaginatedResponse<ManagedUser>> {
    return this.http.get<PaginatedResponse<ManagedUser>>(this.usersUrl, {
      params: { page, pageSize },
    });
  }

  getUser(id: string): Observable<ManagedUser> {
    return this.http.get<ManagedUser>(`${this.usersUrl}/${encodeURIComponent(id)}`);
  }

  createUser(request: CreateUserRequest): Observable<ManagedUser> {
    return this.http.post<ManagedUser>(this.usersUrl, request);
  }

  updateStatus(id: string, status: AccountStatus): Observable<void> {
    return this.http.patch<void>(
      `${this.usersUrl}/${encodeURIComponent(id)}/status`,
      { status },
    );
  }

  assignRole(id: string, role: string): Observable<void> {
    return this.http.post<void>(
      `${this.usersUrl}/${encodeURIComponent(id)}/roles`,
      { role },
    );
  }

  removeRole(id: string, role: string): Observable<void> {
    return this.http.delete<void>(
      `${this.usersUrl}/${encodeURIComponent(id)}/roles/${encodeURIComponent(role)}`,
    );
  }
}
