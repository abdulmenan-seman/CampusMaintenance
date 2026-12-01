import { TicketListItem, TicketPriority } from '../tickets/ticket.models';

export interface CentralAdminDashboardData {
  totalTickets: number;
  ticketsByCampus: Record<string, number>;
  ticketsByStatus: Record<string, number>;
  ticketsByPriority: Record<string, number>;
  totalSlaBreaches: number;
  totalActiveTechnicians: number;
}

export interface SlaPolicyItem {
  id: string;
  name: string;
  priority: TicketPriority;
  categoryId?: string | null;
  campusId?: string | null;
  responseTargetHours: number;
  resolutionTargetHours: number;
  warningThresholdPercentage: number;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string | null;
  categoryName?: string | null;
  campusName?: string | null;
}

export interface CreateSlaPolicyRequest {
  name: string;
  priority: TicketPriority;
  responseTargetHours: number;
  resolutionTargetHours: number;
  warningThresholdPercentage: number;
  categoryId?: string | null;
  campusId?: string | null;
}

export interface UpdateSlaPolicyRequest {
  name: string;
  responseTargetHours: number;
  resolutionTargetHours: number;
  warningThresholdPercentage: number;
  categoryId?: string | null;
  campusId?: string | null;
}

export interface TicketReportData {
  totalCount: number;
  byStatus: Record<string, number>;
  byPriority: Record<string, number>;
  byCategory: Record<string, number>;
  items: TicketListItem[];
}

export interface SlaComplianceReportData {
  totalEvaluated: number;
  metSlaCount: number;
  breachedCount: number;
  compliancePercentage: number;
  averageResolutionHours: number | null;
}

export interface TechnicianPerformanceReportData {
  technicianId: string;
  fullName: string;
  employeeId: string;
  completedTickets: number;
  inProgressTickets: number;
  averageCompletionHours: number | null;
}

export interface CampusComparisonReportData {
  campusId: string;
  campusName: string;
  totalTickets: number;
  resolvedTickets: number;
  breachedTickets: number;
  compliancePercentage: number;
}
