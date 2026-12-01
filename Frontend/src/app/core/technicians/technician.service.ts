import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../auth/api-base-url.token';
import { TicketDetails } from '../tickets/ticket.models';
import {
  CreateWorkLogRequest,
  HoldTicketRequest,
  PaginatedTechnicians,
  SubmitCompletionRequest,
  TechnicianAssignmentSummary,
  TechnicianDashboardData,
  TechnicianDetails,
  TechnicianListItem,
  TicketCompletionItem,
  WorkLogItem,
} from './technician.models';

@Injectable({ providedIn: 'root' })
export class TechnicianService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  async getDashboard(): Promise<TechnicianDashboardData> {
    return await firstValueFrom(
      this.http.get<TechnicianDashboardData>(`${this.apiBaseUrl}/dashboard/technician`)
    );
  }

  async getMyAssignments(): Promise<TechnicianAssignmentSummary[]> {
    return await firstValueFrom(
      this.http.get<TechnicianAssignmentSummary[]>(
        `${this.apiBaseUrl}/technicians/me/assignments`
      )
    );
  }

  async startWork(ticketId: string): Promise<TicketDetails> {
    return await firstValueFrom(
      this.http.post<TicketDetails>(
        `${this.apiBaseUrl}/tickets/${ticketId}/start-work`,
        {}
      )
    );
  }

  async placeOnHold(ticketId: string, reason: string): Promise<TicketDetails> {
    const body: HoldTicketRequest = { reason };
    return await firstValueFrom(
      this.http.post<TicketDetails>(
        `${this.apiBaseUrl}/tickets/${ticketId}/hold`,
        body
      )
    );
  }

  async resumeWork(ticketId: string): Promise<TicketDetails> {
    return await firstValueFrom(
      this.http.post<TicketDetails>(
        `${this.apiBaseUrl}/tickets/${ticketId}/resume`,
        {}
      )
    );
  }

  async getWorkLogs(ticketId: string): Promise<WorkLogItem[]> {
    return await firstValueFrom(
      this.http.get<WorkLogItem[]>(
        `${this.apiBaseUrl}/tickets/${ticketId}/work-logs`
      )
    );
  }

  async addWorkLog(
    ticketId: string,
    request: CreateWorkLogRequest
  ): Promise<WorkLogItem> {
    return await firstValueFrom(
      this.http.post<WorkLogItem>(
        `${this.apiBaseUrl}/tickets/${ticketId}/work-logs`,
        request
      )
    );
  }

  async getCompletions(ticketId: string): Promise<TicketCompletionItem[]> {
    return await firstValueFrom(
      this.http.get<TicketCompletionItem[]>(
        `${this.apiBaseUrl}/tickets/${ticketId}/completions`
      )
    );
  }

  async submitCompletion(
    ticketId: string,
    request: SubmitCompletionRequest
  ): Promise<TicketCompletionItem> {
    return await firstValueFrom(
      this.http.post<TicketCompletionItem>(
        `${this.apiBaseUrl}/tickets/${ticketId}/completions`,
        request
      )
    );
  }

  async getMyProfile(): Promise<TechnicianDetails> {
    return await firstValueFrom(
      this.http.get<TechnicianDetails>(`${this.apiBaseUrl}/technicians/me`)
    );
  }

  async getSkills(): Promise<Array<{ id: string; name: string }>> {
    const res = await firstValueFrom(
      this.http.get<any>(`${this.apiBaseUrl}/skills?pageSize=100`)
    );
    return Array.isArray(res) ? res : (res?.items ?? []);
  }

  async getTechnicianProfile(id: string): Promise<TechnicianDetails> {
    return await firstValueFrom(
      this.http.get<TechnicianDetails>(`${this.apiBaseUrl}/technicians/${id}`)
    );
  }

  async getProfileByUserId(userId: string): Promise<TechnicianDetails | null> {
    try {
      return await firstValueFrom(
        this.http.get<TechnicianDetails>(`${this.apiBaseUrl}/technicians/user/${userId}`)
      );
    } catch {
      return null;
    }
  }

  async createProfile(
    userId: string,
    employeeIdentifier?: string,
    description?: string
  ): Promise<TechnicianDetails> {
    return await firstValueFrom(
      this.http.post<TechnicianDetails>(`${this.apiBaseUrl}/technicians`, {
        userId,
        employeeIdentifier,
        description,
      })
    );
  }

  async addSkill(technicianProfileId: string, skillId: string): Promise<void> {
    await firstValueFrom(
      this.http.post(`${this.apiBaseUrl}/technicians/${technicianProfileId}/skills`, {
        skillId,
      })
    );
  }

  async removeSkill(technicianProfileId: string, skillId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete(
        `${this.apiBaseUrl}/technicians/${technicianProfileId}/skills/${skillId}`
      )
    );
  }

  async authorizeCampus(
    technicianProfileId: string,
    campusId: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.post(
        `${this.apiBaseUrl}/technicians/${technicianProfileId}/campus-authorizations`,
        { campusId }
      )
    );
  }

  async revokeCampus(
    technicianProfileId: string,
    campusId: string
  ): Promise<void> {
    await firstValueFrom(
      this.http.delete(
        `${this.apiBaseUrl}/technicians/${technicianProfileId}/campus-authorizations/${campusId}`
      )
    );
  }

  async getTechnicians(page = 1, pageSize = 50, campusId?: string): Promise<PaginatedTechnicians> {
    let url = `${this.apiBaseUrl}/technicians?page=${page}&pageSize=${pageSize}`;
    if (campusId) {
      url += `&campusId=${encodeURIComponent(campusId)}`;
    }
    return await firstValueFrom(
      this.http.get<PaginatedTechnicians>(url)
    );
  }

  async syncSkills(technicianProfileId: string, skillIds: string[]): Promise<void> {
    await firstValueFrom(
      this.http.put(
        `${this.apiBaseUrl}/technicians/${technicianProfileId}/skills`,
        skillIds
      )
    );
  }

  async syncCampuses(technicianProfileId: string, campusIds: string[]): Promise<void> {
    await firstValueFrom(
      this.http.put(
        `${this.apiBaseUrl}/technicians/${technicianProfileId}/campuses`,
        campusIds
      )
    );
  }

  async activate(technicianProfileId: string): Promise<void> {
    await firstValueFrom(
      this.http.patch(
        `${this.apiBaseUrl}/technicians/${technicianProfileId}/activate`,
        {}
      )
    );
  }

  async deactivate(technicianProfileId: string): Promise<void> {
    await firstValueFrom(
      this.http.patch(
        `${this.apiBaseUrl}/technicians/${technicianProfileId}/deactivate`,
        {}
      )
    );
  }
}
