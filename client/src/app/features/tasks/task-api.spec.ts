import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AppConfig } from '../../core/app-config';
import { TaskApi } from './task-api';
import { Task, TaskDraft } from './task.model';

const task: Task = { id: 't1', title: 'A', description: null, status: 'Todo', dueDate: null, createdAt: '', updatedAt: '' };
const draft: TaskDraft = { title: 'A', description: null, status: 'Todo', dueDate: null };

describe('TaskApi', () => {
  let api: TaskApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    vi.spyOn(TestBed.inject(AppConfig), 'apiUrl').mockImplementation((path) => `http://api.test${path}`);
    api = TestBed.inject(TaskApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('list GETs /api/tasks', async () => {
    const result = api.list();
    http.expectOne({ method: 'GET', url: 'http://api.test/api/tasks' }).flush([task]);
    expect(await result).toEqual([task]);
  });

  it('get GETs the task URL', async () => {
    const result = api.get('t1');
    http.expectOne({ method: 'GET', url: 'http://api.test/api/tasks/t1' }).flush(task);
    expect(await result).toEqual(task);
  });

  it('create POSTs the draft', async () => {
    const result = api.create(draft);
    const req = http.expectOne({ method: 'POST', url: 'http://api.test/api/tasks' });
    expect(req.request.body).toEqual(draft);
    req.flush(task);
    expect(await result).toEqual(task);
  });

  it('update PUTs the draft to the task URL', async () => {
    const result = api.update('t1', draft);
    http.expectOne({ method: 'PUT', url: 'http://api.test/api/tasks/t1' }).flush(task);
    expect(await result).toEqual(task);
  });

  it('remove DELETEs the task URL', async () => {
    const result = api.remove('t1');
    http.expectOne({ method: 'DELETE', url: 'http://api.test/api/tasks/t1' }).flush(null, { status: 204, statusText: 'No Content' });
    await expect(result).resolves.toBeUndefined();
  });
});
