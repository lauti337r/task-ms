import { TestBed } from '@angular/core/testing';
import { click, queryAll, text } from '../../../testing/dom';
import { TaskApi } from './task-api';
import { TasksPage } from './tasks-page';
import { aTask } from './testing';

describe('TasksPage', () => {
  async function render(tasks = [
    aTask({ id: 'a', title: 'Prepare report', status: 'InProgress', dueDate: '2099-01-02' }),
    aTask({ id: 'b', title: 'Pay bill', status: 'Done' }),
    aTask({ id: 'c', title: 'Book dentist', status: 'Todo', dueDate: '2099-01-05' }),
  ]) {
    TestBed.configureTestingModule({
      providers: [{ provide: TaskApi, useValue: { list: vi.fn().mockResolvedValue(tasks) } }],
    });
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
});
