import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { click, queryAll, text } from '../testing/dom';
import { App } from './app';
import { AuthStore } from './core/auth-store';

describe('App shell', () => {
  const email = signal<string | null>(null);
  const logout = vi.fn(() => email.set(null));

  async function render(signedInAs: string | null) {
    email.set(signedInAs);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthStore, useValue: { email, logout } }],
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
});
