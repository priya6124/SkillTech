import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';
import { Observable, catchError, map, of, tap, throwError } from 'rxjs';
import {
  ApiErrorInfo,
  ApiResponse,
  AuthResponse,
  LoginPortal,
  LoginRequest,
  LogoutRequest,
  ProblemDetails,
  RefreshTokenRequest,
  RegisterAccountType,
  RegisterRequest,
  TrainerRegistrationResponse,
  UserSummary,
} from './auth.models';

const STORAGE_KEY = 'skilltech.auth.session';
const API_BASE = '/api/v1/auth';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly sessionSignal = signal<AuthResponse | null>(this.loadSession());

  readonly session = this.sessionSignal.asReadonly();
  readonly currentUser = computed<UserSummary | null>(() => this.sessionSignal()?.user ?? null);
  readonly isAuthenticated = computed<boolean>(() => {
    const s = this.sessionSignal();
    return Boolean(s?.accessToken);
  });

  constructor(private readonly http: HttpClient) {}

  get accessToken(): string | null {
    return this.sessionSignal()?.accessToken ?? null;
  }

  get refreshToken(): string | null {
    return this.sessionSignal()?.refreshToken ?? null;
  }

  getDashboardRoute(user: UserSummary | null = this.currentUser()): string {
    const roles = user?.roles ?? [];
    if (roles.includes('Admin') || roles.includes('Support')) {
      return '/dashboard/admin';
    }
    if (roles.includes('Trainer')) {
      return '/dashboard/trainer';
    }
    return '/dashboard/student';
  }

  getPrimaryRoleLabel(user: UserSummary | null = this.currentUser()): string {
    const roles = user?.roles ?? [];
    if (roles.includes('Admin')) {
      return 'Admin';
    }
    if (roles.includes('Support')) {
      return 'Support';
    }
    if (roles.includes('Trainer')) {
      return 'Trainer';
    }
    return 'Student';
  }

  login(request: LoginRequest, portal: LoginPortal = 'student'): Observable<AuthResponse> {
    const endpoint =
      portal === 'student'
        ? `${API_BASE}/student/login`
        : portal === 'trainer'
          ? `${API_BASE}/trainer/login`
          : `${API_BASE}/login`;

    return this.http.post<ApiResponse<AuthResponse>>(endpoint, request).pipe(
      map((res) => res.data),
      tap((auth) => this.saveSession(auth))
    );
  }

  registerStudent(request: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<ApiResponse<AuthResponse>>(`${API_BASE}/student/register`, request).pipe(
      map((res) => res.data),
      tap((auth) => this.saveSession(auth))
    );
  }

  registerTrainer(request: RegisterRequest): Observable<TrainerRegistrationResponse> {
    return this.http
      .post<ApiResponse<TrainerRegistrationResponse>>(`${API_BASE}/trainer/register`, request)
      .pipe(map((res) => res.data));
  }

  register(
    request: RegisterRequest,
    accountType: RegisterAccountType
  ): Observable<AuthResponse | TrainerRegistrationResponse> {
    return accountType === 'trainer'
      ? this.registerTrainer(request)
      : this.registerStudent(request);
  }

  fetchCurrentUser(): Observable<UserSummary> {
    return this.http.get<ApiResponse<UserSummary>>(`${API_BASE}/me`).pipe(
      map((res) => res.data),
      tap((user) => {
        const current = this.sessionSignal();
        if (current) {
          this.saveSession({ ...current, user });
        }
      })
    );
  }

  refreshSession(): Observable<AuthResponse> {
    const refreshToken = this.refreshToken;
    if (!refreshToken) {
      return throwError(() => new Error('No refresh token available.'));
    }

    const payload: RefreshTokenRequest = { refreshToken };
    return this.http.post<ApiResponse<AuthResponse>>(`${API_BASE}/refresh`, payload).pipe(
      map((res) => res.data),
      tap((auth) => this.saveSession(auth)),
      catchError((err) => {
        this.clearSession();
        return throwError(() => err);
      })
    );
  }

  logout(): Observable<void> {
    const refreshToken = this.refreshToken;
    if (!refreshToken) {
      this.clearSession();
      return of(undefined);
    }

    const payload: LogoutRequest = { refreshToken };
    return this.http.post<void>(`${API_BASE}/logout`, payload).pipe(
      catchError(() => of(undefined)),
      tap(() => this.clearSession()),
      map(() => undefined)
    );
  }

  clearSession(): void {
    this.sessionSignal.set(null);
    try {
      localStorage.removeItem(STORAGE_KEY);
    } catch {
      // Ignore storage access errors in restricted browsing contexts.
    }
  }

  static extractError(error: unknown): ApiErrorInfo {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) {
        return {
          title: 'Cannot Reach Server',
          message:
            'Unable to connect to the SkillTech backend API. Please ensure SkillTech.Server is running and try again.',
          validationMessages: [],
          status: 0,
        };
      }

      const body = error.error as ProblemDetails | string | null;
      if (body && typeof body === 'object') {
        const validationMessages: string[] = [];
        if (body.errors && typeof body.errors === 'object') {
          for (const messages of Object.values(body.errors)) {
            if (Array.isArray(messages)) {
              for (const msg of messages) {
                if (msg && !validationMessages.includes(msg)) {
                  validationMessages.push(msg);
                }
              }
            }
          }
        }

        const defaultMsg =
          error.status === 401
            ? 'Invalid email or password.'
            : error.status === 403
              ? 'You do not have permission to access this portal.'
              : error.status === 409
                ? 'An account with these details already exists.'
                : 'The request could not be completed. Please review your details and try again.';

        return {
          title: body.title || 'Request Failed',
          message: body.detail || (validationMessages.length ? 'Please fix the following issues:' : defaultMsg),
          code: body.code,
          traceId: body.traceId,
          validationMessages,
          status: error.status,
        };
      }

      return {
        title: 'Request Failed',
        message: typeof body === 'string' && body.trim() ? body : error.message || 'An unexpected error occurred.',
        validationMessages: [],
        status: error.status,
      };
    }

    return {
      title: 'Unexpected Error',
      message: error instanceof Error ? error.message : 'Something went wrong. Please try again.',
      validationMessages: [],
    };
  }

  private saveSession(auth: AuthResponse): void {
    this.sessionSignal.set(auth);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(auth));
    } catch {
      // Ignore storage access errors in restricted browsing contexts.
    }
  }

  private loadSession(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) {
        return null;
      }
      const parsed = JSON.parse(raw) as Partial<AuthResponse>;
      if (!parsed.accessToken || !parsed.refreshToken || !parsed.user) {
        return null;
      }
      return parsed as AuthResponse;
    } catch {
      return null;
    }
  }
}
