import { defineConfig, devices } from '@playwright/test';
import { readFileSync } from 'node:fs';

/**
 * The browser must load the app from http://PUBLIC_HOST:3737, the only
 * origin (besides localhost:4200) the APIs allow via CORS. BASE_URL wins
 * if set; otherwise PUBLIC_HOST is read from ../.env.
 */
function baseUrl(): string {
  if (process.env.BASE_URL) return process.env.BASE_URL;
  try {
    const env = readFileSync(new URL('../.env', import.meta.url), 'utf8');
    const host = /^PUBLIC_HOST=(.+)$/m.exec(env)?.[1]?.trim();
    if (host) return `http://${host}:3737`;
  } catch {
    // no .env: fall through
  }
  return 'http://localhost:3737';
}

export default defineConfig({
  testDir: './tests',
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [['list']],
  use: {
    baseURL: baseUrl(),
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'] } },
    { name: 'mobile', use: { ...devices['Pixel 7'] } },
  ],
});
