export interface AuditEventItem {
  id: string;
  actorUserId: string | null;
  eventType: string;
  resourceType: string | null;
  resourceId: string | null;
  details: string | null;
  ipAddress: string | null;
  occurredAtUtc: string;
}

export interface SystemAdminDashboardData {
  totalUsers: number;
  activeUsers: number;
  suspendedUsers: number;
  outboxQueueLength: number;
  outboxFailedCount: number;
  recentAuditEvents: AuditEventItem[];
}

export interface UserCampusAccessItem {
  id: string;
  userId: string;
  campusId: string;
  accessType: number | string;
  isActive: boolean;
  grantedByUserId?: string;
  grantedAtUtc?: string;
  revokedAtUtc?: string | null;
  campusName?: string | null;
  campusCode?: string | null;
}

export interface GrantCampusAccessRequest {
  userId: string;
  campusId: string;
  accessType: number; // 1 = CampusAdmin, 2 = Staff, 3 = Student
}
