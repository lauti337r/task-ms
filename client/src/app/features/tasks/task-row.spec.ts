import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { click, query, queryAll, text } from '../../../testing/dom';
import { AuthStore } from '../../core/auth-store';
import { DraftStore } from './draft-store';
import { TaskRow } from './task-row';
import { TaskStore } from './task-store';
import { aTask } from './testing';
import { Task } from './task.model';

describe('TaskRow', () => {
  const store = { setStatus: vi.fn(), remove: vi.fn(), create: vi.fn(), update: vi.fn() };

  async function render(task: Task, today = '2026-03-09', savedDraft?: object): Promise<ComponentFixture<TaskRow>> {
    Object.values(store).forEach((fn) => fn.mockReset());
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        { provide: TaskStore, useValue: store },
        { provide: AuthStore, useValue: { email: signal('me@example.com') } },
      ],
    });
    if (savedDraft) TestBed.inject(DraftStore).save(task.id, savedDraft);
    const fixture = TestBed.createComponent(TaskRow);
    fixture.componentRef.setInput('task', task);
    fixture.componentRef.setInput('today', today);
    await fixture.whenStable();
    return fixture;
  }

  it('shows the title, status and due date', async () => {
    const fixture = await render(aTask({ status: 'InProgress', dueDate: '2026-03-12' }));

    expect(text(fixture)).toContain('Renew passport');
    expect(text(fixture)).toContain('In progress');
    expect(query(fixture, '.gutter').textContent).toContain('12');
  });

  it('marks an overdue open task', async () => {
    const fixture = await render(aTask({ dueDate: '2026-03-01' }));

    expect(query(fixture, '.task').classList).toContain('overdue');
    expect(text(fixture)).toContain('Overdue');
  });

  it('does not call a finished task overdue', async () => {
    const fixture = await render(aTask({ status: 'Done', dueDate: '2026-03-01' }));

    expect(query(fixture, '.task').classList).not.toContain('overdue');
  });

  it('completes an open task from the checkbox', async () => {
    const task = aTask();
    const fixture = await render(task);
    store.setStatus.mockResolvedValue({ ...task, status: 'Done' });

    click(fixture, 'input[type=checkbox]');
    await fixture.whenStable();

    expect(store.setStatus).toHaveBeenCalledWith(task, 'Done');
  });

  it('unticks the checkbox again when completing fails', async () => {
    const fixture = await render(aTask());
    store.setStatus.mockRejectedValue(new Error('offline'));

    click(fixture, 'input[type=checkbox]');
    await fixture.whenStable();

    expect(query<HTMLInputElement>(fixture, 'input[type=checkbox]').checked).toBe(false);
    expect(text(fixture)).toContain('Something went wrong');
  });

  it('explains why a status change was refused', async () => {
    const fixture = await render(aTask());
    store.setStatus.mockRejectedValue(new HttpErrorResponse({ status: 409, error: { title: 'The request conflicts with existing data.', errors: { updatedAt: ['This task was changed somewhere else. Check the latest version and try again.'] } } }));

    click(fixture, 'input[type=checkbox]');
    await fixture.whenStable();

    expect(query(fixture, '.form-error').textContent).toContain('This task was changed somewhere else.');
  });

  it('reopens a finished task from the checkbox', async () => {
    const task = aTask({ status: 'Done' });
    const fixture = await render(task);
    store.setStatus.mockResolvedValue({ ...task, status: 'Todo' });

    click(fixture, 'input[type=checkbox]');
    await fixture.whenStable();

    expect(store.setStatus).toHaveBeenCalledWith(task, 'Todo');
  });

  it('expands to show the description', async () => {
    const fixture = await render(aTask());
    expect(text(fixture)).not.toContain('Bring two photos.');

    click(fixture, 'button.title');
    await fixture.whenStable();

    expect(text(fixture)).toContain('Bring two photos.');
  });

  it('switches to an inline edit form', async () => {
    const fixture = await render(aTask());

    click(fixture, 'button[data-action=edit]');
    await fixture.whenStable();

    expect(queryAll(fixture, 'app-task-form')).toHaveLength(1);
  });

  it('asks before deleting and deletes on confirm', async () => {
    const fixture = await render(aTask());
    store.remove.mockResolvedValue(undefined);

    click(fixture, 'button[data-action=delete]');
    await fixture.whenStable();
    expect(text(fixture)).toContain('Delete this task?');
    expect(store.remove).not.toHaveBeenCalled();

    click(fixture, 'button[data-action=confirm-delete]');
    await fixture.whenStable();

    expect(store.remove).toHaveBeenCalledWith('t1');
  });

  it('keeps the task when the user changes their mind', async () => {
    const fixture = await render(aTask());

    click(fixture, 'button[data-action=delete]');
    await fixture.whenStable();
    click(fixture, 'button[data-action=keep]');
    await fixture.whenStable();

    expect(store.remove).not.toHaveBeenCalled();
    expect(text(fixture)).not.toContain('Delete this task?');
  });

  it('reopens the edit form when a draft of this task was saved before the session ended', async () => {
    const fixture = await render(aTask(), undefined, { title: 'Renew passport this week', description: '', status: 'Todo', dueDate: '' });

    expect(query<HTMLInputElement>(fixture, 'app-task-form [data-field=title]').value).toBe('Renew passport this week');
  });
});
