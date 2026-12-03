import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, afterNextRender, computed, inject, input, linkedSignal, output, signal, untracked, viewChild } from '@angular/core';
import { FormField, form, submit, validate } from '@angular/forms/signals';
import { todayIso } from '../../shared/due-date';
import { fieldErrors, otherErrors } from '../../shared/problem-details';
import { DraftStore, NEW_TASK } from './draft-store';
import { TaskStore } from './task-store';
import { DESCRIPTION_MAX_LENGTH, TITLE_MAX_LENGTH, Task, TaskDraft } from './task.model';

interface TaskFormModel {
  title: string;
  description: string;
  /** yyyy-MM-dd or '' (Signal Forms models avoid null). */
  dueDate: string;
}

const blank = (): TaskFormModel => ({ title: '', description: '', dueDate: '' });

const fromTask = (task: Task | null): TaskFormModel =>
  task
    ? { title: task.title, description: task.description ?? '', dueDate: task.dueDate ?? '' }
    : blank();

/** Create (no task) or edit (with task). Mirrors the API's rules so normal use never hits a 400. */
@Component({
  selector: 'app-task-form',
  imports: [FormField],
  templateUrl: './task-form.html',
  styleUrl: './task-form.css',
  host: { '(keydown.escape)': 'cancel()' },
})
export class TaskForm {
  private readonly store = inject(TaskStore);
  private readonly drafts = inject(DraftStore);

  readonly task = input<Task | null>(null);
  readonly done = output<Task>();
  readonly cancelled = output<void>();

  protected readonly editing = computed(() => this.task() !== null);
  protected readonly busy = signal(false);
  protected readonly today = todayIso();
  private readonly titleInput = viewChild.required<ElementRef<HTMLInputElement>>('titleInput');
  protected readonly error = signal('');
  protected readonly serverErrors = signal<Record<string, string>>({});

  private readonly target = computed(() => this.task()?.id ?? NEW_TASK);
  /** What the user was saving when their session ended (report B1). */
  private readonly savedDraft = computed(() => this.drafts.get<TaskFormModel>(this.target()));
  protected readonly restored = computed(() => this.savedDraft() !== null);

  // Reset only for a different task: a newer copy of the same one (after a 409) keeps the edit.
  protected readonly model = linkedSignal({
    source: this.target,
    computation: () => untracked(() => this.savedDraft() ?? fromTask(this.task())),
  });
  protected readonly descriptionMax = DESCRIPTION_MAX_LENGTH;
  protected readonly descriptionLength = computed(() => this.model().description.trim().length);

  protected readonly form = form(this.model, (path) => {
    // Custom checks rather than required()/maxLength(): required() accepts spaces (B6) and
    // maxLength() adds a native maxlength that silently cuts off pasted text (B8).
    validate(path.title, ({ value }) => {
      const length = value().trim().length;
      if (length === 0) return { kind: 'required', message: 'Give the task a title.' };
      return length > TITLE_MAX_LENGTH ? { kind: 'maxLength', message: `Use at most ${TITLE_MAX_LENGTH} characters.` } : undefined;
    });
    validate(path.description, ({ value }) =>
      value().trim().length > DESCRIPTION_MAX_LENGTH
        ? { kind: 'maxLength', message: `Use at most ${DESCRIPTION_MAX_LENGTH} characters.` }
        : undefined,
    );
    // Past dates are only refused when they are new: an overdue task stays editable (D8).
    validate(path.dueDate, ({ value }) =>
      value() && value() !== (this.task()?.dueDate ?? '') && value() < todayIso()
        ? { kind: 'pastDate', message: 'Pick today or a later date.' }
        : undefined,
    );
  });

  constructor() {
    afterNextRender(() => this.titleInput().nativeElement.focus());
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.form, async () => {
      this.busy.set(true);
      this.error.set('');
      this.serverErrors.set({});
      // Saved before sending: on a 401 the interceptor signs out before this catch runs.
      this.drafts.save(this.target(), this.model());
      try {
        const task = this.task();
        const draft = toDraft(this.model(), task);
        const saved = task ? await this.store.update(task.id, draft) : await this.store.create(draft);
        this.drafts.clear();
        if (!task) {
          this.model.set(blank());
          this.form().reset();
        }
        this.done.emit(saved);
      } catch (error) {
        // Only an expired session needs the draft kept; any other failure leaves the form open.
        if (!(error instanceof HttpErrorResponse && error.status === 401)) this.drafts.clear();
        this.serverErrors.set(fieldErrors(error));
        this.error.set(otherErrors(error, ['title', 'description', 'dueDate']));
      } finally {
        this.busy.set(false);
      }
    });
  }

  protected cancel(): void {
    this.drafts.clear();
    this.cancelled.emit();
  }
}

/** Status isn't edited here (the row's selector owns it), so an edit keeps the task's current one. */
function toDraft(model: TaskFormModel, task: Task | null): TaskDraft {
  return {
    title: model.title.trim(),
    description: model.description.trim() || null,
    status: task?.status ?? 'Todo',
    dueDate: model.dueDate || null,
  };
}
