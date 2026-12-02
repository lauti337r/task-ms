import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthStore } from '../../core/auth-store';
import { submit, text, type } from '../../../testing/dom';
import { Register } from './register';

describe('Register', () => {
  const register = vi.fn();

  async function render() {
    register.mockReset();
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: AuthStore, useValue: { register } }] });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(Register);
    await fixture.whenStable();
    return { fixture, navigate };
  }

  async function fill(fixture: Awaited<ReturnType<typeof render>>['fixture'], email: string, password: string) {
    type(fixture, 'input[type=email]', email);
    type(fixture, 'input[type=password]', password);
    submit(fixture);
    await fixture.whenStable();
  }

  it('applies the same password rules as the API before sending', async () => {
    const { fixture } = await render();

    await fill(fixture, 'not-an-email', 'abcdefgh');

    expect(text(fixture)).toContain('Enter a valid email address.');
    expect(text(fixture)).toContain('Use at least one letter and one digit.');
    expect(register).not.toHaveBeenCalled();
  });

  it('accepts non-ASCII letters, as the API does', async () => {
    const { fixture } = await render();
    register.mockResolvedValue(undefined);

    await fill(fixture, 'new@example.com', 'пароль12');

    expect(register).toHaveBeenCalledWith('new@example.com', 'пароль12');
  });

  it('requires at least 8 characters', async () => {
    const { fixture } = await render();

    await fill(fixture, 'new@example.com', 'abc1');

    expect(text(fixture)).toContain('Use at least 8 characters, not counting spaces.');
  });

  it('does not count spaces towards the 8 characters, as the API does', async () => {
    // Report B10: "        1a" was accepted.
    const { fixture } = await render();

    await fill(fixture, 'new@example.com', '        1a');

    expect(text(fixture)).toContain('Use at least 8 characters, not counting spaces.');
    expect(register).not.toHaveBeenCalled();
  });

  it('creates the account and opens the task list', async () => {
    const { fixture, navigate } = await render();
    register.mockResolvedValue(undefined);

    await fill(fixture, 'new@example.com', 'Secret123');

    expect(register).toHaveBeenCalledWith('new@example.com', 'Secret123');
    expect(navigate).toHaveBeenCalledWith('/tasks');
  });

  it('shows the server message when the email is taken', async () => {
    const { fixture } = await render();
    register.mockRejectedValue(new HttpErrorResponse({ status: 409, error: { errors: { email: ['Email is already registered.'] } } }));

    await fill(fixture, 'demo@tasktracker.dev', 'Secret123');

    expect(text(fixture)).toContain('Email is already registered.');
  });
});
