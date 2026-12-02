import { HttpErrorResponse } from '@angular/common/http';
import { describeError, fieldErrors, otherErrors } from './problem-details';

const problem = (status: number, body: unknown) => new HttpErrorResponse({ status, error: body });

describe('otherErrors', () => {
  const problem = (errors: Record<string, string[]>) =>
    new HttpErrorResponse({ status: 400, error: { title: 'One or more validation errors occurred.', errors } });

  it('is empty when every field error has a place in the form', () => {
    expect(otherErrors(problem({ title: ['Required.'] }), ['title'])).toBe('');
  });

  it('joins messages for fields the form does not show', () => {
    expect(otherErrors(problem({ title: ['Required.'], request: ['Bad body.'], status: ['Bad status.'] }), ['title'])).toBe('Bad body. Bad status.');
  });

  it('falls back to the general description when there are no field errors', () => {
    expect(otherErrors(new HttpErrorResponse({ status: 0 }), ['title'])).toContain('Could not reach the server');
  });
});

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
