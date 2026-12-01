import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../auth/api-base-url.token';
import {
  BuildingItem,
  CampusItem,
  CategoryItem,
  CreateTicketRequest,
  PaginatedTickets,
  ReporterDashboardData,
  TicketAttachment,
  TicketComment,
  TicketDetails,
  TicketHistoryItem,
  UpdateTicketRequest,
} from './ticket.models';

@Injectable({ providedIn: 'root' })
export class TicketService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  async getReporterDashboard(): Promise<ReporterDashboardData> {
    return await firstValueFrom(
      this.http.get<ReporterDashboardData>(`${this.apiBaseUrl}/dashboard/reporter`)
    );
  }

  async getMyTickets(
    page = 1,
    pageSize = 20,
    status?: string
  ): Promise<PaginatedTickets> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (status) {
      params = params.set('status', status);
    }

    return await firstValueFrom(
      this.http.get<PaginatedTickets>(`${this.apiBaseUrl}/tickets/mine`, { params })
    );
  }

  async getTicketById(id: string): Promise<TicketDetails> {
    const ticket = await firstValueFrom(
      this.http.get<TicketDetails>(`${this.apiBaseUrl}/tickets/${id}`)
    );
    return await this.enrichTicketDetails(ticket);
  }

  private async enrichTicketDetails(ticket: TicketDetails): Promise<TicketDetails> {
    if (!ticket) return ticket;
    if (ticket.campusName && ticket.buildingName && ticket.categoryName) {
      return ticket;
    }

    try {
      const [campuses, buildings, categories] = await Promise.all([
        !ticket.campusName ? this.getCampuses().catch(() => []) : Promise.resolve([]),
        !ticket.buildingName ? this.getBuildings(ticket.campusId).catch(() => []) : Promise.resolve([]),
        !ticket.categoryName ? this.getCategories().catch(() => []) : Promise.resolve([]),
      ]);

      if (!ticket.campusName && campuses.length > 0) {
        const found = campuses.find((c) => c.id === ticket.campusId);
        if (found) {
          ticket.campusName = found.name;
          ticket.campusCode = found.code;
        }
      }

      if (!ticket.buildingName && buildings.length > 0) {
        const found = buildings.find((b) => b.id === ticket.buildingId);
        if (found) {
          ticket.buildingName = found.name;
          ticket.buildingCode = found.code;
        }
      }

      if (!ticket.categoryName && categories.length > 0) {
        const found = categories.find((c) => c.id === ticket.categoryId);
        if (found) {
          ticket.categoryName = found.name;
        }
      }
    } catch {
      // Fallback silently if any catalog lookup fails
    }

    return ticket;
  }

  async createTicket(request: CreateTicketRequest): Promise<TicketDetails> {
    return await firstValueFrom(
      this.http.post<TicketDetails>(`${this.apiBaseUrl}/tickets`, request)
    );
  }

  async updateTicket(id: string, request: UpdateTicketRequest): Promise<TicketDetails> {
    const res = await firstValueFrom(
      this.http.put<TicketDetails>(`${this.apiBaseUrl}/tickets/${id}`, request)
    );
    return await this.enrichTicketDetails(res);
  }

  async getCampuses(): Promise<CampusItem[]> {
    const res = await firstValueFrom(
      this.http.get<any>(`${this.apiBaseUrl}/campuses?pageSize=100`)
    );
    return Array.isArray(res) ? res : (res?.items ?? []);
  }

  async getMyCampuses(): Promise<CampusItem[]> {
    const res = await firstValueFrom(
      this.http.get<any>(`${this.apiBaseUrl}/campuses/my-campuses`, {
        withCredentials: true,
      })
    );
    return Array.isArray(res) ? res : (res?.items ?? []);
  }

  async getBuildings(campusId?: string): Promise<BuildingItem[]> {
    let params = new HttpParams().set('pageSize', '100');
    if (campusId) {
      params = params.set('campusId', campusId);
    }
    const res = await firstValueFrom(
      this.http.get<any>(`${this.apiBaseUrl}/buildings`, { params })
    );
    return Array.isArray(res) ? res : (res?.items ?? []);
  }

  async getCategories(): Promise<CategoryItem[]> {
    const res = await firstValueFrom(
      this.http.get<any>(`${this.apiBaseUrl}/categories?pageSize=100`)
    );
    return Array.isArray(res) ? res : (res?.items ?? []);
  }

  async createCampus(request: {
    name: string;
    code: string;
    description?: string;
    address?: string;
    timeZoneId?: string;
  }): Promise<CampusItem> {
    return await firstValueFrom(
      this.http.post<CampusItem>(`${this.apiBaseUrl}/campuses`, {
        name: request.name,
        code: request.code,
        description: request.description || undefined,
        address: request.address || undefined,
        timeZoneId: request.timeZoneId || 'UTC',
      })
    );
  }

  async updateCampus(
    id: string,
    request: {
      name: string;
      code: string;
      description?: string;
      address?: string;
      timeZoneId?: string;
    }
  ): Promise<CampusItem> {
    return await firstValueFrom(
      this.http.put<CampusItem>(`${this.apiBaseUrl}/campuses/${id}`, {
        name: request.name,
        code: request.code,
        description: request.description || undefined,
        address: request.address || undefined,
        timeZoneId: request.timeZoneId || 'UTC',
      })
    );
  }

  async getCampusById(id: string): Promise<CampusItem> {
    return await firstValueFrom(
      this.http.get<CampusItem>(`${this.apiBaseUrl}/campuses/${id}`)
    );
  }

  async activateCampus(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch<void>(`${this.apiBaseUrl}/campuses/${id}/activate`, {})
    );
  }

  async deactivateCampus(id: string): Promise<void> {
    await firstValueFrom(
      this.http.patch<void>(`${this.apiBaseUrl}/campuses/${id}/deactivate`, {})
    );
  }

  async getComments(ticketId: string): Promise<TicketComment[]> {
    return await firstValueFrom(
      this.http.get<TicketComment[]>(`${this.apiBaseUrl}/tickets/${ticketId}/comments`)
    );
  }

  async addComment(
    ticketId: string,
    content: string,
    isInternal = false
  ): Promise<TicketComment> {
    return await firstValueFrom(
      this.http.post<TicketComment>(
        `${this.apiBaseUrl}/tickets/${ticketId}/comments`,
        { content, isInternal }
      )
    );
  }

  async getHistory(ticketId: string): Promise<TicketHistoryItem[]> {
    const raw = await firstValueFrom(
      this.http.get<any[]>(`${this.apiBaseUrl}/tickets/${ticketId}/history`)
    );
    return (raw || []).map((h) => ({
      ...h,
      eventType: h.eventType || h.newStatus || 'Event',
      newStatus: h.newValue || h.newStatus || h.eventType,
      oldStatus: h.oldValue || h.oldStatus,
      description: h.description || h.reason,
      reason: h.description || h.reason,
      createdAtUtc: h.createdAtUtc || h.createdAt,
      createdAt: h.createdAtUtc || h.createdAt,
    }));
  }

  async getAttachments(ticketId: string): Promise<TicketAttachment[]> {
    return await firstValueFrom(
      this.http.get<TicketAttachment[]>(`${this.apiBaseUrl}/tickets/${ticketId}/attachments`)
    );
  }

  async uploadAttachment(ticketId: string, file: File): Promise<TicketAttachment> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return await firstValueFrom(
      this.http.post<TicketAttachment>(
        `${this.apiBaseUrl}/tickets/${ticketId}/attachments`,
        formData
      )
    );
  }

  async submitReopenRequest(ticketId: string, reason: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${this.apiBaseUrl}/tickets/${ticketId}/reopen-requests`,
        { reason }
      )
    );
  }

  async reopenTicket(ticketId: string, reason?: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/reopen`, {
        reason: reason ?? 'Reopened by administrator',
      })
    );
  }

  async rejectReopenRequest(ticketId: string, reason: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/reopen-requests/reject`, {
        reason,
      })
    );
  }

  async requestCentralSupport(ticketId: string, reason: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${this.apiBaseUrl}/tickets/${ticketId}/request-support`, {
        reason,
      })
    );
  }
}
