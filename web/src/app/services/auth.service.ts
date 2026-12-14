import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { environment } from '../../environments/environment';
import { AuthResponse, Credentials, JwtPayload } from '../models/auth';

const TOKEN_KEY = 'auth_token';
const REFRESH_TOKEN_KEY = 'refresh_token';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);

  private base = `${environment.apiUrl}/api/auth`;

  private warningTimer: ReturnType<typeof setTimeout> | null = null;
  private logoutTimer: ReturnType<typeof setTimeout> | null = null;
  private refreshPromise: Promise<string | null> | null = null;

  private token = signal<string | null>(
    localStorage.getItem(TOKEN_KEY)
  );

  private refreshToken = signal<string | null>(
    localStorage.getItem(REFRESH_TOKEN_KEY)
  );

  user = computed(() => decodePayload(this.token()));

  isLoggedIn = computed(() => {
    const u = this.user();
    return !!u && u.exp * 1000 > Date.now();
  });

  userId = computed(() =>
    this.user() ? Number(this.user()!.sub) : null
  );

  constructor() {
    this.scheduleLogout(this.token());
  }

  getToken(): string | null {
    return this.isLoggedIn() ? this.token() : null;
  }

  hasRefreshToken(): boolean {
    return !!this.refreshToken();
  }

  async login(credentials: Credentials): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse>(
        `${this.base}/login`,
        credentials
      )
    );

    this.save(response);
  }

  async register(credentials: Credentials): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse>(
        `${this.base}/register`,
        credentials
      )
    );

    this.save(response);
  }

  async refresh(): Promise<string | null> {
    const currentRefresh = this.refreshToken();
    if (!currentRefresh) return null;

    if (!this.refreshPromise) {
      this.refreshPromise = (async () => {
        try {
          const response = await firstValueFrom(
            this.http.post<AuthResponse>(`${this.base}/refresh`, {
              refreshToken: currentRefresh
            })
          );

          this.save(response);
          return response.token;
        } catch {
          this.logout();
          return null;
        } finally {
          this.refreshPromise = null;
        }
      })();
    }

    return this.refreshPromise;
  }

  logout(): void {
    this.clearTimers();

    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(REFRESH_TOKEN_KEY);
    this.token.set(null);
    this.refreshToken.set(null);
    this.router.navigate(['/']);
  }

  private save(response: AuthResponse): void {
    this.clearTimers();

    localStorage.setItem(TOKEN_KEY, response.token);
    localStorage.setItem(REFRESH_TOKEN_KEY, response.refreshToken);
    this.token.set(response.token);
    this.refreshToken.set(response.refreshToken);

    this.scheduleLogout(response.token);
  }

  private scheduleLogout(token: string | null): void {
    if (!token) return;

    const payload = decodePayload(token);

    if (!payload) return;

    const expiresAt = payload.exp * 1000;
    const now = Date.now();

    if (expiresAt <= now) {
      return;
    }

    const warningDelay = expiresAt - now - 60_000;
    const logoutDelay = expiresAt - now;

    this.warningTimer = setTimeout(() => {
      if (this.token() !== token) return;

      window.alert(
        'Ваша сессия скоро завершится. Через 1 минуту произойдёт автоматический выход.'
      );
    }, Math.max(0, warningDelay));

    this.logoutTimer = setTimeout(() => {
      if (this.token() !== token) return;

      if (!this.hasRefreshToken()) {
        this.logout();
      }
    }, logoutDelay);
  }

  private clearTimers(): void {
    if (this.warningTimer !== null) {
      clearTimeout(this.warningTimer);
      this.warningTimer = null;
    }

    if (this.logoutTimer !== null) {
      clearTimeout(this.logoutTimer);
      this.logoutTimer = null;
    }
  }
}

function decodePayload(token: string | null): JwtPayload | null {
  if (!token) return null;

  try {
    const part = token.split('.')[1]
      .replace(/-/g, '+')
      .replace(/_/g, '/');

    const padded = part.padEnd(
      part.length + (4 - part.length % 4) % 4,
      '='
    );

    return JSON.parse(atob(padded)) as JwtPayload;
  } catch {
    return null;
  }
}
