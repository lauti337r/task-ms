import { TestBed } from '@angular/core/testing';
import { TaskApi } from './task-api';
import { TaskStore } from './task-store';
import { Task } from './task.model';

const make = (id: string, status: Task['status'], dueDate: string | null = null): Task => ({
  id, title: `Task ${id}`, description: null, status, dueDate, createdAt: '', updatedAt: '',
});

describe('TaskStore', () => {
  let store: TaskStore;
  let api: { list: ReturnType<typeof vi.fn>; create: ReturnType<typeof vi.fn>; update: ReturnType<typeof vi.fn>; remove: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    api = { list: vi.fn(), create: vi.fn(), update: vi.fn(), remove: vi.fn() };
    api.list.mockResolvedValue([make('a', 'Todo', '2026-03-12'), make('b', 'InProgress', '2026-03-10'), make('c', 'Done', '2026-03-01'), make('d', 'Todo')]);
    TestBed.configureTestingModule({ providers: [{ provide: TaskApi, useValue: api }] });
    store = TestBed.inject(TaskStore);
    await store.load();
  });

  it('load fills the list from the API', () => {
    expect(store.tasks().map((t) => t.id)).toEqual(['a', 'b', 'c', 'd']);
    expect(store.loading()).toBe(false);
  });

  it('drops the previous list as soon as a new load starts', async () => {
    // Another user may have signed in on this tab; never show their tasks.
    let finish!: (tasks: Task[]) => void;
    api.list.mockReturnValue(new Promise<Task[]>((resolve) => (finish = resolve)));

    const loading = store.load();

    expect(store.tasks()).toEqual([]);
    finish([make('z', 'Todo')]);
    await loading;
    expect(store.tasks().map((t) => t.id)).toEqual(['z']);
  });

  it('keeps the server order (due date, undated last) after create', async () => {
    api.create.mockResolvedValue(make('e', 'Todo', '2026-03-05'));

    await store.create({ title: 'Task e', description: null, status: 'Todo', dueDate: '2026-03-05' });

    expect(store.tasks().map((t) => t.id)).toEqual(['c', 'e', 'b', 'a', 'd']);
  });

  it('keeps the server order after a due date changes', async () => {
    api.update.mockResolvedValue(make('a', 'Todo', '2026-03-02'));

    await store.update('a', { title: 'Task a', description: null, status: 'Todo', dueDate: '2026-03-02' });

    expect(store.tasks().map((t) => t.id)).toEqual(['c', 'a', 'b', 'd']);
  });

  it('counts tasks per status', () => {
    expect(store.counts()).toEqual({ All: 4, Todo: 2, InProgress: 1, Done: 1 });
  });

  it('filters by status', () => {
    store.filter.set('Todo');

    expect(store.visible().map((t) => t.id)).toEqual(['a', 'd']);
  });

  it('nextUp is the open task due soonest', () => {
    expect(store.nextUp()?.id).toBe('b');
  });

  it('create adds the saved task', async () => {
    const saved = make('e', 'Todo');
    api.create.mockResolvedValue(saved);

    await store.create({ title: 'Task e', description: null, status: 'Todo', dueDate: null });

    expect(store.tasks().map((t) => t.id)).toContain('e');
  });

  it('update replaces the task with the server copy', async () => {
    api.update.mockResolvedValue({ ...make('a', 'Done', '2026-03-12'), title: 'Renamed' });

    await store.update('a', { title: 'Renamed', description: null, status: 'Done', dueDate: '2026-03-12' });

    expect(store.tasks().find((t) => t.id === 'a')?.title).toBe('Renamed');
  });

  it('setStatus sends the full task with the new status', async () => {
    const task = store.tasks()[0];
    api.update.mockResolvedValue({ ...task, status: 'Done' });

    await store.setStatus(task, 'Done');

    expect(api.update).toHaveBeenCalledWith('a', { title: task.title, description: null, status: 'Done', dueDate: '2026-03-12' });
    expect(store.counts().Done).toBe(2);
  });

  it('remove drops the task', async () => {
    api.remove.mockResolvedValue(undefined);

    await store.remove('a');

    expect(store.tasks().map((t) => t.id)).toEqual(['b', 'c', 'd']);
  });

  it('keeps the list unchanged when a save fails', async () => {
    api.remove.mockRejectedValue(new Error('offline'));

    await expect(store.remove('a')).rejects.toThrow('offline');

    expect(store.tasks()).toHaveLength(4);
  });
});
