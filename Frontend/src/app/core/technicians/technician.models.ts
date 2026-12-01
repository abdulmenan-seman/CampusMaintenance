import { TicketPriority, TicketStatus } from '../tickets/ticket.models';

export type AssignmentStatus =
  | 'Active'
  | 'CompletionSubmitted'
  | 'ReturnedForRework'
  | 'Verified'
  | 'Reassigned';

export type CompletionVerificationStatus =
  | 'Pending'
  | 'Verified'
  | 'ReturnedForRework';

export interface TechnicianAssignmentSummary {
  assignmentId: string;
  ticketId: string;
  ticketNumber: string;
  title: string;
  priority: TicketPriority;
  ticketStatus: TicketStatus;
  assignmentStatus: AssignmentStatus;
  campusName: string;
  buildingName: string;
  room: string;
  assignedAtUtc: string;
}

export interface TechnicianDashboardData {
  activeAssignmentsCount: number;
  criticalCount: number;
  highCount: number;
  inProgressCount: number;
  onHoldCount: number;
  pendingVerificationCount: number;
  activeAssignments: TechnicianAssignmentSummary[];
}

export interface WorkLogItem {
  id: string;
  ticketId: string;
  technicianProfileId: string;
  technicianName: string;
  description: string;
  timeSpentMinutes?: number | null;
  createdAtUtc: string;
}

export interface CreateWorkLogRequest {
  description: string;
  timeSpentMinutes?: number;
}

export interface HoldTicketRequest {
  reason: string;
}

export interface TicketCompletionItem {
  id: string;
  ticketId: string;
  technicianProfileId: string;
  technicianName: string;
  completionNotes?: string | null;
  submittedAtUtc: string;
  verificationStatus: CompletionVerificationStatus;
  verifiedByUserId?: string | null;
  verifiedByName?: string | null;
  verifiedAtUtc?: string | null;
  verificationNotes?: string | null;
  evidenceAttachmentIds: string[];
}

export interface SubmitCompletionRequest {
  completionNotes?: string;
  attachmentIds?: string[];
}

export interface TechnicianCampusAuth {
  id?: string;
  campusId: string;
  campusName?: string;
  authorizationStatus?: string;
  authorizedAtUtc?: string;
  revokedAtUtc?: string | null;
  isPrimary?: boolean;
}

export interface TechnicianDetails {
  id: string;
  userId: string;
  employeeIdentifier?: string | null;
  description?: string | null;
  isActive: boolean;
  skillIds: string[];
  campusAuthorizations: TechnicianCampusAuth[];
  createdAt: string;
}

export interface TechnicianListItem {
  id: string;
  userId: string;
  employeeIdentifier?: string | null;
  isActive: boolean;
  fullName?: string | null;
  email?: string | null;
  skillIds?: string[];
  authorizedCampusIds?: string[];
  activeTicketCount: number;
}

export interface PaginatedTechnicians {
  items: TechnicianListItem[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}
