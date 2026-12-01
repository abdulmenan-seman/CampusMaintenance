import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../auth/api-base-url.token';
import {
  AuditEventItem,
  GrantCampusAccessRequest,
  SystemAdminDashboardData,
  UserCampusAccessItem,
} from './system-admin.models';
import { ManagedUser, PaginatedResponse } from '../../features/user-management/models/user-management.models';

@Injectable({
  providedIn: 'root',
})
export class SystemAdminService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  async getDashboard(): Promise<SystemAdminDashboardData> {
    return firstValueFrom(
      this.http.get<SystemAdminDashboardData>(`${this.apiBaseUrl}/dashboard/system-admin`, {
        withCredentials: true,
      })
    );
  }

  async getUsers(page = 1, pageSize = 50): Promise<PaginatedResponse<ManagedUser>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    return firstValueFrom(
      this.http.get<PaginatedResponse<ManagedUser>>(`${this.apiBaseUrl}/users`, {
        params,
        withCredentials: true,
      })
    );
  }

  async getUser(id: string): Promise<ManagedUser> {
    return firstValueFrom(
      this.http.get<ManagedUser>(`${this.apiBaseUrl}/users/${encodeURIComponent(id)}`, {
        withCredentials: true,
      })
    );
  }

  async updateUserStatus(id: string, status: string): Promise<void> {
    return firstValueFrom(
      this.http.patch<void>(
        `${this.apiBaseUrl}/users/${encodeURIComponent(id)}/status`,
        { status },
        { withCredentials: true }
      )
    );
  }

  async assignRole(id: string, role: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(
        `${this.apiBaseUrl}/users/${encodeURIComponent(id)}/roles`,
        { role },
        { withCredentials: true }
      )
    );
  }

  async removeRole(id: string, role: string): Promise<void> {
    return firstValueFrom(
      this.http.delete<void>(
        `${this.apiBaseUrl}/users/${encodeURIComponent(id)}/roles/${encodeURIComponent(role)}`,
        { withCredentials: true }
      )
    );
  }

  async getCampusAccess(
    userId: string,
    page = 1,
    pageSize = 20
  ): Promise<PaginatedResponse<UserCampusAccessItem>> {
    const params = new HttpParams()
      .set('userId', userId)
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    return firstValueFrom(
      this.http.get<PaginatedResponse<UserCampusAccessItem>>(`${this.apiBaseUrl}/user-campus-access`, {
        params,
        withCredentials: true,
      })
    );
  }

  async grantCampusAccess(payload: GrantCampusAccessRequest): Promise<UserCampusAccessItem> {
    return firstValueFrom(
      this.http.post<UserCampusAccessItem>(`${this.apiBaseUrl}/user-campus-access`, payload, {
        withCredentials: true,
      })
    );
  }

  async revokeCampusAccess(id: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/user-campus-access/${id}/revoke`, {}, {
        withCredentials: true,
      })
    );
  }

  async reactivateCampusAccess(id: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/user-campus-access/${id}/reactivate`, {}, {
        withCredentials: true,
      })
    );
  }
}
