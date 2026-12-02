import { Component, computed, inject, input, signal } from '@angular/core';
import { dueParts, dueState } from '../../shared/due-date';
import { describeError } from '../../shared/problem-details';
import { TaskForm } from './task-form';
import { TaskStore } from './task-store';
import { STATUS_LABELS, Task } from './task.model';

/** One task: date gutter, complete checkbox, expandable detail, inline edit and confirm-before-delete. */
@Component({
  selector: 'app-task-row',
  imports: [TaskForm],
  templateUrl: './task-row.html',
  styleUrl: './task-row.css',
})
export class TaskRow {
  private readonly store = inject(TaskStore);

  readonly task = input.required<Task>();
  readonly today = input.required<string>();

  protected readonly expanded = signal(false);
  protected readonly editing = signal(false);
  protected readonly confirming = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected readonly isDone = computed(() => this.task().status === 'Done');
  protected readonly statusLabel = computed(() => STATUS_LABELS[this.task().status]);
  protected readonly due = computed(() => (this.isDone() ? 'none' : dueState(this.task().dueDate, this.today())));
  protected readonly overdue = computed(() => this.due() === 'overdue');
  protected readonly date = computed(() => {
    const dueDate = this.task().dueDate;
    return dueDate ? dueParts(dueDate) : null;
  });

  protected toggleDone(event: Event): Promise<void> {
    // Keep the browser from flipping the box: [checked] changes only once the server confirms (D11).
    event.preventDefault();
    return this.run(() => this.store.setStatus(this.task(), this.isDone() ? 'Todo' : 'Done'));
  }

  protected confirmDelete(): Promise<void> {
    return this.run(() => this.store.remove(this.task().id));
  }

  /** Runs a store call and shows any failure on the row. */
  private async run(action: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
    } catch (error) {
      this.error.set(describeError(error));
    } finally {
      this.busy.set(false);
      this.confirming.set(false);
    }
  }
}
