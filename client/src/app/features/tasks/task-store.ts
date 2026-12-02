import { Service, computed, inject, signal } from '@angular/core';
import { TaskApi } from './task-api';
import { Task, TaskDraft, TaskStatus } from './task.model';

export type StatusFilter = TaskStatus | 'All';

/** The signed-in user's tasks as signals, plus the status filter (D11). */
@Service()
export class TaskStore {
  private readonly api = inject(TaskApi);
  private readonly items = signal<Task[]>([]);

  readonly tasks = this.items.asReadonly();
  readonly loading = signal(false);
  readonly filter = signal<StatusFilter>('All');
  readonly visible = computed<Task[]>(() => []);
  readonly counts = computed<Record<StatusFilter, number>>(() => ({ All: 0, Todo: 0, InProgress: 0, Done: 0 }));
  readonly nextUp = computed<Task | null>(() => null);

  async load(): Promise<void> {
    throw new Error('not implemented');
  }

  async create(draft: TaskDraft): Promise<Task> {
    throw new Error('not implemented');
  }

  async update(id: string, draft: TaskDraft): Promise<Task> {
    throw new Error('not implemented');
  }

  async setStatus(task: Task, status: TaskStatus): Promise<Task> {
    throw new Error('not implemented');
  }

  async remove(id: string): Promise<void> {
    throw new Error('not implemented');
  }
}
