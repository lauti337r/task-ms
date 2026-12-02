import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { AppConfig } from '../../core/app-config';
import { Task, TaskDraft } from './task.model';

/** Thin HTTP client for /api/tasks. Promises keep call sites simple with signals. */
@Service()
export class TaskApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfig);

  list(): Promise<Task[]> {
    throw new Error('not implemented');
  }

  create(draft: TaskDraft): Promise<Task> {
    throw new Error('not implemented');
  }

  update(id: string, draft: TaskDraft): Promise<Task> {
    throw new Error('not implemented');
  }

  remove(id: string): Promise<void> {
    throw new Error('not implemented');
  }
}
