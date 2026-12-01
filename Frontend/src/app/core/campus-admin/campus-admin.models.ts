import { TicketPriority, TicketStatus } from '../tickets/ticket.models';

export interface CampusAdminDashboardData {
  campusId: string;
  campusName: string;
  totalTickets: number;
  ticketsByStatus: Record<string, number>;
  ticketsByPriority: Record<string, number>;
  slaWarningsCount: number;
  slaBreachesCount: number;
  activeTechniciansCount: number;
  averageResolutionHours?: number | null;
}

export interface AdminTicketItem {
  id: string;
  ticketNumber: string;
  title: string;
  priority: TicketPriority;
  status: TicketStatus;
  campusId: string;
  campusName: string;
  buildingId: string;
  buildingName: string;
  room?: string | null;
  categoryId: string;
  categoryName: string;
  reporterId: string;
  duplicateOfTicketId?: string | null;
  createdAtUtc: string;
  hasPendingReopenRequest?: boolean;
  reopenReason?: string | null;
  hasPendingSupportRequest?: boolean;
  supportRequestReason?: string | null;
}

export interface PaginatedAdminTickets {
  items: AdminTicketItem[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPrevPage: boolean;
}

export interface PossibleDuplicateItem {
  ticketId: string;
  ticketNumber: string;
  title: string;
  description: string;
  status: TicketStatus;
  priority: TicketPriority;
  campusId: string;
  campusName: string;
  buildingId: string;
  buildingName: string;
  room?: string | null;
  categoryId: string;
  categoryName: string;
  createdAtUtc: string;
  matchReason: string;
}

export interface RecommendedTechnicianItem {
  technicianProfileId: string;
  userId: string;
  fullName: string;
  email: string;
  employeeIdentifier?: string | null;
  activeTicketCount: number;
  matchedSkillCount: number;
  requiredSkillCount: number;
  matchedSkillNames: string[];
  isCampusAuthorized: boolean;
  recommendationScore: number;
  isCurrentlyAssigned?: boolean;
}

export interface BuildingManageItem {
  id: string;
  campusId: string;
  name: string;
  code: string;
  description?: string;
  location?: string;
  totalFloors?: number;
  isActive?: boolean;
}

export interface CreateBuildingForm {
  name: string;
  code: string;
  totalFloors?: number;
}
