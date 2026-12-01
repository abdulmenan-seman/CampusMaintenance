import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../auth/api-base-url.token';
import { TicketPriority } from '../tickets/ticket.models';
import {
  AdminTicketItem,
  BuildingManageItem,
  CampusAdminDashboardData,
  PaginatedAdminTickets,
  PossibleDuplicateItem,
  RecommendedTechnicianItem,
} from './campus-admin.models';

@Injectable({ providedIn: 'root' })
export class CampusAdminService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  async getDashboard(campusId?: string): Promise<CampusAdminDashboardData> {
    let params = new HttpParams();
    if (campusId) {
      params = params.set('campusId', campusId);
    }
    return await firstValueFrom(
      this.http.get<CampusAdminDashboardData>(
        `${this.apiBaseUrl}/dashboard/campus-admin`,
        { params }
      )
    );
  }

  async getAdminQueue(
    status?: string,
    priority?: string,
    page = 1,
    pageSize = 20,
    reopenRequestsOnly?: boolean,
    campusId?: string,
    supportRequestsOnly?: boolean
  ): Promise<PaginatedAdminTickets> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (status) {
      params = params.set('status', status);
    }
    if (priority) {
      params = params.set('priority', priority);
    }
    if (campusId) {
      params = params.set('campusId', campusId);
    }
    if (reopenRequestsOnly) {
      params = params.set('reopenRequestsOnly', 'true');
    }
    if (supportRequestsOnly) {
      params = params.set('supportRequestsOnly', 'true');
    }

    return await firstValueFrom(
      this.http.get<PaginatedAdminTickets>(
        `${this.apiBaseUrl}/tickets/admin-queue`,
        { params }
      )
    );
  }

  async approveTicket(ticketId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/approve`, {})
    );
  }

  async rejectTicket(ticketId: string, reason: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/reject`, {
        reason,
      })
    );
  }

  async reopenTicket(ticketId: string, reason?: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/reopen`, {
        reason,
      })
    );
  }

  async changePriority(
    ticketId: string,
    priority: TicketPriority,
    reason = 'Administrative triage adjustment'
  ): Promise<void> {
    await firstValueFrom(
      this.http.patch<void>(`${this.apiBaseUrl}/tickets/${ticketId}/priority`, {
        priority,
        reason,
      })
    );
  }

  async getPossibleDuplicates(
    ticketId: string
  ): Promise<PossibleDuplicateItem[]> {
    return await firstValueFrom(
      this.http.get<PossibleDuplicateItem[]>(
        `${this.apiBaseUrl}/tickets/${ticketId}/possible-duplicates`
      )
    );
  }

  async confirmDuplicate(
    ticketId: string,
    canonicalTicketId: string,
    reason?: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${this.apiBaseUrl}/tickets/${ticketId}/duplicates/confirm`,
        { canonicalTicketId, reason }
      )
    );
  }

  async dismissDuplicate(
    ticketId: string,
    candidateTicketId: string,
    reason?: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${this.apiBaseUrl}/tickets/${ticketId}/duplicates/dismiss`,
        { candidateTicketId, reason }
      )
    );
  }

  async getRecommendedTechnicians(
    ticketId: string,
    includeCrossCampus = false
  ): Promise<RecommendedTechnicianItem[]> {
    let params = new HttpParams();
    if (includeCrossCampus) {
      params = params.set('includeCrossCampus', 'true');
    }
    return await firstValueFrom(
      this.http.get<RecommendedTechnicianItem[]>(
        `${this.apiBaseUrl}/tickets/${ticketId}/recommended-technicians`,
        { params }
      )
    );
  }

  async assignTechnician(
    ticketId: string,
    technicianProfileId: string,
    assignmentReason?: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/assign`, {
        technicianProfileId,
        assignmentReason,
      })
    );
  }

  async reassignTechnician(
    ticketId: string,
    newTechnicianProfileId: string,
    reassignmentReason: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/reassign`, {
        newTechnicianProfileId,
        reassignmentReason,
      })
    );
  }

  async getTicketAssignments(ticketId: string): Promise<any[]> {
    return await firstValueFrom(
      this.http.get<any[]>(`${this.apiBaseUrl}/tickets/${ticketId}/assignments`)
    );
  }

  async verifyCompletion(
    ticketId: string,
    completionId: string,
    notes?: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${this.apiBaseUrl}/tickets/${ticketId}/completions/${completionId}/verify`,
        { notes }
      )
    );
  }

  async returnForRework(
    ticketId: string,
    completionId: string,
    rejectionReason: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${this.apiBaseUrl}/tickets/${ticketId}/completions/${completionId}/return-for-rework`,
        { rejectionReason }
      )
    );
  }

  async getBuildings(campusId?: string): Promise<BuildingManageItem[]> {
    let params = new HttpParams().set('pageSize', '100');
    if (campusId) {
      params = params.set('campusId', campusId);
    }
    const res = await firstValueFrom(
      this.http.get<any>(`${this.apiBaseUrl}/buildings`, {
        params,
      })
    );
    return Array.isArray(res) ? res : (res?.items ?? []);
  }

  async getBuildingDetails(id: string): Promise<BuildingManageItem> {
    return await firstValueFrom(
      this.http.get<BuildingManageItem>(`${this.apiBaseUrl}/buildings/${id}`)
    );
  }

  async createBuilding(
    campusId: string,
    name: string,
    code: string,
    description?: string,
    location?: string
  ): Promise<BuildingManageItem> {
    return await firstValueFrom(
      this.http.post<BuildingManageItem>(`${this.apiBaseUrl}/buildings`, {
        campusId,
        name,
        code,
        description,
        location,
      })
    );
  }

  async updateBuilding(
    id: string,
    name: string,
    code: string,
    description?: string,
    location?: string
  ): Promise<BuildingManageItem> {
    return await firstValueFrom(
      this.http.put<BuildingManageItem>(`${this.apiBaseUrl}/buildings/${id}`, {
        name,
        code,
        description,
        location,
      })
    );
  }

  async activateBuilding(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch<void>(`${this.apiBaseUrl}/buildings/${id}/activate`, {})
    );
  }

  async deactivateBuilding(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch<void>(`${this.apiBaseUrl}/buildings/${id}/deactivate`, {})
    );
  }
}
