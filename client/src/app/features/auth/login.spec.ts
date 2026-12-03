import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthStore } from '../../core/auth-store';
import { query, submit, text, type } from '../../../testing/dom';
import { Login } from './login';

describe('Login', () => {
  const login = vi.fn();

  async function render(queryParams: Record<string, string> = {}) {
    login.mockReset();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthStore, useValue: { login } }],
    });
    const router = TestBed.inject(Router);
    await router.navigate([], { queryParams });
    const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(Login);
    await fixture.whenStable();
    return { fixture, navigate };
  }

  it('shows field errors and does not call the API when the form is empty', async () => {
    const { fixture } = await render();

    submit(fixture);
    await fixture.whenStable();

    expect(text(fixture)).toContain('Enter your email.');
    expect(text(fixture)).toContain('Enter your password.');
    expect(login).not.toHaveBeenCalled();
  });

  it('checks the email format before asking the server', async () => {
    // Report B7: a mistyped address came back as "Email or password is incorrect."
    const { fixture } = await render();

    type(fixture, 'input[type=email]', 'notanemail');
    type(fixture, 'input[type=password]', 'Demo1234!');
    submit(fixture);
    await fixture.whenStable();

    expect(text(fixture)).toContain('Enter a valid email address.');
    expect(login).not.toHaveBeenCalled();
  });

  it('still accepts an email with spaces around it', async () => {
    const { fixture } = await render();
    login.mockResolvedValue(undefined);

    type(fixture, 'input[type=email]', '  demo@tasktracker.dev ');
    type(fixture, 'input[type=password]', 'Demo1234!');
    submit(fixture);
    await fixture.whenStable();

    expect(login).toHaveBeenCalled();
  });

  it('signs in and opens the task list', async () => {
    const { fixture, navigate } = await render();
    login.mockResolvedValue(undefined);

    type(fixture, 'input[type=email]', 'demo@tasktracker.dev');
    type(fixture, 'input[type=password]', 'Demo1234!');
    submit(fixture);
    await fixture.whenStable();

    expect(login).toHaveBeenCalledWith('demo@tasktracker.dev', 'Demo1234!');
    expect(navigate).toHaveBeenCalledWith('/tasks');
  });

  it('explains wrong credentials without saying which field', async () => {
    const { fixture } = await render();
    login.mockRejectedValue(new HttpErrorResponse({ status: 401 }));

    type(fixture, 'input[type=email]', 'demo@tasktracker.dev');
    type(fixture, 'input[type=password]', 'nope1234');
    submit(fixture);
    await fixture.whenStable();

    expect(text(fixture)).toContain('Email or password is incorrect.');
  });

  it('tells the user when their session expired', async () => {
    const { fixture } = await render({ expired: '1' });

    expect(text(fixture)).toContain('Your session ended. Log in again.');
  });

  it('links to registration', async () => {
    const { fixture } = await render();

    expect(query(fixture, 'a[href="/register"]').textContent).toContain('Create an account');
  });
});
