import { Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { FormField, form, maxLength, required, submit, validate } from '@angular/forms/signals';
import { todayIso } from '../../shared/due-date';
import { describeError, fieldErrors } from '../../shared/problem-details';
import { TaskStore } from './task-store';
import { DESCRIPTION_MAX_LENGTH, STATUS_LABELS, TASK_STATUSES, TITLE_MAX_LENGTH, Task, TaskDraft, TaskStatus } from './task.model';

interface TaskFormModel {
  title: string;
  description: string;
  status: TaskStatus;
  /** yyyy-MM-dd or '' (Signal Forms models avoid null). */
  dueDate: string;
}

const blank = (): TaskFormModel => ({ title: '', description: '', status: 'Todo', dueDate: '' });

const fromTask = (task: Task | null): TaskFormModel =>
  task
    ? { title: task.title, description: task.description ?? '', status: task.status, dueDate: task.dueDate ?? '' }
    : blank();

/** Create (no task) or edit (with task). Mirrors the API's rules so normal use never hits a 400. */
@Component({
  selector: 'app-task-form',
  imports: [FormField],
  templateUrl: './task-form.html',
  styleUrl: './task-form.css',
})
export class TaskForm {
  private readonly store = inject(TaskStore);

  readonly task = input<Task | null>(null);
  readonly done = output<Task>();
  readonly cancelled = output<void>();

  protected readonly statuses = TASK_STATUSES;
  protected readonly labels = STATUS_LABELS;
  protected readonly editing = computed(() => this.task() !== null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly serverErrors = signal<Record<string, string>>({});

  protected readonly model = linkedSignal(() => fromTask(this.task()));
  protected readonly form = form(this.model, (path) => {
    required(path.title, { message: 'Give the task a title.' });
    validate(path.title, ({ value }) =>
      value().trim().length > TITLE_MAX_LENGTH ? { kind: 'maxLength', message: `Use at most ${TITLE_MAX_LENGTH} characters.` } : undefined,
    );
    maxLength(path.description, DESCRIPTION_MAX_LENGTH, { message: `Use at most ${DESCRIPTION_MAX_LENGTH} characters.` });
    // Past dates are only refused when they are new: an overdue task stays editable (D8).
    validate(path.dueDate, ({ value }) =>
      value() && value() !== (this.task()?.dueDate ?? '') && value() < todayIso()
        ? { kind: 'pastDate', message: 'Pick today or a later date.' }
        : undefined,
    );
  });

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.form, async () => {
      this.busy.set(true);
      this.error.set('');
      this.serverErrors.set({});
      try {
        const task = this.task();
        const draft = toDraft(this.model());
        const saved = task ? await this.store.update(task.id, draft) : await this.store.create(draft);
        if (!task) {
          this.model.set(blank());
          this.form().reset();
        }
        this.done.emit(saved);
      } catch (error) {
        const fields = fieldErrors(error);
        this.serverErrors.set(fields);
        if (Object.keys(fields).length === 0) {
          this.error.set(describeError(error));
        }
      } finally {
        this.busy.set(false);
      }
    });
  }
}

function toDraft(model: TaskFormModel): TaskDraft {
  return {
    title: model.title.trim(),
    description: model.description.trim() || null,
    status: model.status,
    dueDate: model.dueDate || null,
  };
}
