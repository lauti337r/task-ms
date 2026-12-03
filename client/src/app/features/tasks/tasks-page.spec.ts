import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { click, query, queryAll, text } from '../../../testing/dom';
import { AuthStore } from '../../core/auth-store';
import { DraftStore, NEW_TASK } from './draft-store';
import { TaskApi } from './task-api';
import { TaskStore } from './task-store';
import { TasksPage } from './tasks-page';
import { aTask } from './testing';

describe('TasksPage', () => {
  async function render(tasks = [
    aTask({ id: 'a', title: 'Prepare report', status: 'InProgress', dueDate: '2099-01-02' }),
    aTask({ id: 'b', title: 'Pay bill', status: 'Done' }),
    aTask({ id: 'c', title: 'Book dentist', status: 'Todo', dueDate: '2099-01-05' }),
  ], savedDraft?: { target: string; value: object }) {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        { provide: TaskApi, useValue: { list: vi.fn().mockResolvedValue(tasks) } },
        { provide: AuthStore, useValue: { email: signal('me@example.com') } },
      ],
    });
    if (savedDraft) TestBed.inject(DraftStore).save(savedDraft.target, savedDraft.value);
    const fixture = TestBed.createComponent(TasksPage);
    await fixture.whenStable();
    await fixture.whenStable();
    return fixture;
  }

  it('loads and lists the tasks', async () => {
    const fixture = await render();

    expect(queryAll(fixture, 'app-task-row')).toHaveLength(3);
  });

  it('shows the open task due soonest as next up', async () => {
    const fixture = await render();

    expect(queryAll(fixture, '.next-up')[0].textContent).toContain('Prepare report');
  });

  it('shows the year of a next-up date outside this year', async () => {
    const fixture = await render();

    expect(query(fixture, '.next-when').textContent).toContain('Due Fri 2 Jan 2099');
  });

  it('shows store notices, such as a task deleted elsewhere', async () => {
    const fixture = await render();

    TestBed.inject(TaskStore).notice.set('"Pay bill" was deleted somewhere else.');
    await fixture.whenStable();

    expect(query(fixture, '.page-notice').textContent).toContain('"Pay bill" was deleted somewhere else.');
  });

  it('shows a count on every filter', async () => {
    const fixture = await render();

    const filters = queryAll(fixture, '.filters button').map((b) => b.textContent?.replace(/\s+/g, ' ').trim());
    expect(filters).toEqual(['All 3', 'To do 1', 'In progress 1', 'Done 1']);
  });

  it('filters the list by status', async () => {
    const fixture = await render();

    click(fixture, '.filters button[data-filter=Done]');
    await fixture.whenStable();

    expect(queryAll(fixture, 'app-task-row')).toHaveLength(1);
    expect(text(fixture)).toContain('Pay bill');
  });

  it('invites the user to add a first task when the list is empty', async () => {
    const fixture = await render([]);

    expect(text(fixture)).toContain('No tasks yet');
  });

  it('reopens the New task form with a draft saved before the session ended', async () => {
    const fixture = await render(undefined, {
      target: NEW_TASK, value: { title: 'Plan the offsite', description: '', status: 'Todo', dueDate: '' },
    });

    expect(query<HTMLInputElement>(fixture, '.composer [data-field=title]').value).toBe('Plan the offsite');
  });

  it('keeps the New task form closed without a saved draft', async () => {
    const fixture = await render();

    expect(queryAll(fixture, '.composer app-task-form')).toHaveLength(0);
  });
});
