import { AppRole } from '../../../core/auth/models/auth.models';

export type AccountStatus = 'Active' | 'Suspended' | 'Deactivated';

export interface ManagedUser {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  universityId: string;
  department: string | null;
  accountStatus: AccountStatus | number;
  createdAt: string;
  roles: AppRole[];
}

export interface PaginatedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
}

export interface CreateUserRequest {
  firstName: string;
  lastName: string;
  email: string;
  universityId: string;
  password: string;
  role: Exclude<AppRole, 'SystemAdmin'>;
  department: string | null;
}

export const ASSIGNABLE_ROLES: CreateUserRequest['role'][] = [
  'CentralAdmin',
  'CampusAdmin',
  'Technician',
  'Staff',
  'Student',
];

export const ACCOUNT_STATUSES: AccountStatus[] = [
  'Active',
  'Suspended',
  'Deactivated',
];
