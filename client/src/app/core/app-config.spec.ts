import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AppConfig } from './app-config';

describe('AppConfig', () => {
  let config: AppConfig;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    config = TestBed.inject(AppConfig);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads the API base URL from /config.json', async () => {
    const loading = config.load();
    http.expectOne('/config.json').flush({ apiBaseUrl: 'http://example.test:3700' });
    await loading;

    expect(config.apiUrl('/api/tasks')).toBe('http://example.test:3700/api/tasks');
  });

  it('ignores a trailing slash in the base URL', async () => {
    const loading = config.load();
    http.expectOne('/config.json').flush({ apiBaseUrl: 'http://example.test:3700/' });
    await loading;

    expect(config.apiUrl('/api/tasks')).toBe('http://example.test:3700/api/tasks');
  });

  it('uses same-origin URLs when the base is empty (ng serve proxy)', async () => {
    const loading = config.load();
    http.expectOne('/config.json').flush({ apiBaseUrl: '' });
    await loading;

    expect(config.apiUrl('/api/tasks')).toBe('/api/tasks');
  });
});
