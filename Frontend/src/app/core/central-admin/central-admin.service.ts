import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../auth/api-base-url.token';
import {
  CampusComparisonReportData,
  CentralAdminDashboardData,
  CreateSlaPolicyRequest,
  SlaComplianceReportData,
  SlaPolicyItem,
  TechnicianPerformanceReportData,
  TicketReportData,
  UpdateSlaPolicyRequest,
} from './central-admin.models';
import { PaginatedTickets, TicketListItem } from '../tickets/ticket.models';

@Injectable({
  providedIn: 'root',
})
export class CentralAdminService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  async getDashboard(): Promise<CentralAdminDashboardData> {
    return firstValueFrom(
      this.http.get<CentralAdminDashboardData>(`${this.apiBaseUrl}/dashboard/central-admin`, {
        withCredentials: true,
      })
    );
  }

  async getEscalatedTickets(
    priority?: string,
    escalatedOnly = false,
    supportRequestsOnly = false,
    campusId?: string
  ): Promise<TicketListItem[]> {
    let params = new HttpParams().set('pageSize', '50');
    if (priority) {
      params = params.set('priority', priority);
    }
    if (escalatedOnly) {
      params = params.set('escalatedOnly', 'true');
    }
    if (supportRequestsOnly) {
      params = params.set('supportRequestsOnly', 'true');
    }
    if (campusId) {
      params = params.set('campusId', campusId);
    }
    const response = await firstValueFrom(
      this.http.get<PaginatedTickets>(`${this.apiBaseUrl}/tickets`, {
        params,
        withCredentials: true,
      })
    );
    return response.items;
  }

  async getSlaPolicies(page = 1, pageSize = 50): Promise<SlaPolicyItem[]> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    const response = await firstValueFrom(
      this.http.get<{ items: SlaPolicyItem[]; totalCount: number }>(`${this.apiBaseUrl}/sla-policies`, {
        params,
        withCredentials: true,
      })
    );
    return response.items;
  }

  async createSlaPolicy(payload: CreateSlaPolicyRequest): Promise<SlaPolicyItem> {
    return firstValueFrom(
      this.http.post<SlaPolicyItem>(`${this.apiBaseUrl}/sla-policies`, payload, {
        withCredentials: true,
      })
    );
  }

  async updateSlaPolicy(id: string, payload: UpdateSlaPolicyRequest): Promise<SlaPolicyItem> {
    return firstValueFrom(
      this.http.put<SlaPolicyItem>(`${this.apiBaseUrl}/sla-policies/${id}`, payload, {
        withCredentials: true,
      })
    );
  }

  async deleteSlaPolicy(id: string): Promise<void> {
    return firstValueFrom(
      this.http.delete<void>(`${this.apiBaseUrl}/sla-policies/${id}`, {
        withCredentials: true,
      })
    );
  }

  async getTicketReport(query: {
    fromDate?: string;
    toDate?: string;
    campusId?: string;
    priority?: string;
    status?: string;
  }): Promise<TicketReportData> {
    let params = new HttpParams();
    if (query.fromDate) params = params.set('fromDate', query.fromDate);
    if (query.toDate) params = params.set('toDate', query.toDate);
    if (query.campusId) params = params.set('campusId', query.campusId);
    if (query.priority) params = params.set('priority', query.priority);
    if (query.status) params = params.set('status', query.status);

    return firstValueFrom(
      this.http.get<TicketReportData>(`${this.apiBaseUrl}/reports/tickets`, {
        params,
        withCredentials: true,
      })
    );
  }

  async getSlaReport(query: {
    fromDate?: string;
    toDate?: string;
    campusId?: string;
  }): Promise<SlaComplianceReportData> {
    let params = new HttpParams();
    if (query.fromDate) params = params.set('fromDate', query.fromDate);
    if (query.toDate) params = params.set('toDate', query.toDate);
    if (query.campusId) params = params.set('campusId', query.campusId);

    return firstValueFrom(
      this.http.get<SlaComplianceReportData>(`${this.apiBaseUrl}/reports/sla`, {
        params,
        withCredentials: true,
      })
    );
  }

  async getTechnicianReport(
    fromDate?: string,
    toDate?: string,
    campusId?: string
  ): Promise<TechnicianPerformanceReportData[]> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    if (campusId) params = params.set('campusId', campusId);

    return firstValueFrom(
      this.http.get<TechnicianPerformanceReportData[]>(`${this.apiBaseUrl}/reports/technicians`, {
        params,
        withCredentials: true,
      })
    );
  }

  async getCampusComparisonReport(
    fromDate?: string,
    toDate?: string
  ): Promise<CampusComparisonReportData[]> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);

    return firstValueFrom(
      this.http.get<CampusComparisonReportData[]>(`${this.apiBaseUrl}/reports/campuses`, {
        params,
        withCredentials: true,
      })
    );
  }
}
