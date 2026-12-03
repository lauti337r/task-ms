import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { click, query, queryAll, submit, text, type } from '../../../testing/dom';
import { AuthStore } from '../../core/auth-store';
import { DraftStore, NEW_TASK } from './draft-store';
import { TaskApi } from './task-api';
import { TaskStore } from './task-store';
import { TasksPage } from './tasks-page';
import { aTask } from './testing';

describe('TasksPage', () => {
  let api: { list: ReturnType<typeof vi.fn>; create: ReturnType<typeof vi.fn> };

  async function render(tasks = [
    aTask({ id: 'a', title: 'Prepare report', status: 'InProgress', dueDate: '2099-01-02' }),
    aTask({ id: 'b', title: 'Pay bill', status: 'Done' }),
    aTask({ id: 'c', title: 'Book dentist', status: 'Todo', dueDate: '2099-01-05' }),
  ], savedDraft?: { target: string; value: object }, options: { queryParams?: Record<string, string>; attach?: boolean } = {}) {
    sessionStorage.clear();
    api = { list: vi.fn().mockResolvedValue(tasks), create: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: TaskApi, useValue: api },
        { provide: AuthStore, useValue: { email: signal('me@example.com') } },
      ],
    });
    if (savedDraft) TestBed.inject(DraftStore).save(savedDraft.target, savedDraft.value);
    await TestBed.inject(Router).navigate([], { queryParams: options.queryParams ?? {} });
    const fixture = TestBed.createComponent(TasksPage);
    // Focus only works on attached elements.
    if (options.attach) document.body.appendChild(fixture.nativeElement);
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

  // ---- After adding (report usability items 2 and 6) ----

  async function addTask(fixture: Awaited<ReturnType<typeof render>>, title: string) {
    click(fixture, 'button[data-action=new-task]');
    await fixture.whenStable();
    type(fixture, '.composer [data-field=title]', title);
    submit(fixture, '.composer form');
    await fixture.whenStable();
  }

  it('highlights the task just added', async () => {
    const fixture = await render();
    api.create.mockResolvedValue(aTask({ id: 'new', title: 'Water plants' }));

    await addTask(fixture, 'Water plants');

    const highlighted = queryAll(fixture, '.task.just-added');
    expect(highlighted).toHaveLength(1);
    expect(highlighted[0].textContent).toContain('Water plants');
  });

  it('shows all tasks after adding one the current filter would hide', async () => {
    const fixture = await render();
    api.create.mockResolvedValue(aTask({ id: 'new', title: 'Water plants', status: 'Todo' }));
    click(fixture, '.filters button[data-filter=Done]');
    await fixture.whenStable();

    await addTask(fixture, 'Water plants');

    expect(TestBed.inject(TaskStore).filter()).toBe('All');
    expect(text(fixture)).toContain('Water plants');
  });

  it('returns focus to New task when the form closes', async () => {
    const fixture = await render(undefined, undefined, { attach: true });
    click(fixture, 'button[data-action=new-task]');
    await fixture.whenStable();

    click(fixture, '.composer button[data-action=cancel]');
    await fixture.whenStable();

    expect(document.activeElement).toBe(query(fixture, 'button[data-action=new-task]'));
  });

  // ---- Filter in the URL (report usability item 3) ----

  it('opens with the filter from the URL', async () => {
    const fixture = await render(undefined, undefined, { queryParams: { status: 'Done' } });

    expect(queryAll(fixture, 'app-task-row')).toHaveLength(1);
    expect(query(fixture, '.filters button[data-filter=Done]').getAttribute('aria-pressed')).toBe('true');
  });

  it('ignores an unknown status in the URL', async () => {
    const fixture = await render(undefined, undefined, { queryParams: { status: 'Bogus' } });

    expect(queryAll(fixture, 'app-task-row')).toHaveLength(3);
  });

  it('puts the chosen filter in the URL, and takes it out for All', async () => {
    const fixture = await render();
    const router = TestBed.inject(Router);

    click(fixture, '.filters button[data-filter=InProgress]');
    await fixture.whenStable();
    expect(router.url).toBe('/?status=InProgress');

    click(fixture, '.filters button[data-filter=All]');
    await fixture.whenStable();
    expect(router.url).toBe('/');
  });
});
