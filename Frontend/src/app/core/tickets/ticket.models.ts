export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export type TicketStatus =
  | 'Submitted'
  | 'Approved'
  | 'Assigned'
  | 'InProgress'
  | 'OnHold'
  | 'Resolved'
  | 'Rejected'
  | 'Closed';

export interface TicketListItem {
  id: string;
  ticketNumber: string;
  title: string;
  priority: TicketPriority;
  status: TicketStatus;
  campusId: string;
  campusName?: string;
  campusCode?: string;
  createdAt: string;
  hasPendingSupportRequest?: boolean;
  supportRequestReason?: string | null;
}

export interface TicketDetails {
  id: string;
  ticketNumber: string;
  title: string;
  description: string;
  reporterId: string;
  campusId: string;
  campusName?: string;
  campusCode?: string;
  buildingId: string;
  buildingName?: string;
  buildingCode?: string;
  room?: string | null;
  categoryId: string;
  categoryName?: string;
  priority: TicketPriority;
  status: TicketStatus;
  duplicateOfTicketId?: string | null;
  resolvedAtUtc?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  hasPendingReopenRequest?: boolean;
  reopenReason?: string | null;
  hasPendingSupportRequest?: boolean;
  supportRequestReason?: string | null;
}

export interface CreateTicketRequest {
  title: string;
  description: string;
  campusId: string;
  buildingId: string;
  room?: string;
  categoryId: string;
  priority?: TicketPriority;
}

export interface UpdateTicketRequest {
  title: string;
  description: string;
  campusId: string;
  buildingId: string;
  room?: string;
  categoryId: string;
}

export interface CampusItem {
  id: string;
  name: string;
  code: string;
  address?: string;
  description?: string;
  timeZoneId?: string;
  isActive?: boolean;
}

export interface BuildingItem {
  id: string;
  campusId: string;
  name: string;
  code: string;
  totalFloors?: number;
  isActive?: boolean;
}

export interface CategoryItem {
  id: string;
  name: string;
  description?: string;
  defaultPriority?: TicketPriority;
  isActive?: boolean;
}

export interface TicketComment {
  id: string;
  ticketId: string;
  authorId: string;
  authorName?: string;
  isInternal: boolean;
  content: string;
  createdAt: string;
}

export interface TicketHistoryItem {
  id: string;
  ticketId: string;
  actorUserId?: string;
  eventType: string;
  oldValue?: string | null;
  newValue?: string | null;
  description?: string | null;
  createdAtUtc: string;
  // Fallbacks for compatibility
  oldStatus?: string | null;
  newStatus?: string;
  changedByUserId?: string;
  changedByName?: string;
  reason?: string | null;
  createdAt?: string;
}

export interface TicketAttachment {
  id: string;
  ticketId: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  uploadedAt: string;
}

export interface PaginatedTickets {
  items: TicketListItem[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPrevPage: boolean;
}

export interface ReporterDashboardData {
  totalSubmitted: number;
  awaitingReview: number;
  inProgress: number;
  resolved: number;
  rejected: number;
  unreadNotificationCount: number;
  recentTickets: TicketListItem[];
}

export interface CreateReopenRequest {
  reason: string;
}
