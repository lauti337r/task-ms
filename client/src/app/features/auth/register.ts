import { Component, inject, signal } from '@angular/core';
import { FormField, form, pattern, required, submit, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth-store';
import { EMAIL_PATTERN } from '../../shared/email';
import { fieldErrors, otherErrors } from '../../shared/problem-details';

const PASSWORD_MIN_LENGTH = 8;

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
    // Same as UserRules.CheckPassword: spaces don't count towards the minimum.
    validate(path.password, ({ value }) => {
      if (!value()) return undefined;
      if (value().replace(/\s/gu, '').length < PASSWORD_MIN_LENGTH) {
        return { kind: 'minLength', message: `Use at least ${PASSWORD_MIN_LENGTH} characters, not counting spaces.` };
      }
      return /\p{L}/u.test(value()) && /\p{Nd}/u.test(value())
        ? undefined
        : { kind: 'letterAndDigit', message: 'Use at least one letter and one digit.' };
    });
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
        this.serverErrors.set(fieldErrors(error));
        this.error.set(otherErrors(error, ['email', 'password']));
      } finally {
        this.busy.set(false);
      }
    });
  }
}
