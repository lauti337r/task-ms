import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { click, query, queryAll, submit, text, type } from '../../../testing/dom';
import { AuthStore } from '../../core/auth-store';
import { todayIso } from '../../shared/due-date';
import { DraftStore, NEW_TASK } from './draft-store';
import { TaskForm } from './task-form';
import { TaskStore } from './task-store';
import { aTask } from './testing';
import { Task } from './task.model';

describe('TaskForm', () => {
  const store = { create: vi.fn(), update: vi.fn() };
  const today = todayIso();
  const yesterday = todayIso(new Date(Date.now() - 86_400_000));

  async function render(task: Task | null = null, savedDraft?: object, attach = false): Promise<ComponentFixture<TaskForm>> {
    store.create.mockReset();
    store.update.mockReset();
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        { provide: TaskStore, useValue: store },
        { provide: AuthStore, useValue: { email: signal('me@example.com') } },
      ],
    });
    if (savedDraft) TestBed.inject(DraftStore).save(task?.id ?? NEW_TASK, savedDraft);
    const fixture = TestBed.createComponent(TaskForm);
    // Focus only works on attached elements.
    if (attach) document.body.appendChild(fixture.nativeElement);
    fixture.componentRef.setInput('task', task);
    await fixture.whenStable();
    return fixture;
  }

  async function save(fixture: ComponentFixture<TaskForm>) {
    submit(fixture);
    await fixture.whenStable();
  }

  // ---- Keyboard and focus (report usability item 6) ----

  it('puts the cursor in the title when it opens', async () => {
    const fixture = await render(null, undefined, true);

    expect(document.activeElement).toBe(query(fixture, '[data-field=title]'));
    fixture.nativeElement.remove();
  });

  it('closes on Escape and discards a saved draft', async () => {
    const fixture = await render(null, { title: 'Never mind', description: '', dueDate: '' });
    const cancelled = vi.fn();
    fixture.componentInstance.cancelled.subscribe(cancelled);

    query(fixture, '[data-field=description]').dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));

    expect(cancelled).toHaveBeenCalled();
    expect(TestBed.inject(DraftStore).get(NEW_TASK)).toBeNull();
  });

  it('greys out past days in the date picker (usability item 8)', async () => {
    const fixture = await render();

    expect(query(fixture, '[data-field=dueDate]').getAttribute('min')).toBe(today);
  });

  it('requires a title', async () => {
    const fixture = await render();

    await save(fixture);

    expect(text(fixture)).toContain('Give the task a title.');
    expect(store.create).not.toHaveBeenCalled();
  });

  it('treats a title of only spaces as missing', async () => {
    // Report B6: spaces passed the form and came back from the server as a different message.
    const fixture = await render();

    type(fixture, '[data-field=title]', '   ');
    await save(fixture);

    expect(text(fixture)).toContain('Give the task a title.');
    expect(query(fixture, '[data-field=title]').getAttribute('aria-invalid')).toBe('true');
    expect(store.create).not.toHaveBeenCalled();
  });

  it('never cuts off a long description: it counts characters and refuses to save over 500', async () => {
    // Report B8: a native maxlength silently dropped the end of a pasted text.
    const fixture = await render();

    type(fixture, '[data-field=title]', 'Long note');
    type(fixture, '[data-field=description]', 'd'.repeat(600));
    await save(fixture);

    expect(query(fixture, '[data-field=description]').hasAttribute('maxlength')).toBe(false);
    expect(query(fixture, '.counter').textContent?.trim()).toBe('600 / 500');
    expect(text(fixture)).toContain('Use at most 500 characters.');
    expect(store.create).not.toHaveBeenCalled();
  });

  it('limits the title to 100 characters', async () => {
    const fixture = await render();

    type(fixture, '[data-field=title]', 'x'.repeat(101));
    await save(fixture);

    expect(text(fixture)).toContain('Use at most 100 characters.');
  });

  it('rejects a due date in the past for a new task', async () => {
    const fixture = await render();

    type(fixture, '[data-field=title]', 'Late');
    type(fixture, '[data-field=dueDate]', yesterday);
    await save(fixture);

    expect(text(fixture)).toContain('Pick today or a later date.');
    expect(store.create).not.toHaveBeenCalled();
  });

  it('creates a trimmed task, emits it and clears the form', async () => {
    const fixture = await render();
    const created = aTask({ title: 'Buy milk' });
    store.create.mockResolvedValue(created);
    const done = vi.fn();
    fixture.componentInstance.done.subscribe(done);

    type(fixture, '[data-field=title]', '  Buy milk ');
    type(fixture, '[data-field=description]', '   ');
    type(fixture, '[data-field=dueDate]', today);
    await save(fixture);

    expect(store.create).toHaveBeenCalledWith({ title: 'Buy milk', description: null, status: 'Todo', dueDate: today });
    expect(done).toHaveBeenCalledWith(created);
    expect(query<HTMLInputElement>(fixture, '[data-field=title]').value).toBe('');
  });

  it('edits an existing task and keeps its overdue date allowed', async () => {
    const overdue = aTask({ dueDate: yesterday });
    const fixture = await render(overdue);
    store.update.mockResolvedValue(overdue);

    expect(query<HTMLInputElement>(fixture, '[data-field=title]').value).toBe('Renew passport');
    type(fixture, '[data-field=title]', 'Renew passport today');
    await save(fixture);

    expect(store.update).toHaveBeenCalledWith('t1', {
      title: 'Renew passport today', description: 'Bring two photos.', status: 'Todo', dueDate: yesterday,
    });
  });

  it('has no status field: status is changed from the list', async () => {
    const fixture = await render(aTask());

    expect(queryAll(fixture, '[data-field=status]')).toHaveLength(0);
  });

  it("saves an edit with the task's current status", async () => {
    // A newer copy (after a 409) may carry another tab's status change; an edit must not undo it.
    const task = aTask();
    const fixture = await render(task);
    store.update.mockResolvedValue(task);

    fixture.componentRef.setInput('task', { ...task, status: 'Done', updatedAt: '2026-03-02T10:00:00Z' });
    await fixture.whenStable();
    type(fixture, '[data-field=title]', 'Renamed in this tab');
    await save(fixture);

    expect(store.update).toHaveBeenCalledWith('t1', expect.objectContaining({ title: 'Renamed in this tab', status: 'Done' }));
  });

  it('keeps what the user typed when a newer copy of the task arrives', async () => {
    // After a 409 the store swaps in the latest copy; the edit in progress must survive.
    const task = aTask();
    const fixture = await render(task);

    store.update.mockResolvedValue(task);

    type(fixture, '[data-field=title]', 'My unsaved title');
    fixture.componentRef.setInput('task', { ...task, status: 'Done', updatedAt: '2026-03-02T10:00:00Z' });
    await fixture.whenStable();
    await save(fixture);

    // Checked on what is sent, not the DOM: the input can lag behind a reset model.
    expect(store.update).toHaveBeenCalledWith('t1', expect.objectContaining({ title: 'My unsaved title' }));
  });

  it('shows the conflict message when the task changed somewhere else', async () => {
    const fixture = await render(aTask());
    store.update.mockRejectedValue(new HttpErrorResponse({ status: 409, error: { title: 'The request conflicts with existing data.', errors: { updatedAt: ['This task was changed somewhere else. Check the latest version and try again.'] } } }));

    await save(fixture);

    expect(query(fixture, '.form-error').textContent).toContain('This task was changed somewhere else.');
  });

  it('shows field errors returned by the API', async () => {
    const fixture = await render();
    store.create.mockRejectedValue(new HttpErrorResponse({ status: 400, error: { errors: { dueDate: ['Due date cannot be in the past.'] } } }));

    type(fixture, '[data-field=title]', 'Timezone edge');
    await save(fixture);

    expect(text(fixture)).toContain('Due date cannot be in the past.');
  });

  it('shows server field errors the form has no field for', async () => {
    const fixture = await render();
    store.create.mockRejectedValue(new HttpErrorResponse({ status: 400, error: { title: 'One or more validation errors occurred.', errors: { '$.dueDate': ['The JSON value could not be converted.'] } } }));

    type(fixture, '[data-field=title]', 'Odd date');
    await save(fixture);

    expect(query(fixture, '.form-error').textContent).toContain('The JSON value could not be converted.');
  });

  it('emits cancelled', async () => {
    const fixture = await render(aTask());
    const cancelled = vi.fn();
    fixture.componentInstance.cancelled.subscribe(cancelled);

    click(fixture, 'button[data-action=cancel]');

    expect(cancelled).toHaveBeenCalled();
  });

  // ---- Drafts survive an expired session (report B1) ----

  it('keeps what the user typed when the session expires during save', async () => {
    const fixture = await render();
    store.create.mockRejectedValue(new HttpErrorResponse({ status: 401 }));

    type(fixture, '[data-field=title]', 'Plan the offsite');
    type(fixture, '[data-field=description]', 'A long description I do not want to type again.');
    await save(fixture);

    expect(TestBed.inject(DraftStore).get(NEW_TASK)).toEqual({
      title: 'Plan the offsite', description: 'A long description I do not want to type again.', dueDate: '',
    });
  });

  it('forgets the draft once the server confirms the save', async () => {
    const fixture = await render();
    store.create.mockResolvedValue(aTask());

    type(fixture, '[data-field=title]', 'Saved');
    await save(fixture);

    expect(TestBed.inject(DraftStore).get(NEW_TASK)).toBeNull();
  });

  it('forgets the draft when the save fails for another reason', async () => {
    // The form stays open with the text; a leftover draft would come back later as "session ended".
    const fixture = await render();
    store.create.mockRejectedValue(new HttpErrorResponse({ status: 400, error: { errors: { title: ['Title is required.'] } } }));

    type(fixture, '[data-field=title]', 'Rejected');
    await save(fixture);

    expect(TestBed.inject(DraftStore).get(NEW_TASK)).toBeNull();
  });

  it('restores a saved draft and says why', async () => {
    const fixture = await render(null, { title: 'Plan the offsite', description: 'Long text', status: 'InProgress', dueDate: '' });

    expect(query<HTMLInputElement>(fixture, '[data-field=title]').value).toBe('Plan the offsite');
    expect(query<HTMLTextAreaElement>(fixture, '[data-field=description]').value).toBe('Long text');
    expect(query(fixture, '.notice').textContent).toContain('Your session ended before this was saved.');
  });

  it('restores a saved draft of the task being edited', async () => {
    const fixture = await render(aTask(), { title: 'Renew passport this week', description: '', status: 'Todo', dueDate: '' });

    expect(query<HTMLInputElement>(fixture, '[data-field=title]').value).toBe('Renew passport this week');
  });

  it('shows no notice without a saved draft', async () => {
    const fixture = await render();

    expect(text(fixture)).not.toContain('Your session ended');
  });

  it('cancel discards the saved draft', async () => {
    const fixture = await render(null, { title: 'Never mind', description: '', status: 'Todo', dueDate: '' });

    click(fixture, 'button[data-action=cancel]');

    expect(TestBed.inject(DraftStore).get(NEW_TASK)).toBeNull();
  });
});
