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

  async function render(task: Task, today = '2026-03-09', savedDraft?: object, attach = false): Promise<ComponentFixture<TaskRow>> {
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
    // Focus only works on attached elements.
    if (attach) document.body.appendChild(fixture.nativeElement);
    fixture.componentRef.setInput('task', task);
    fixture.componentRef.setInput('today', today);
    await fixture.whenStable();
    return fixture;
  }

  it('shows the title, status and due date', async () => {
    const fixture = await render(aTask({ status: 'InProgress', dueDate: '2026-03-12' }));

    expect(text(fixture)).toContain('Renew passport');
    expect(checkedStatus(fixture)).toBe('InProgress');
    expect(query(fixture, '.gutter').textContent).toContain('12');
  });

  it('shows the year in the gutter for a date in another year', async () => {
    const fixture = await render(aTask({ dueDate: '2028-02-29' }), '2026-12-02');

    expect(query(fixture, '.gutter').textContent).toContain('2028');
  });

  it('leaves the year out for a date this year', async () => {
    const fixture = await render(aTask({ dueDate: '2026-12-31' }), '2026-12-02');

    expect(query(fixture, '.gutter').textContent).not.toContain('2026');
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





  // ---- Status selector (usability item 10; replaces the checkbox and fixes B3) ----

  const option = (status: string) => `.status-switch input[value=${status}]`;
  const checkedStatus = (fixture: ComponentFixture<TaskRow>) =>
    queryAll(fixture, '.status-switch input').find((input) => (input as HTMLInputElement).checked)?.getAttribute('value');

  it('offers all three statuses as one labelled radio group', async () => {
    const fixture = await render(aTask());

    expect(query(fixture, '.status-switch').getAttribute('role')).toBe('radiogroup');
    expect(query(fixture, '.status-switch').getAttribute('aria-label')).toBe('Status of Renew passport');
    expect(queryAll(fixture, '.status-switch label').map((l) => l.textContent?.trim())).toEqual(['To do', 'In progress', 'Done']);
    expect(checkedStatus(fixture)).toBe('Todo');
  });

  it('changes the status with one click', async () => {
    const task = aTask();
    const fixture = await render(task);
    store.setStatus.mockResolvedValue({ ...task, status: 'Done' });

    click(fixture, option('Done'));
    await fixture.whenStable();

    expect(store.setStatus).toHaveBeenCalledWith(task, 'Done');
  });

  it('takes a finished task straight back to In progress', async () => {
    // Report B3: unticking the old checkbox always went to To do.
    const task = aTask({ status: 'Done' });
    const fixture = await render(task);
    store.setStatus.mockResolvedValue({ ...task, status: 'InProgress' });

    click(fixture, option('InProgress'));
    await fixture.whenStable();

    expect(store.setStatus).toHaveBeenCalledWith(task, 'InProgress');
  });

  it('puts the selection back when the change fails', async () => {
    const fixture = await render(aTask({ status: 'InProgress' }));
    store.setStatus.mockRejectedValue(new Error('offline'));

    click(fixture, option('Done'));
    await fixture.whenStable();

    expect(checkedStatus(fixture)).toBe('InProgress');
    expect(text(fixture)).toContain('Something went wrong');
  });

  it('explains why a status change was refused', async () => {
    const fixture = await render(aTask());
    store.setStatus.mockRejectedValue(new HttpErrorResponse({ status: 409, error: { title: 'The request conflicts with existing data.', errors: { updatedAt: ['This task was changed somewhere else. Check the latest version and try again.'] } } }));

    click(fixture, option('Done'));
    await fixture.whenStable();

    expect(query(fixture, '.form-error').textContent).toContain('This task was changed somewhere else.');
  });

  it('disables the selector while a change is saving', async () => {
    const fixture = await render(aTask());
    store.setStatus.mockReturnValue(new Promise(() => undefined));

    click(fixture, option('Done'));
    await fixture.whenStable();

    expect(queryAll(fixture, '.status-switch input').every((input) => (input as HTMLInputElement).disabled)).toBe(true);
  });

  // ---- Double clicks (report B9) ----

  it('sends one delete however fast the confirm button is clicked', async () => {
    const fixture = await render(aTask());
    store.remove.mockResolvedValue(undefined);
    click(fixture, 'button[data-action=delete]');
    await fixture.whenStable();

    // Both clicks land before Angular renders the disabled state.
    const confirm = query<HTMLButtonElement>(fixture, 'button[data-action=confirm-delete]');
    confirm.click();
    confirm.click();
    await fixture.whenStable();

    expect(store.remove).toHaveBeenCalledTimes(1);
  });

  it('sends one status change however fast the options are clicked', async () => {
    const fixture = await render(aTask());
    store.setStatus.mockReturnValue(new Promise(() => undefined));

    click(fixture, option('Done'));
    click(fixture, option('InProgress'));
    await fixture.whenStable();

    expect(store.setStatus).toHaveBeenCalledTimes(1);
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

  it('returns focus to Edit when the edit form closes', async () => {
    const fixture = await render(aTask(), undefined, undefined, true);
    click(fixture, 'button[data-action=edit]');
    await fixture.whenStable();

    click(fixture, 'app-task-form button[data-action=cancel]');
    await fixture.whenStable();

    expect(document.activeElement).toBe(query(fixture, 'button[data-action=edit]'));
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
