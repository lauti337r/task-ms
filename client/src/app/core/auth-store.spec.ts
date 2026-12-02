import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AppConfig } from './app-config';
import { AuthStore, SESSION_STORAGE_KEY } from './auth-store';

const inOneHour = () => new Date(Date.now() + 3_600_000).toISOString();

describe('AuthStore', () => {
  let http: HttpTestingController;

  function createStore(): AuthStore {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    vi.spyOn(TestBed.inject(AppConfig), 'apiUrl').mockImplementation((path) => `http://api.test${path}`);
    http = TestBed.inject(HttpTestingController);
    return TestBed.inject(AuthStore);
  }

  beforeEach(() => localStorage.clear());
  afterEach(() => http.verify());

  it('starts signed out', () => {
    const store = createStore();

    expect(store.isAuthenticated()).toBe(false);
    expect(store.token()).toBeNull();
  });

  it('login stores the token and the normalised email', async () => {
    const store = createStore();

    const login = store.login(' Demo@TaskTracker.dev ', 'Demo1234!');
    const req = http.expectOne('http://api.test/api/auth/login');
    expect(req.request.body).toEqual({ email: 'Demo@TaskTracker.dev', password: 'Demo1234!' });
    req.flush({ token: 'jwt-1', expiresAt: inOneHour() });
    await login;

    expect(store.isAuthenticated()).toBe(true);
    expect(store.token()).toBe('jwt-1');
    expect(store.email()).toBe('demo@tasktracker.dev');
  });

  it('login rejects on 401 and stays signed out', async () => {
    const store = createStore();

    const login = store.login('demo@tasktracker.dev', 'wrong');
    http.expectOne('http://api.test/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(login).rejects.toMatchObject({ status: 401 });
    expect(store.isAuthenticated()).toBe(false);
  });

  it('register creates the account and then signs in', async () => {
    const store = createStore();

    const register = store.register('new@example.com', 'Secret123');
    http.expectOne('http://api.test/api/auth/register').flush({ id: '1', email: 'new@example.com', createdAt: '' }, { status: 201, statusText: 'Created' });
    await Promise.resolve();
    await Promise.resolve();
    http.expectOne('http://api.test/api/auth/login').flush({ token: 'jwt-2', expiresAt: inOneHour() });
    await register;

    expect(store.token()).toBe('jwt-2');
  });

  it('restores a saved session after a reload', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify({ token: 'saved', expiresAt: inOneHour(), email: 'demo@tasktracker.dev' }));

    const store = createStore();

    expect(store.isAuthenticated()).toBe(true);
    expect(store.email()).toBe('demo@tasktracker.dev');
  });

  it('exposes when the session expires, and nothing once signed out', () => {
    const expiresAt = inOneHour();
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify({ token: 'saved', expiresAt, email: 'demo@tasktracker.dev' }));
    const store = createStore();

    expect(store.expiresAt()).toBe(expiresAt);
    store.logout();
    expect(store.expiresAt()).toBeNull();
  });

  it('treats an expired session as signed out', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify({ token: 'old', expiresAt: new Date(Date.now() - 1000).toISOString(), email: 'x@y.z' }));

    const store = createStore();

    expect(store.isAuthenticated()).toBe(false);
    expect(store.token()).toBeNull();
  });

  it('ignores corrupt saved data', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, '{not json');

    expect(createStore().isAuthenticated()).toBe(false);
  });

  it('logout forgets the session', async () => {
    const store = createStore();
    const login = store.login('demo@tasktracker.dev', 'Demo1234!');
    http.expectOne('http://api.test/api/auth/login').flush({ token: 'jwt', expiresAt: inOneHour() });
    await login;

    store.logout();

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });
});
