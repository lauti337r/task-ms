import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { authInterceptor } from './auth-interceptor';
import { AuthStore } from './auth-store';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let token: string | null;
  const logout = vi.fn();

  beforeEach(() => {
    token = 'jwt-123';
    logout.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthStore, useValue: { token: () => token, logout } },
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('adds the bearer token to API calls', () => {
    void firstValueFrom(http.get('http://api.test/api/tasks'));

    expect(backend.expectOne('http://api.test/api/tasks').request.headers.get('Authorization')).toBe('Bearer jwt-123');
  });

  it('sends no Authorization header when signed out', () => {
    token = null;
    void firstValueFrom(http.get('http://api.test/api/tasks'));

    expect(backend.expectOne('http://api.test/api/tasks').request.headers.has('Authorization')).toBe(false);
  });

  it('does not leak the token to non-API URLs such as /config.json', () => {
    void firstValueFrom(http.get('/config.json'));

    expect(backend.expectOne('/config.json').request.headers.has('Authorization')).toBe(false);
  });

  it('on 401 from an API call, signs out and sends the user to login', async () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const call = firstValueFrom(http.get('http://api.test/api/tasks'));
    backend.expectOne('http://api.test/api/tasks').flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(logout).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { expired: 1 } });
  });

  it('leaves a 401 from the login call to the login form', async () => {
    const call = firstValueFrom(http.post('http://api.test/api/auth/login', {}));
    backend.expectOne('http://api.test/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(logout).not.toHaveBeenCalled();
  });
});
