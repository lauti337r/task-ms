import { Component, ElementRef, Injector, OnInit, afterNextRender, computed, inject, input, signal, viewChild } from '@angular/core';
import { dueParts, dueState } from '../../shared/due-date';
import { otherErrors } from '../../shared/problem-details';
import { DraftStore } from './draft-store';
import { TaskForm } from './task-form';
import { TaskStore } from './task-store';
import { STATUS_LABELS, TASK_STATUSES, Task, TaskStatus } from './task.model';

/** One task: date gutter, status selector, expandable detail, inline edit and confirm-before-delete. */
@Component({
  selector: 'app-task-row',
  imports: [TaskForm],
  templateUrl: './task-row.html',
  styleUrl: './task-row.css',
})
export class TaskRow implements OnInit {
  private readonly store = inject(TaskStore);
  private readonly drafts = inject(DraftStore);
  private readonly injector = inject(Injector);
  private readonly editButton = viewChild<ElementRef<HTMLButtonElement>>('editButton');

  readonly task = input.required<Task>();
  readonly today = input.required<string>();
  /** Set for the task just created: highlighted and scrolled into view. */
  readonly justAdded = input(false);

  protected readonly expanded = signal(false);
  protected readonly editing = signal(false);
  protected readonly confirming = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected readonly isDone = computed(() => this.task().status === 'Done');
  protected readonly statuses = TASK_STATUSES;
  protected readonly labels = STATUS_LABELS;
  protected readonly due = computed(() => (this.isDone() ? 'none' : dueState(this.task().dueDate, this.today())));
  protected readonly overdue = computed(() => this.due() === 'overdue');
  protected readonly date = computed(() => {
    const dueDate = this.task().dueDate;
    return dueDate ? dueParts(dueDate, this.today()) : null;
  });

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    afterNextRender(() => {
      if (this.justAdded()) host.scrollIntoView?.({ block: 'nearest' });
    });
  }

  ngOnInit(): void {
    // Reopen the edit form if this task was being saved as the session ended (report B1).
    if (this.drafts.get(this.task().id)) this.editing.set(true);
  }

  protected closeEdit(): void {
    this.editing.set(false);
    afterNextRender(() => this.editButton()?.nativeElement.focus(), { injector: this.injector });
  }

  protected async changeStatus(status: TaskStatus, event: Event): Promise<void> {
    // A second pick can land before the disabled state renders (report B9).
    const ok = !this.busy() && (await this.run(() => this.store.setStatus(this.task(), status)));
    if (!ok) {
      // The browser already moved the selection; [checked] won't rewrite an unchanged value.
      const group = (event.target as HTMLElement).closest('[role=radiogroup]');
      group?.querySelectorAll<HTMLInputElement>('input').forEach((input) => (input.checked = input.value === this.task().status));
    }
  }

  protected async confirmDelete(): Promise<void> {
    if (this.busy()) return;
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
