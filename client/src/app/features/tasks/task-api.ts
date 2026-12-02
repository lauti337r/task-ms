import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AppConfig } from '../../core/app-config';
import { Task, TaskDraft } from './task.model';

/** Thin HTTP client for /api/tasks. Promises keep call sites simple with signals. */
@Service()
export class TaskApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfig);

  list(): Promise<Task[]> {
    return firstValueFrom(this.http.get<Task[]>(this.url()));
  }

  get(id: string): Promise<Task> {
    return firstValueFrom(this.http.get<Task>(this.url(id)));
  }

  create(draft: TaskDraft): Promise<Task> {
    return firstValueFrom(this.http.post<Task>(this.url(), draft));
  }

  update(id: string, draft: TaskDraft): Promise<Task> {
    return firstValueFrom(this.http.put<Task>(this.url(id), draft));
  }

  async remove(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(this.url(id)));
  }

  private url(id?: string): string {
    return this.config.apiUrl(id ? `/api/tasks/${encodeURIComponent(id)}` : '/api/tasks');
  }
}
