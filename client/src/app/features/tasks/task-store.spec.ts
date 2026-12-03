import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { TaskApi } from './task-api';
import { TaskStore } from './task-store';
import { Task } from './task.model';

const make = (id: string, status: Task['status'], dueDate: string | null = null): Task => ({
  id, title: `Task ${id}`, description: null, status, dueDate, createdAt: '', updatedAt: `2026-03-01T10:00:00.12345${id.charCodeAt(0) % 10}+00:00`,
});

describe('TaskStore', () => {
  let store: TaskStore;
  let api: Record<'list' | 'get' | 'create' | 'update' | 'remove', ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    api = { list: vi.fn(), get: vi.fn(), create: vi.fn(), update: vi.fn(), remove: vi.fn() };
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

    expect(api.update).toHaveBeenCalledWith('a', { title: task.title, description: null, status: 'Done', dueDate: '2026-03-12', updatedAt: task.updatedAt });
    expect(store.counts().Done).toBe(2);
  });

  // ---- Stale saves (report B2) ----

  it('update sends the updatedAt of the copy on screen, so the server can refuse a stale save', async () => {
    const onScreen = store.tasks().find((t) => t.id === 'b')!;
    api.update.mockResolvedValue(onScreen);

    await store.update('b', { title: 'Renamed', description: null, status: 'InProgress', dueDate: null });

    expect(api.update).toHaveBeenCalledWith('b', expect.objectContaining({ updatedAt: onScreen.updatedAt }));
  });

  it('on 409 shows the latest server copy and still reports the conflict', async () => {
    const conflict = new HttpErrorResponse({ status: 409, error: { errors: { updatedAt: ['This task was changed somewhere else.'] } } });
    api.update.mockRejectedValue(conflict);
    api.get.mockResolvedValue({ ...make('a', 'Done', '2026-03-12'), title: 'Changed in the other tab' });

    await expect(store.update('a', { title: 'Mine', description: null, status: 'Todo', dueDate: '2026-03-12' })).rejects.toBe(conflict);

    expect(api.get).toHaveBeenCalledWith('a');
    expect(store.tasks().find((t) => t.id === 'a')?.title).toBe('Changed in the other tab');
  });

  it('still reports the conflict if fetching the latest copy fails', async () => {
    const conflict = new HttpErrorResponse({ status: 409 });
    api.update.mockRejectedValue(conflict);
    api.get.mockRejectedValue(new HttpErrorResponse({ status: 0 }));

    await expect(store.update('a', { title: 'Mine', description: null, status: 'Todo', dueDate: null })).rejects.toBe(conflict);
  });

  // ---- Deleted elsewhere (report B5) ----

  it('drops a task that was deleted elsewhere when saving it, and says so', async () => {
    const notFound = new HttpErrorResponse({ status: 404, error: { title: 'Not found.' } });
    api.update.mockRejectedValue(notFound);

    await expect(store.update('a', { title: 'Task a', description: null, status: 'Done', dueDate: null })).rejects.toBe(notFound);

    expect(store.tasks().map((t) => t.id)).not.toContain('a');
    expect(store.notice()).toBe('"Task a" was deleted somewhere else.');
  });

  it('treats deleting an already deleted task as done', async () => {
    api.remove.mockRejectedValue(new HttpErrorResponse({ status: 404 }));

    await store.remove('a');

    expect(store.tasks().map((t) => t.id)).not.toContain('a');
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
