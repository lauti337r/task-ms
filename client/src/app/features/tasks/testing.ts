import { Task } from './task.model';

/** Builds a task for specs; override only what the test is about. */
export function aTask(overrides: Partial<Task> = {}): Task {
  return {
    id: 't1',
    title: 'Renew passport',
    description: 'Bring two photos.',
    status: 'Todo',
    dueDate: null,
    createdAt: '2026-03-01T10:00:00Z',
    updatedAt: '2026-03-01T10:00:00Z',
    ...overrides,
  };
}
