import { dueParts, dueState, todayIso } from './due-date';

describe('due-date helpers', () => {
  it('todayIso uses the local calendar date, zero-padded', () => {
    expect(todayIso(new Date(2026, 2, 9, 23, 30))).toBe('2026-03-09');
  });

  it.each([
    [null, 'none'],
    ['2026-03-08', 'overdue'],
    ['2026-03-09', 'today'],
    ['2026-03-10', 'soon'],
    ['2026-03-16', 'soon'],
    ['2026-03-17', 'later'],
  ] as const)('dueState(%s) relative to 2026-03-09 is %s', (due, expected) => {
    expect(dueState(due, '2026-03-09')).toBe(expected);
  });

  it('dueParts splits a date for the gutter without time-zone drift', () => {
    expect(dueParts('2026-12-04', '2026-12-02')).toEqual({ day: '4', month: 'Dec', weekday: 'Fri', year: null });
  });

  it('dueParts adds the year only for a date outside the current year', () => {
    // Report B4: "Fri 31 Dec" could be this year or any other.
    expect(dueParts('2028-02-29', '2026-12-02').year).toBe('2028');
    expect(dueParts('2025-12-31', '2026-01-01').year).toBe('2025');
    expect(dueParts('2026-01-01', '2026-12-31').year).toBeNull();
  });
});
