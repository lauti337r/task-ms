import { Component, inject, signal } from '@angular/core';
import { FormField, form, minLength, pattern, required, submit, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth-store';
import { describeError, fieldErrors } from '../../shared/problem-details';

/** Same pragmatic shape the API checks (UserRules): something@domain.tld. */
const EMAIL_PATTERN = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;

@Component({
  selector: 'app-register',
  imports: [FormField, RouterLink],
  templateUrl: './register.html',
  styleUrl: './auth-page.css',
})
export class Register {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);

  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly serverErrors = signal<Record<string, string>>({});

  protected readonly model = signal({ email: '', password: '' });
  protected readonly form = form(this.model, (path) => {
    required(path.email, { message: 'Enter your email.' });
    pattern(path.email, EMAIL_PATTERN, { message: 'Enter a valid email address.' });
    required(path.password, { message: 'Choose a password.' });
    minLength(path.password, 8, { message: 'Use at least 8 characters.' });
    validate(path.password, ({ value }) =>
      value().length >= 8 && !(/[a-z]/i.test(value()) && /\d/.test(value()))
        ? { kind: 'letterAndDigit', message: 'Use at least one letter and one digit.' }
        : undefined,
    );
  });

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.form, async () => {
      this.busy.set(true);
      this.error.set('');
      this.serverErrors.set({});
      try {
        const { email, password } = this.model();
        await this.auth.register(email, password);
        await this.router.navigateByUrl('/tasks');
      } catch (error) {
        const fields = fieldErrors(error);
        this.serverErrors.set(fields);
        if (Object.keys(fields).length === 0) {
          this.error.set(describeError(error));
        }
      } finally {
        this.busy.set(false);
      }
    });
  }
}
