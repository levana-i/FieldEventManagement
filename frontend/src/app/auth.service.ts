import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { environment } from '../environments/environment';
import { LoginResponse } from './models';

const STORAGE_KEY = 'session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private expiryTimer: ReturnType<typeof setTimeout> | null = null;

  private session = signal<LoginResponse | null>(this.load());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  constructor() {
    this.scheduleExpiry();
  }

  token(): string | null {
    return this.session()?.accessToken ?? null;
  }

  login(username: string, password: string) {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/api/auth/login`, { username, password }).pipe(
      tap((response) => {
        sessionStorage.setItem(STORAGE_KEY, JSON.stringify(response));
        this.session.set(response);
        this.scheduleExpiry();
      }),
    );
  }

  logout() {
    if (this.expiryTimer) clearTimeout(this.expiryTimer);
    this.expiryTimer = null;
    sessionStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    this.router.navigateByUrl('/login');
  }

  /** Home page for the current role. */
  homeUrl(): string {
    return this.user()?.role === 'Dispatcher' ? '/dispatcher' : '/technician';
  }

  private load(): LoginResponse | null {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    try {
      const session = JSON.parse(raw) as LoginResponse;
      if (new Date(session.expiresAt).getTime() > Date.now()) return session;
    } catch {
      // fall through: unreadable session
    }
    sessionStorage.removeItem(STORAGE_KEY);
    return null;
  }

  private scheduleExpiry() {
    if (this.expiryTimer) clearTimeout(this.expiryTimer);
    const session = this.session();
    if (!session) return;
    this.expiryTimer = setTimeout(() => this.logout(), Math.max(0, new Date(session.expiresAt).getTime() - Date.now()));
  }
}
