import { HttpClient } from '@angular/common/http';
import { Service, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** Shape of /config.json, served at runtime by the web host (DECISIONS.md D19). */
export interface ClientConfig {
  apiBaseUrl: string;
}

@Service()
export class AppConfig {
  private readonly http = inject(HttpClient);
  private readonly base = signal('');

  async load(): Promise<void> {
    throw new Error('not implemented');
  }

  /** Absolute URL for an API path such as "/api/tasks". */
  apiUrl(path: string): string {
    throw new Error('not implemented');
  }
}
