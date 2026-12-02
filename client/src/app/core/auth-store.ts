import { HttpClient } from '@angular/common/http';
import { Service, computed, inject, signal } from '@angular/core';
import { AppConfig } from './app-config';

interface Session {
  token: string;
  expiresAt: string;
  email: string;
}

export const SESSION_STORAGE_KEY = 'tasktracker.session';

/**
 * Holds the signed-in user's JWT. Stored in localStorage so a reload keeps
 * the session (trade-off: readable by injected scripts; see README, D14).
 */
@Service()
export class AuthStore {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfig);
  private readonly session = signal<Session | null>(null);

  readonly email = computed(() => this.session()?.email ?? null);

  isAuthenticated(): boolean {
    throw new Error('not implemented');
  }

  token(): string | null {
    throw new Error('not implemented');
  }

  async login(email: string, password: string): Promise<void> {
    throw new Error('not implemented');
  }

  async register(email: string, password: string): Promise<void> {
    throw new Error('not implemented');
  }

  logout(): void {
    throw new Error('not implemented');
  }
}
