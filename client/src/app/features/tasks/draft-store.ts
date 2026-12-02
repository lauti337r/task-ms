import { Service } from '@angular/core';

export const DRAFT_STORAGE_KEY = 'tasktracker.draft';

/** Draft target for the "New task" form; an edit uses the task's id. */
export const NEW_TASK = 'new';

/**
 * Keeps the task being saved in sessionStorage until the server confirms it,
 * so an expired session (401, then the login page) doesn't lose what the user typed.
 */
@Service()
export class DraftStore {
  save(_target: string, _value: unknown): void {
    throw new Error('Not implemented');
  }

  /** The saved draft for this target, if the signed-in user saved it. */
  get<T>(_target: string): T | null {
    throw new Error('Not implemented');
  }

  clear(): void {
    throw new Error('Not implemented');
  }
}
