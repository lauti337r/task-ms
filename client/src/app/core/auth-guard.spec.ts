import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { authGuard, guestGuard } from './auth-guard';
import { AuthStore } from './auth-store';

@Component({ selector: 'app-tasks-stub', template: 'tasks page' })
class TasksStub {}

@Component({ selector: 'app-login-stub', template: 'login page' })
class LoginStub {}

describe('auth guards', () => {
  let signedIn: boolean;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthStore, useValue: { isAuthenticated: () => signedIn } },
        provideRouter([
          { path: 'tasks', component: TasksStub, canActivate: [authGuard] },
          { path: 'login', component: LoginStub, canActivate: [guestGuard] },
        ]),
      ],
    });
  });

  it('authGuard lets a signed-in user through', async () => {
    signedIn = true;
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/tasks');

    expect(harness.routeNativeElement?.textContent).toContain('tasks page');
  });

  it('authGuard sends an anonymous user to login', async () => {
    signedIn = false;
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/tasks');

    expect(harness.routeNativeElement?.textContent).toContain('login page');
  });

  it('guestGuard sends a signed-in user from login to their tasks', async () => {
    signedIn = true;
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/login');

    expect(harness.routeNativeElement?.textContent).toContain('tasks page');
  });
});
