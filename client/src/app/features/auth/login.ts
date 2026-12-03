import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, pattern, required, submit } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth-store';
import { EMAIL_PATTERN } from '../../shared/email';
import { describeError } from '../../shared/problem-details';

@Component({
  selector: 'app-login',
  imports: [FormField, RouterLink],
  templateUrl: './login.html',
  styleUrl: './auth-page.css',
})
export class Login {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);

  protected readonly expired = inject(ActivatedRoute).snapshot.queryParamMap.has('expired');
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected readonly model = signal({ email: '', password: '' });
  protected readonly form = form(this.model, (path) => {
    required(path.email, { message: 'Enter your email.' });
    pattern(path.email, EMAIL_PATTERN, { message: 'Enter a valid email address.' });
    required(path.password, { message: 'Enter your password.' });
  });

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.form, async () => {
      this.busy.set(true);
      this.error.set('');
      try {
        const { email, password } = this.model();
        await this.auth.login(email, password);
        await this.router.navigateByUrl('/tasks');
      } catch (error) {
        this.error.set(
          error instanceof HttpErrorResponse && error.status === 401
            ? 'Email or password is incorrect.'
            : describeError(error),
        );
      } finally {
        this.busy.set(false);
      }
    });
  }
}
