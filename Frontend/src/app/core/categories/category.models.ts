import { TicketPriority } from '../tickets/ticket.models';

export interface CategoryListItem {
  id: string;
  name: string;
  defaultPriority?: TicketPriority | null;
  isActive: boolean;
}

export interface CategoryDetails {
  id: string;
  name: string;
  description?: string | null;
  defaultPriority?: TicketPriority | null;
  isActive: boolean;
  requiredSkillIds: string[];
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreateCategoryRequest {
  name: string;
  description?: string | null;
  defaultPriority?: TicketPriority | null;
}

export interface UpdateCategoryRequest {
  name: string;
  description?: string | null;
  defaultPriority?: TicketPriority | null;
}

export interface SkillListItem {
  id: string;
  name: string;
  isActive: boolean;
}

export interface SkillDetails {
  id: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreateSkillRequest {
  name: string;
  description?: string | null;
}

export interface UpdateSkillRequest {
  name: string;
  description?: string | null;
}

export interface PaginatedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
