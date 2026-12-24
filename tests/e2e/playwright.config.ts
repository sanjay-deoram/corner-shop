import { defineConfig, devices } from '@playwright/test';

const isCI = !!process.env.CI;

// Set E2E_BASE_URL to test something that is already running: the Docker image, staging or production.
// Leave it empty and Playwright starts the API and the Angular dev server for you.
const deployedUrl = process.env.E2E_BASE_URL;

export default defineConfig({
  testDir: './specs',
  fullyParallel: true,
  // A forgotten test.only would silently skip everything else, so CI refuses it.
  forbidOnly: isCI,
  // One retry separates "broken" from "flaky". A test that needed it is reported as flaky, not hidden.
  retries: isCI ? 1 : 0,
  workers: isCI ? 2 : undefined,
  timeout: 30_000,
  expect: { timeout: 5_000 },
  reporter: isCI
    ? [['github'], ['html', { open: 'never' }], ['list']]
    : [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: deployedUrl ?? 'http://localhost:4200',
    // Recording every test is slow. This keeps the evidence only when something went wrong.
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    // Other devices repeat only the journeys that cost money when they break.
    { name: 'mobile', use: { ...devices['Pixel 7'] }, grep: /@smoke|@critical/ },
    { name: 'firefox', use: { ...devices['Desktop Firefox'] }, grep: /@smoke|@critical/ },
    { name: 'webkit', use: { ...devices['Desktop Safari'] }, grep: /@smoke|@critical/ },
  ],
  webServer: deployedUrl
    ? undefined
    : [
        {
          command: 'npm run dev:api',
          cwd: '../..',
          url: 'http://localhost:5080/health/ready',
          reuseExistingServer: !isCI,
          timeout: 120_000,
        },
        {
          command: 'npm run dev:web',
          cwd: '../..',
          url: 'http://localhost:4200',
          reuseExistingServer: !isCI,
          timeout: 120_000,
        },
      ],
});
