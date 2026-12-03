/** Today's date in the browser's time zone as yyyy-MM-dd. */
export function todayIso(now: Date = new Date()): string {
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

export type DueState = 'overdue' | 'today' | 'soon' | 'later' | 'none';

/** How urgent a due date is relative to today (soon = within 7 days). ISO dates compare as strings. */
export function dueState(dueDate: string | null, today: string): DueState {
  if (!dueDate) return 'none';
  if (dueDate < today) return 'overdue';
  if (dueDate === today) return 'today';
  return daysBetween(today, dueDate) <= 7 ? 'soon' : 'later';
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const WEEKDAYS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

/**
 * Pieces for the date gutter. Parsed as UTC so the browser's zone can't shift the day.
 * The year is given only when it isn't the current one (report B4).
 */
export function dueParts(dueDate: string, today: string): { day: string; month: string; weekday: string; year: string | null } {
  const date = new Date(`${dueDate}T00:00:00Z`);
  return {
    day: String(date.getUTCDate()),
    month: MONTHS[date.getUTCMonth()],
    weekday: WEEKDAYS[date.getUTCDay()],
    year: dueDate.slice(0, 4) === today.slice(0, 4) ? null : dueDate.slice(0, 4),
  };
}

function daysBetween(from: string, to: string): number {
  return (Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / 86_400_000;
}
