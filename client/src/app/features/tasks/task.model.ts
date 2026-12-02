export type TaskStatus = 'Todo' | 'InProgress' | 'Done';

export const TASK_STATUSES: readonly TaskStatus[] = ['Todo', 'InProgress', 'Done'];

export const STATUS_LABELS: Record<TaskStatus, string> = {
  Todo: 'To do',
  InProgress: 'In progress',
  Done: 'Done',
};

/** Mirrors the backend rules (TaskRules) so the form can stop bad input before a 400. */
export const TITLE_MAX_LENGTH = 100;
export const DESCRIPTION_MAX_LENGTH = 500;

export interface Task {
  id: string;
  title: string;
  description: string | null;
  status: TaskStatus;
  /** ISO date (yyyy-MM-dd) or null. */
  dueDate: string | null;
  createdAt: string;
  updatedAt: string;
}

/** Body for POST /api/tasks and PUT /api/tasks/{id}. */
export interface TaskDraft {
  title: string;
  description: string | null;
  status: TaskStatus;
  dueDate: string | null;
  /** On PUT: the updatedAt of the copy being edited, so the server can refuse a stale save. */
  updatedAt?: string;
}
