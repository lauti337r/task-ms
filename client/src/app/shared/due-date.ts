/** Today's date in the browser's time zone as yyyy-MM-dd. */
export function todayIso(now: Date = new Date()): string {
  throw new Error('not implemented');
}

export type DueState = 'overdue' | 'today' | 'soon' | 'later' | 'none';

/** How urgent a due date is relative to today (soon = within 7 days). */
export function dueState(dueDate: string | null, today: string): DueState {
  throw new Error('not implemented');
}

/** Short label for the date gutter, e.g. { day: '4', month: 'Dec' }. */
export function dueParts(dueDate: string): { day: string; month: string; weekday: string } {
  throw new Error('not implemented');
}
