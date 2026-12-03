import { HttpErrorResponse } from '@angular/common/http';
import { Service, computed, inject, signal } from '@angular/core';
import { TaskApi } from './task-api';
import { Task, TaskDraft, TaskStatus } from './task.model';

export type StatusFilter = TaskStatus | 'All';

/**
 * The signed-in user's tasks as signals, plus the status filter (D11).
 * The list only changes after the server confirms, so the UI never shows
 * a state the backend rejected.
 */
@Service()
export class TaskStore {
  private readonly api = inject(TaskApi);
  private readonly items = signal<Task[]>([]);

  readonly tasks = this.items.asReadonly();
  readonly loading = signal(false);
  readonly filter = signal<StatusFilter>('All');
  /** Something the user should know that no form can show, e.g. a task deleted elsewhere. */
  readonly notice = signal('');

  readonly visible = computed(() => {
    const filter = this.filter();
    return filter === 'All' ? this.items() : this.items().filter((t) => t.status === filter);
  });

  readonly counts = computed(() => {
    const counts: Record<StatusFilter, number> = { All: 0, Todo: 0, InProgress: 0, Done: 0 };
    for (const task of this.items()) {
      counts.All++;
      counts[task.status]++;
    }
    return counts;
  });

  /** The open task with the earliest due date: "what do I need to do next?" */
  readonly nextUp = computed(
    () =>
      this.items()
        .filter((t) => t.status !== 'Done' && t.dueDate !== null)
        .sort((a, b) => a.dueDate!.localeCompare(b.dueDate!))[0] ?? null,
  );

  async load(): Promise<void> {
    // Never leave a previous session's tasks on screen while loading.
    this.items.set([]);
    this.loading.set(true);
    try {
      this.items.set(await this.api.list());
    } finally {
      this.loading.set(false);
    }
  }

  async create(draft: TaskDraft): Promise<Task> {
    const created = await this.api.create(draft);
    this.items.update((items) => sortLikeServer([...items, created]));
    return created;
  }

  /**
   * Sends the updatedAt of the copy on screen; the server refuses (409) if the
   * task changed since. Then the latest copy replaces it and the error is rethrown.
   */
  async update(id: string, draft: TaskDraft): Promise<Task> {
    const onScreen = this.items().find((t) => t.id === id);
    try {
      const updated = await this.api.update(id, { ...draft, updatedAt: onScreen?.updatedAt });
      this.replace(updated);
      return updated;
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 409) {
        await this.api.get(id).then((latest) => this.replace(latest), () => undefined);
      } else if (error instanceof HttpErrorResponse && error.status === 404 && onScreen) {
        // Deleted in another tab: its row (and any open form) goes, so the page says why.
        this.drop(id);
        this.notice.set(`"${onScreen.title}" was deleted somewhere else.`);
      }
      throw error;
    }
  }

  setStatus(task: Task, status: TaskStatus): Promise<Task> {
    return this.update(task.id, { title: task.title, description: task.description, status, dueDate: task.dueDate });
  }

  private replace(task: Task): void {
    this.items.update((items) => sortLikeServer(items.map((t) => (t.id === task.id ? task : t))));
  }

  /** A 404 means it is already gone (another tab, or a repeated click), which is the goal. */
  async remove(id: string): Promise<void> {
    try {
      await this.api.remove(id);
    } catch (error) {
      if (!(error instanceof HttpErrorResponse && error.status === 404)) throw error;
    }
    this.drop(id);
  }

  private drop(id: string): void {
    this.items.update((items) => items.filter((t) => t.id !== id));
  }
}

/** The API's order: due date ascending with undated tasks last, then creation time. */
function sortLikeServer(tasks: Task[]): Task[] {
  return tasks.sort(
    (a, b) =>
      (a.dueDate ?? '\uffff').localeCompare(b.dueDate ?? '\uffff') || a.createdAt.localeCompare(b.createdAt),
  );
}
