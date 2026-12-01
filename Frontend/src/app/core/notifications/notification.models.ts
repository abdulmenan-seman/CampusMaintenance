export interface NotificationItem {
  id: string;
  userId?: string;
  ticketId?: string | null;
  type: string;
  title: string;
  message: string;
  targetUrl?: string | null;
  isRead: boolean;
  readAtUtc?: string | null;
  createdAtUtc: string;
}

export interface PaginatedNotifications {
  items: NotificationItem[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPrevPage: boolean;
}

export interface NotificationPreferenceItem {
  channel: 'InApp' | 'Email';
  type: string;
  isEnabled: boolean;
}

export interface UpdatePreferencesRequest {
  preferences: NotificationPreferenceItem[];
}
