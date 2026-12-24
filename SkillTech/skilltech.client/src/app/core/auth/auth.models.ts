export type LoginPortal = 'student' | 'trainer' | 'all';
export type RegisterAccountType = 'student' | 'trainer';
export type TrainerApprovalStatus = 'None' | 'Pending' | 'Approved' | 'Rejected';

export interface ApiResponse<T> {
  data: T;
  traceId: string;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

export interface UserSummary {
  id: string;
  email: string;
  displayName: string;
  phoneNumber: string | null;
  timeZoneId: string;
  isActive: boolean;
  emailConfirmed: boolean;
  roles: string[];
  createdAtUtc: string;
  trainerApprovalStatus: TrainerApprovalStatus;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: UserSummary;
}

export interface TrainerRegistrationResponse {
  user: UserSummary;
  message: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  displayName: string;
  phoneNumber?: string | null;
  timeZoneId?: string | null;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface LogoutRequest {
  refreshToken: string;
}

export interface ApiErrorInfo {
  title: string;
  message: string;
  code?: string;
  traceId?: string;
  validationMessages: string[];
  status?: number;
}
