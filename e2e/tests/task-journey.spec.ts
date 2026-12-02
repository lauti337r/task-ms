import { expect, test, type ConsoleMessage, type Page } from '@playwright/test';

/**
 * Smoke test of the real stack: log in as the seeded demo user, create,
 * edit, complete and delete a task, then log out. Runs at desktop and
 * mobile sizes and fails on any browser console warning or error, except
 * Chrome's own "Failed to load resource ... status of 4xx" lines for
 * expected 4xx responses (DECISIONS.md D23).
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

// Delete tasks this suite created, even when a test failed half-way, so the
// seeded demo data stays clean for the live demo. One extra login per run.
test.afterAll(async ({ request, baseURL }) => {
  const { apiBaseUrl } = (await (await request.get(`${baseURL}/config.json`)).json()) as { apiBaseUrl: string };
  const api = apiBaseUrl || baseURL;
  const login = await request.post(`${api}/api/auth/login`, { data: { email: 'demo@tasktracker.dev', password: 'Demo1234!' } });
  const { token } = (await login.json()) as { token: string };
  const headers = { Authorization: `Bearer ${token}` };
  const tasks = (await (await request.get(`${api}/api/tasks`, { headers })).json()) as { id: string; title: string }[];
  for (const task of tasks.filter((t) => t.title.startsWith('Playwright '))) {
    await request.delete(`${api}/api/tasks/${task.id}`, { headers });
  }
});

function todayIso(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

test('demo user can create, edit, complete and delete a task', async ({ page }, testInfo) => {
  const consoleProblems = watchConsole(page);
  const title = `Playwright ${testInfo.project.name} ${Date.now()}`;
  const renamed = `${title} (edited)`;

  // Log in as the seeded user.
  await page.goto('/');
  await expect(page).toHaveURL(/\/login$/);
  await page.getByLabel('Email').fill('demo@tasktracker.dev');
  await page.getByLabel('Password').fill('Demo1234!');
  await page.getByRole('button', { name: 'Log in' }).click();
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

  // Complete.
  await editedRow.getByRole('checkbox', { name: `Complete ${renamed}` }).check();
  await expect(editedRow.locator('.status')).toHaveText('Done');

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

test('wrong password shows a message and only an expected 4xx console line', async ({ page }) => {
  const consoleProblems = watchConsole(page);

  await page.goto('/login');
  await page.getByLabel('Email').fill('demo@tasktracker.dev');
  await page.getByLabel('Password').fill('not-the-password1');
  await page.getByRole('button', { name: 'Log in' }).click();

  await expect(page.getByRole('alert')).toHaveText('Email or password is incorrect.');
  expect(consoleProblems, consoleProblems.join('\n')).toEqual([]);
});
