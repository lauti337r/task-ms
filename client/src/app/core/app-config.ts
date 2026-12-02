import { HttpClient } from '@angular/common/http';
import { Service, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** Shape of /config.json, served at runtime by the web host (DECISIONS.md D19). */
export interface ClientConfig {
  apiBaseUrl: string;
}

/**
 * Runtime configuration, loaded once before the app starts, so the same
 * build works for any PUBLIC_HOST.
 */
@Service()
export class AppConfig {
  private readonly http = inject(HttpClient);
  private readonly base = signal('');

  async load(): Promise<void> {
    const config = await firstValueFrom(this.http.get<ClientConfig>('/config.json'));
    this.base.set((config.apiBaseUrl ?? '').replace(/\/+$/, ''));
  }

  /** Absolute URL for an API path such as "/api/tasks". */
  apiUrl(path: string): string {
    return `${this.base()}${path}`;
  }
}
