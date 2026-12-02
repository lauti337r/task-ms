import { Service, inject } from '@angular/core';
import { AuthStore } from '../../core/auth-store';

export const DRAFT_STORAGE_KEY = 'tasktracker.draft';

/** Draft target for the "New task" form; an edit uses the task's id. */
export const NEW_TASK = 'new';

interface SavedDraft {
  owner: string;
  target: string;
  value: unknown;
}

/**
 * Keeps the task being saved in sessionStorage until the server confirms it,
 * so an expired session (401, then the login page) doesn't lose what the user typed.
 */
@Service()
export class DraftStore {
  private readonly auth = inject(AuthStore);

  save(target: string, value: unknown): void {
    const draft: SavedDraft = { owner: this.auth.email() ?? '', target, value };
    sessionStorage.setItem(DRAFT_STORAGE_KEY, JSON.stringify(draft));
  }

  /** The saved draft for this target, if the signed-in user saved it. */
  get<T>(target: string): T | null {
    const draft = readDraft();
    return draft && draft.target === target && draft.owner === this.auth.email() ? (draft.value as T) : null;
  }

  clear(): void {
    sessionStorage.removeItem(DRAFT_STORAGE_KEY);
  }
}

function readDraft(): SavedDraft | null {
  try {
    return JSON.parse(sessionStorage.getItem(DRAFT_STORAGE_KEY) ?? 'null') as SavedDraft | null;
  } catch {
    return null;
  }
}
