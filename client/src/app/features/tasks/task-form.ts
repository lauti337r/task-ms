import { Component, input, output } from '@angular/core';
import { Task } from './task.model';

@Component({ selector: 'app-task-form', template: '' })
export class TaskForm {
  readonly task = input<Task | null>(null);
  readonly done = output<Task>();
  readonly cancelled = output<void>();
}
