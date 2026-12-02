import { HttpClient } from '@angular/common/http';
import { Service, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AppConfig } from './app-config';

interface Session {
  token: string;
  expiresAt: string;
  email: string;
}

interface TokenResponse {
  token: string;
  expiresAt: string;
}

export const SESSION_STORAGE_KEY = 'tasktracker.session';

/**
 * Holds the signed-in user's JWT. Kept in localStorage so a reload keeps the
 * session (trade-off: readable by injected scripts; see README and D14).
 */
@Service()
export class AuthStore {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfig);
  private readonly session = signal<Session | null>(readSavedSession());

  readonly email = computed(() => this.session()?.email ?? null);
  readonly expiresAt = computed(() => this.session()?.expiresAt ?? null);

  isAuthenticated(): boolean {
    return this.token() !== null;
  }

  /** The JWT, or null when signed out or expired. */
  token(): string | null {
    const session = this.session();
    return session && !isExpired(session) ? session.token : null;
  }

  async login(email: string, password: string): Promise<void> {
    const trimmed = email.trim();
    const response = await firstValueFrom(
      this.http.post<TokenResponse>(this.config.apiUrl('/api/auth/login'), { email: trimmed, password }),
    );
    this.save({ ...response, email: trimmed.toLowerCase() });
  }

  /** Creates the account, then signs in with the same credentials (D15). */
  async register(email: string, password: string): Promise<void> {
    await firstValueFrom(this.http.post(this.config.apiUrl('/api/auth/register'), { email, password }));
    await this.login(email, password);
  }

  logout(): void {
    localStorage.removeItem(SESSION_STORAGE_KEY);
    this.session.set(null);
  }

  private save(session: Session): void {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    this.session.set(session);
  }
}

function isExpired(session: Session): boolean {
  return !(Date.parse(session.expiresAt) > Date.now());
}

function readSavedSession(): Session | null {
  try {
    const saved = JSON.parse(localStorage.getItem(SESSION_STORAGE_KEY) ?? 'null') as Session | null;
    return saved?.token && saved.expiresAt && !isExpired(saved) ? saved : null;
  } catch {
    return null;
  }
}
