import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { dueParts, dueState, todayIso } from '../../shared/due-date';
import { describeError } from '../../shared/problem-details';
import { DraftStore, NEW_TASK } from './draft-store';
import { TaskForm } from './task-form';
import { TaskRow } from './task-row';
import { StatusFilter, TaskStore } from './task-store';
import { STATUS_LABELS, TASK_STATUSES } from './task.model';

@Component({
  selector: 'app-tasks-page',
  imports: [TaskForm, TaskRow],
  templateUrl: './tasks-page.html',
  styleUrl: './tasks-page.css',
})
export class TasksPage implements OnInit {
  protected readonly store = inject(TaskStore);

  protected readonly today = todayIso();
  /** Reopened when a new task was being saved as the session ended (report B1). */
  protected readonly adding = signal(inject(DraftStore).get(NEW_TASK) !== null);
  protected readonly loadError = signal('');
  protected readonly filters: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    ...TASK_STATUSES.map((status) => ({ value: status, label: STATUS_LABELS[status] })),
  ];

  /** "Overdue since Sun 29 Nov" / "Due today, Wed 2 Dec" / "Due Fri 4 Dec" / "Due Tue 29 Feb 2028" for the hero. */
  protected readonly nextUpDue = computed(() => {
    const dueDate = this.store.nextUp()?.dueDate;
    if (!dueDate) return null;
    const { weekday, day, month, year } = dueParts(dueDate, this.today);
    const state = dueState(dueDate, this.today);
    const prefix = state === 'overdue' ? 'Overdue since' : state === 'today' ? 'Due today,' : 'Due';
    const date = [weekday, day, month, year].filter(Boolean).join(' ');
    return { text: `${prefix} ${date}`, late: state === 'overdue' };
  });

  async ngOnInit(): Promise<void> {
    try {
      await this.store.load();
    } catch (error) {
      this.loadError.set(describeError(error));
    }
  }
}
