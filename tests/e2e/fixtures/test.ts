import { randomUUID } from 'node:crypto';
import { test as base, expect } from '@playwright/test';
import { CartPage } from '../pages/cart-page.ts';
import { CatalogPage } from '../pages/catalog-page.ts';
import { CheckoutPage } from '../pages/checkout-page.ts';
import { ShopAdmin } from './shop-admin.ts';

export interface Account {
  email: string;
  password: string;
}

interface TestFixtures {
  catalog: CatalogPage;
  cart: CartPage;
  checkout: CheckoutPage;
  /** Details for an account that does not exist yet. */
  newAccount: Account;
  /** Asking for this fixture signs the browser in as a brand-new customer. */
  customer: Account;
}

interface WorkerFixtures {
  admin: ShopAdmin;
}

/** Import `test` from here instead of '@playwright/test'. A test gets only the fixtures it names. */
export const test = base.extend<TestFixtures, WorkerFixtures>({
  catalog: async ({ page }, use) => use(new CatalogPage(page)),
  cart: async ({ page }, use) => use(new CartPage(page)),
  checkout: async ({ page }, use) => use(new CheckoutPage(page)),

  newAccount: async ({}, use) =>
    use({ email: `e2e-${randomUUID()}@example.test`, password: 'correct-horse-battery' }),

  // Signing in through the API takes milliseconds. The sign-in form has its own tests.
  customer: async ({ page, newAccount }, use) => {
    // page.request shares cookies with the page, so this signs the browser in.
    const response = await page.request.post('/api/auth/register', { data: newAccount });
    expect(response.status(), await response.text()).toBe(201);
    await use(newAccount);
  },

  // Worker scope: one admin sign-in for all tests in a worker process.
  admin: [
    async ({ playwright }, use, workerInfo) => {
      const request = await playwright.request.newContext({
        baseURL: workerInfo.project.use.baseURL,
      });
      const response = await request.post('/api/auth/login', {
        data: {
          email: process.env.E2E_ADMIN_EMAIL ?? 'admin@cornershop.test',
          password: process.env.E2E_ADMIN_PASSWORD ?? 'local-admin-password',
        },
      });
      expect(response.status(), 'admin sign-in failed').toBe(200);
      await use(new ShopAdmin(request));
      await request.dispose();
    },
    { scope: 'worker' },
  ],
});

export { expect };
