import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { dueParts, todayIso } from '../../shared/due-date';
import { describeError } from '../../shared/problem-details';
import { TaskForm } from './task-form';
import { TaskRow } from './task-row';
import { StatusFilter, TaskStore } from './task-store';
import { STATUS_LABELS } from './task.model';

@Component({
  selector: 'app-tasks-page',
  imports: [TaskForm, TaskRow],
  templateUrl: './tasks-page.html',
  styleUrl: './tasks-page.css',
})
export class TasksPage implements OnInit {
  protected readonly store = inject(TaskStore);

  protected readonly today = todayIso();
  protected readonly adding = signal(false);
  protected readonly loadError = signal('');
  protected readonly filters: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Todo', label: STATUS_LABELS.Todo },
    { value: 'InProgress', label: STATUS_LABELS.InProgress },
    { value: 'Done', label: STATUS_LABELS.Done },
  ];

  protected readonly nextUpWhen = computed(() => {
    const dueDate = this.store.nextUp()?.dueDate;
    if (!dueDate) return '';
    if (dueDate < this.today) return 'Overdue since';
    if (dueDate === this.today) return 'Due today,';
    return 'Due';
  });

  protected readonly nextUpDate = computed(() => {
    const dueDate = this.store.nextUp()?.dueDate;
    if (!dueDate) return '';
    const { weekday, day, month } = dueParts(dueDate);
    return `${weekday} ${day} ${month}`;
  });

  async ngOnInit(): Promise<void> {
    try {
      await this.store.load();
    } catch (error) {
      this.loadError.set(describeError(error));
    }
  }
}
