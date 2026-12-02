import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { dueParts, dueState } from '../../shared/due-date';
import { otherErrors } from '../../shared/problem-details';
import { DraftStore } from './draft-store';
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
export class TaskRow implements OnInit {
  private readonly store = inject(TaskStore);
  private readonly drafts = inject(DraftStore);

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

  ngOnInit(): void {
    // Reopen the edit form if this task was being saved as the session ended (report B1).
    if (this.drafts.get(this.task().id)) this.editing.set(true);
  }

  protected async toggleDone(event: Event): Promise<void> {
    const ok = await this.run(() => this.store.setStatus(this.task(), this.isDone() ? 'Todo' : 'Done'));
    if (!ok) {
      // The browser already flipped the box; [checked] won't rewrite an unchanged value.
      (event.target as HTMLInputElement).checked = this.isDone();
    }
  }

  protected async confirmDelete(): Promise<void> {
    await this.run(() => this.store.remove(this.task().id));
  }

  /** Runs a store call, showing any failure on the row. Returns whether it succeeded. */
  private async run(action: () => Promise<unknown>): Promise<boolean> {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
      return true;
    } catch (error) {
      // The row has no fields, so every field message (e.g. a 409 on updatedAt) is shown.
      this.error.set(otherErrors(error, []));
      return false;
    } finally {
      this.busy.set(false);
      this.confirming.set(false);
    }
  }
}
