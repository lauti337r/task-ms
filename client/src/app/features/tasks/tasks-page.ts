import { Component, ElementRef, Injector, OnInit, afterNextRender, computed, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { dueParts, dueState, todayIso } from '../../shared/due-date';
import { describeError } from '../../shared/problem-details';
import { DraftStore, NEW_TASK } from './draft-store';
import { TaskForm } from './task-form';
import { TaskRow } from './task-row';
import { StatusFilter, TaskStore } from './task-store';
import { STATUS_LABELS, TASK_STATUSES, Task } from './task.model';

@Component({
  selector: 'app-tasks-page',
  imports: [TaskForm, TaskRow],
  templateUrl: './tasks-page.html',
  styleUrl: './tasks-page.css',
})
export class TasksPage implements OnInit {
  protected readonly store = inject(TaskStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly injector = inject(Injector);
  private readonly newTaskButton = viewChild<ElementRef<HTMLButtonElement>>('newTaskButton');

  protected readonly today = todayIso();
  /** Reopened when a new task was being saved as the session ended (report B1). */
  protected readonly adding = signal(inject(DraftStore).get(NEW_TASK) !== null);
  protected readonly loadError = signal('');
  /** The task created last, highlighted so it can be found (it may sort far down). */
  protected readonly justAdded = signal<string | null>(null);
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

  constructor() {
    // The filter lives in the URL (?status=Done) so a reload or bookmark keeps it.
    const status = this.route.snapshot.queryParamMap.get('status');
    this.store.filter.set(this.filters.some((f) => f.value === status) ? (status as StatusFilter) : 'All');
  }

  protected setFilter(filter: StatusFilter): void {
    this.store.filter.set(filter);
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { status: filter === 'All' ? null : filter },
      replaceUrl: true,
    });
  }

  protected closeComposer(added?: Task): void {
    this.adding.set(false);
    if (added) {
      this.justAdded.set(added.id);
      if (!this.store.visible().some((t) => t.id === added.id)) this.setFilter('All');
    }
    afterNextRender(() => this.newTaskButton()?.nativeElement.focus(), { injector: this.injector });
  }

  async ngOnInit(): Promise<void> {
    try {
      await this.store.load();
    } catch (error) {
      this.loadError.set(describeError(error));
    }
  }
}
