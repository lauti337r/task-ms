import { expect, test, type APIRequestContext, type ConsoleMessage, type Page } from '@playwright/test';

/**
 * Journeys against the real stack as the seeded demo user: create, edit,
 * complete and delete a task at desktop and mobile sizes, plus the user
 * test report's session-expiry (B1) and two-tab (B2) scenarios. Fails on
 * any browser console warning or error, except Chrome's own "Failed to
 * load resource ... status of 4xx" lines for expected 4xx (DECISIONS.md D23).
 *
 * A run makes 5 logins and the gateway allows 10 a minute per IP, so wait
 * a minute between runs.
 */

const EXPECTED_4XX = /Failed to load resource: the server responded with a status of 4\d\d/;

function watchConsole(page: Page): string[] {
  const problems: string[] = [];
  page.on('console', (message: ConsoleMessage) => {
    if (['warning', 'error'].includes(message.type()) && !EXPECTED_4XX.test(message.text())) {
      problems.push(`${message.type()}: ${message.text()}`);
    }
  });
  page.on('pageerror', (error) => problems.push(`pageerror: ${error.message}`));
  return problems;
}

/**
 * One API login per worker, shared by the scenarios that don't test the login
 * form and by the cleanup, to stay under the gateway's 10 logins/minute.
 */
let demoSession: Promise<{ api: string; token: string; expiresAt: string }> | undefined;

function signInByApi(request: APIRequestContext, baseURL: string) {
  demoSession ??= (async () => {
    const { apiBaseUrl } = (await (await request.get(`${baseURL}/config.json`)).json()) as { apiBaseUrl: string };
    const api = apiBaseUrl || baseURL;
    const login = await request.post(`${api}/api/auth/login`, { data: { email: 'demo@tasktracker.dev', password: 'Demo1234!' } });
    expect(login.status(), 'API login (429 means the rate limit: wait a minute)').toBe(200);
    const { token, expiresAt } = (await login.json()) as { token: string; expiresAt: string };
    return { api, token, expiresAt };
  })();
  return demoSession;
}

/** Opens /tasks already signed in, by storing the session the way the app does. */
async function openSignedIn(page: Page, request: APIRequestContext, baseURL: string): Promise<void> {
  const { token, expiresAt } = await signInByApi(request, baseURL);
  await page.goto('/login');
  await page.evaluate(
    (session) => localStorage.setItem('tasktracker.session', JSON.stringify(session)),
    { token, expiresAt, email: 'demo@tasktracker.dev' },
  );
  await page.goto('/tasks');
}

// Delete tasks this suite created, even when a test failed half-way, so the
// seeded demo data stays clean for the live demo.
test.afterAll(async ({ request, baseURL }) => {
  const { api, token } = await signInByApi(request, baseURL!);
  const headers = { Authorization: `Bearer ${token}` };
  const tasks = (await (await request.get(`${api}/api/tasks`, { headers })).json()) as { id: string; title: string }[];
  for (const task of tasks.filter((t) => t.title.startsWith('Playwright '))) {
    await request.delete(`${api}/api/tasks/${task.id}`, { headers });
  }
});

async function logIn(page: Page): Promise<void> {
  await page.getByLabel('Email').fill('demo@tasktracker.dev');
  await page.getByLabel('Password').fill('Demo1234!');
  await page.getByRole('button', { name: 'Log in' }).click();
  await expect(page).toHaveURL(/\/tasks/);
}

/** For scenarios one browser size covers; skipping mobile keeps logins under the gateway's rate limit. */
function desktopOnly(project: string): void {
  test.skip(project !== 'desktop', 'one browser size is enough for this scenario');
}

function todayIso(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

test('demo user can create, edit, complete and delete a task', async ({ page, request, baseURL }, testInfo) => {
  const consoleProblems = watchConsole(page);
  const title = `Playwright ${testInfo.project.name} ${Date.now()}`;
  const renamed = `${title} (edited)`;

  // Log in as the seeded user: through the form on desktop; mobile reuses the
  // API session (the form is the same, and logins are rate-limited).
  if (testInfo.project.name === 'desktop') {
    await page.goto('/');
    await expect(page).toHaveURL(/\/login$/);
    await logIn(page);
  } else {
    await openSignedIn(page, request, baseURL!);
  }
  await expect(page).toHaveURL(/\/tasks$/);
  await expect(page.getByText('Next up')).toBeVisible();
  await expect(page.getByText('demo@tasktracker.dev')).toBeVisible();

  // Create.
  await page.getByRole('button', { name: 'New task' }).click();
  await page.getByLabel('Title').fill(title);
  await page.getByLabel('Description').fill('Created by the e2e smoke test.');
  await page.getByLabel('Due date').fill(todayIso());
  await page.getByRole('button', { name: 'Add task' }).click();
  const row = page.locator('app-task-row', { hasText: title });
  await expect(row).toBeVisible();

  // Edit inline.
  await row.getByRole('button', { name: `Edit ${title}` }).click();
  await row.getByLabel('Title').fill(renamed);
  await row.getByRole('button', { name: 'Save changes' }).click();
  const editedRow = page.locator('app-task-row', { hasText: renamed });
  await expect(editedRow).toBeVisible();

  // Detail view: the description expands under the title.
  await editedRow.getByRole('button', { name: renamed, exact: true }).click();
  await expect(editedRow.getByText('Created by the e2e smoke test.')).toBeVisible();

  // Complete from the status selector.
  const status = editedRow.getByRole('radiogroup', { name: `Status of ${renamed}` });
  await status.getByRole('radio', { name: 'Done' }).check();
  await expect(status.getByRole('radio', { name: 'Done' })).toBeChecked();
  await expect(status.getByRole('radio', { name: 'Done' })).toBeEnabled();

  // Filter shows it under Done.
  await page.locator('.filters button[data-filter=Done]').click();
  await expect(editedRow).toBeVisible();
  await page.locator('.filters button[data-filter=All]').click();

  // Delete, with confirmation.
  await editedRow.getByRole('button', { name: `Delete ${renamed}` }).click();
  await expect(editedRow.getByText('Delete this task?')).toBeVisible();
  await editedRow.getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(page.locator('app-task-row', { hasText: renamed })).toHaveCount(0);

  // Layout: nothing overflows horizontally (mobile in particular).
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  expect(overflow).toBeLessThanOrEqual(0);

  // Log out.
  await page.getByRole('button', { name: 'Log out' }).click();
  await expect(page).toHaveURL(/\/login$/);

  expect(consoleProblems, consoleProblems.join('\n')).toEqual([]);
});

test('wrong password shows a message and only an expected 4xx console line', async ({ page }, testInfo) => {
  desktopOnly(testInfo.project.name);
  const consoleProblems = watchConsole(page);

  await page.goto('/login');
  await page.getByLabel('Email').fill('demo@tasktracker.dev');
  await page.getByLabel('Password').fill('not-the-password1');
  await page.getByRole('button', { name: 'Log in' }).click();

  await expect(page.getByRole('alert')).toHaveText('Email or password is incorrect.');
  expect(consoleProblems, consoleProblems.join('\n')).toEqual([]);
});

test('a task being saved when the session ends comes back after logging in again', async ({ page, request, baseURL }, testInfo) => {
  desktopOnly(testInfo.project.name);
  const consoleProblems = watchConsole(page);
  const title = `Playwright draft ${Date.now()}`;
  await openSignedIn(page, request, baseURL!);

  await page.getByRole('button', { name: 'New task' }).click();
  await page.getByLabel('Title').fill(title);
  await page.getByLabel('Description').fill('A long description that must survive the login page.');
  // The hour runs out: the API answers this save with 401 (report B1).
  await page.route('**/api/tasks', (route) => route.fulfill({ status: 401, contentType: 'application/problem+json', body: '{"status":401}' }), { times: 1 });
  await page.getByRole('button', { name: 'Add task' }).click();

  await expect(page).toHaveURL(/\/login\?expired=1$/);
  await logIn(page);
  await expect(page.getByText('Your session ended before this was saved.')).toBeVisible();
  await expect(page.getByLabel('Title')).toHaveValue(title);
  await expect(page.getByLabel('Description')).toHaveValue('A long description that must survive the login page.');
  await page.getByRole('button', { name: 'Add task' }).click();
  await expect(page.locator('app-task-row', { hasText: title })).toBeVisible();

  expect(consoleProblems, consoleProblems.join('\n')).toEqual([]);
});

test('an edit from a stale second tab does not undo the first tab', async ({ context, page, request, baseURL }, testInfo) => {
  desktopOnly(testInfo.project.name);
  const consoleProblems = watchConsole(page);
  const title = `Playwright two tabs ${Date.now()}`;
  await openSignedIn(page, request, baseURL!);
  await page.getByRole('button', { name: 'New task' }).click();
  await page.getByLabel('Title').fill(title);
  await page.getByRole('button', { name: 'Add task' }).click();

  // Tab 2 shares the session and loads the task as it is now.
  const tab2 = await context.newPage();
  await tab2.goto('/tasks');
  const row2 = tab2.locator('app-task-row', { hasText: title });
  await expect(row2).toBeVisible();

  // Tab 1 completes it (report B2).
  const row1 = page.locator('app-task-row', { hasText: title });
  await row1.getByRole('radio', { name: 'Done' }).check();
  await expect(row1.getByRole('radio', { name: 'Done' })).toBeEnabled();

  // Tab 2, not reloaded, renames it: refused, then the latest copy is shown.
  await row2.getByRole('button', { name: `Edit ${title}` }).click();
  await row2.getByLabel('Title').fill(`${title} renamed`);
  await row2.getByRole('button', { name: 'Save changes' }).click();
  await expect(row2.getByText('This task was changed somewhere else.')).toBeVisible();
  await expect(row2.getByRole('radio', { name: 'Done' })).toBeChecked();

  // Saving again applies the rename on top of the completion.
  await row2.getByRole('button', { name: 'Save changes' }).click();
  await expect(row2.getByRole('button', { name: 'Save changes' })).toHaveCount(0);
  await tab2.reload();
  const renamed = tab2.locator('app-task-row', { hasText: `${title} renamed` });
  await expect(renamed.getByRole('radio', { name: 'Done' })).toBeChecked();

  expect(consoleProblems, consoleProblems.join('\n')).toEqual([]);
});
