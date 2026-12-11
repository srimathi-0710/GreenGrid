import { Injectable, computed, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, UserProfileDto, UserRole } from '../models/greengrid.models';

const STORAGE_KEY = 'greengrid_auth_session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly baseUrl = `${environment.apiUrl}/auth`;
  readonly session = signal<AuthResponse | null>(this.loadSession());

  readonly isAuthenticated = computed(() => {
    const s = this.session();
    if (!s) return false;
    return new Date(s.expiresAtUtc).getTime() > Date.now();
  });

  readonly currentRole = computed<UserRole | null>(() => this.session()?.role ?? null);
  readonly currentUserName = computed(() => this.session()?.fullName ?? '');
  readonly currentUserEmail = computed(() => this.session()?.email ?? '');

  constructor(private http: HttpClient, private router: Router) {}

  register(payload: Record<string, unknown>): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/register`, payload).pipe(
      tap(res => this.saveSession(res))
    );
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/login`, { email, password }).pipe(
      tap(res => this.saveSession(res))
    );
  }

  forgotPassword(email: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/forgot-password`, { email });
  }

  resetPassword(email: string, token: string, newPassword: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/reset-password`, { email, token, newPassword });
  }

  getProfile(): Observable<UserProfileDto> {
    return this.http.get<UserProfileDto>(`${this.baseUrl}/profile`);
  }

  updateProfile(payload: Record<string, unknown>): Observable<UserProfileDto> {
    return this.http.put<UserProfileDto>(`${this.baseUrl}/profile`, payload);
  }

  logout(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    this.router.navigate(['/login']);
  }

  getDefaultRouteForRole(role?: UserRole | null): string {
    switch (role ?? this.currentRole()) {
      case 'Admin':
        return '/admin/dashboard';
      case 'OfficeStaff':
        return '/staff/dashboard';
      case 'Engineer':
        return '/engineer/dashboard';
      case 'Customer':
      default:
        return '/customer/dashboard';
    }
  }

  private saveSession(res: AuthResponse): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(res));
    this.session.set(res);
  }

  private loadSession(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as AuthResponse;
      if (new Date(parsed.expiresAtUtc).getTime() <= Date.now()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return parsed;
    } catch {
      return null;
    }
  }
}
