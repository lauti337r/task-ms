import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { click, query, select, submit, text, type } from '../../../testing/dom';
import { todayIso } from '../../shared/due-date';
import { TaskForm } from './task-form';
import { TaskStore } from './task-store';
import { aTask } from './testing';
import { Task } from './task.model';

describe('TaskForm', () => {
  const store = { create: vi.fn(), update: vi.fn() };
  const today = todayIso();
  const yesterday = todayIso(new Date(Date.now() - 86_400_000));

  async function render(task: Task | null = null): Promise<ComponentFixture<TaskForm>> {
    store.create.mockReset();
    store.update.mockReset();
    TestBed.configureTestingModule({ providers: [{ provide: TaskStore, useValue: store }] });
    const fixture = TestBed.createComponent(TaskForm);
    fixture.componentRef.setInput('task', task);
    await fixture.whenStable();
    return fixture;
  }

  async function save(fixture: ComponentFixture<TaskForm>) {
    submit(fixture);
    await fixture.whenStable();
  }

  it('requires a title', async () => {
    const fixture = await render();

    await save(fixture);

    expect(text(fixture)).toContain('Give the task a title.');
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
    select(fixture, '[data-field=status]', 'InProgress');
    type(fixture, '[data-field=dueDate]', today);
    await save(fixture);

    expect(store.create).toHaveBeenCalledWith({ title: 'Buy milk', description: null, status: 'InProgress', dueDate: today });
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
});
