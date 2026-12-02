import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { click, queryAll, text } from '../testing/dom';
import { App } from './app';
import { AuthStore } from './core/auth-store';

describe('App shell', () => {
  const email = signal<string | null>(null);
  const expiresAt = signal<string | null>(null);
  const logout = vi.fn(() => email.set(null));

  async function render(signedInAs: string | null, sessionEnds: string | null = null) {
    email.set(signedInAs);
    expiresAt.set(sessionEnds);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthStore, useValue: { email, expiresAt, logout } }],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return { fixture, navigate };
  }

  it('shows who is signed in and a way to log out', async () => {
    const { fixture } = await render('demo@tasktracker.dev');

    expect(text(fixture)).toContain('demo@tasktracker.dev');
    expect(queryAll(fixture, 'button[data-action=logout]')).toHaveLength(1);
  });

  it('hides the account bar when signed out', async () => {
    const { fixture } = await render(null);

    expect(queryAll(fixture, 'button[data-action=logout]')).toHaveLength(0);
  });

  it('logs out and returns to the login page', async () => {
    const { fixture, navigate } = await render('demo@tasktracker.dev');

    click(fixture, 'button[data-action=logout]');

    expect(logout).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/login');
  });

  // ---- Warn before the session ends (report B1) ----

  describe('session warning', () => {
    const minutes = (n: number) => n * 60_000;

    beforeEach(() => vi.useFakeTimers({ toFake: ['setInterval', 'Date'] }));
    afterEach(() => vi.useRealTimers());

    it('stays quiet while the session has more than five minutes left', async () => {
      const { fixture } = await render('demo@tasktracker.dev', new Date(Date.now() + minutes(10)).toISOString());

      expect(queryAll(fixture, '.session-warning')).toHaveLength(0);
    });

    it('warns once five minutes or fewer are left, and counts down', async () => {
      const { fixture } = await render('demo@tasktracker.dev', new Date(Date.now() + minutes(10)).toISOString());

      vi.advanceTimersByTime(minutes(6));
      await fixture.whenStable();

      expect(queryAll(fixture, '.session-warning')[0]?.textContent).toContain('Your session ends in 4 minutes.');
    });

    it('says "1 minute" in the last minute', async () => {
      const { fixture } = await render('demo@tasktracker.dev', new Date(Date.now() + minutes(1) - 1000).toISOString());

      expect(queryAll(fixture, '.session-warning')[0]?.textContent).toContain('Your session ends in 1 minute.');
    });
  });
});
