import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthStore } from './core/auth-store';

const WARN_BEFORE_MS = 5 * 60_000;

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);
  private readonly now = signal(Date.now());

  /** Whole minutes until the session ends, once five or fewer are left (report B1). */
  protected readonly minutesLeft = computed(() => {
    const expiresAt = this.auth.expiresAt();
    const left = expiresAt ? Date.parse(expiresAt) - this.now() : 0;
    return left > 0 && left <= WARN_BEFORE_MS ? Math.ceil(left / 60_000) : null;
  });

  constructor() {
    const timer = setInterval(() => this.now.set(Date.now()), 15_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  protected logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }
}
