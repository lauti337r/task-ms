import { Component, input } from '@angular/core';
import { Task } from './task.model';

@Component({ selector: 'app-task-row', template: '' })
export class TaskRow {
  readonly task = input.required<Task>();
  readonly today = input.required<string>();
}
