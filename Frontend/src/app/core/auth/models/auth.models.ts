export const APP_ROLES = [
  'SystemAdmin',
  'CentralAdmin',
  'CampusAdmin',
  'Technician',
  'Staff',
  'Student',
] as const;

export type AppRole = (typeof APP_ROLES)[number];

export interface AuthUser {
  userId: string;
  email: string;
  roles: AppRole[];
  accessTokenExpiry: string | null;
  mustChangePassword?: boolean;
}

export interface LoginRequest {
  email?: string;
  universityId?: string;
  password: string;
}

export interface CsrfTokenResponse {
  requestToken: string;
}

export interface ApiProblem {
  title?: string;
  detail?: string;
  status?: number;
}
