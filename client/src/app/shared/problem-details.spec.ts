import { HttpErrorResponse } from '@angular/common/http';
import { describeError, fieldErrors } from './problem-details';

const problem = (status: number, body: unknown) => new HttpErrorResponse({ status, error: body });

describe('problem-details helpers', () => {
  it('fieldErrors returns the first message for each field', () => {
    const error = problem(400, { errors: { title: ['Title is required.', 'other'], dueDate: ['Due date cannot be in the past.'] } });

    expect(fieldErrors(error)).toEqual({ title: 'Title is required.', dueDate: 'Due date cannot be in the past.' });
  });

  it('fieldErrors is empty for errors without a field map', () => {
    expect(fieldErrors(problem(500, null))).toEqual({});
    expect(fieldErrors(new Error('boom'))).toEqual({});
  });

  it('describeError explains a network failure', () => {
    expect(describeError(problem(0, null))).toBe('Could not reach the server. Check your connection and try again.');
  });

  it('describeError uses the problem title when there is one', () => {
    expect(describeError(problem(404, { title: 'Not found.' }))).toBe('Not found.');
  });

  it('describeError falls back to a generic sentence', () => {
    expect(describeError(new Error('boom'))).toBe('Something went wrong. Try again.');
  });
});
