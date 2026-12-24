import AxeBuilder from '@axe-core/playwright';
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/test.ts';

/**
 * Finds the problems a machine can find: contrast, missing labels, broken roles. That is roughly a
 * third to a half of real accessibility issues, so it supports a manual keyboard check, not replaces it.
 */
async function expectNoViolations(page: Page): Promise<void> {
  const { violations } = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
    .analyze();
  const summary = violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(', ')}`);
  expect(summary).toEqual([]);
}

test('catalogue has no detectable accessibility problems', async ({ page, catalog }) => {
  await catalog.open();
  await expect(catalog.products.first()).toBeVisible();

  await expectNoViolations(page);
});

test('sign-in has no detectable accessibility problems', async ({ page }) => {
  await page.goto('/sign-in');
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible();

  await expectNoViolations(page);
});

test('cart and checkout have no detectable accessibility problems', async ({
  page,
  catalog,
  cart,
  checkout,
  admin,
  customer,
}) => {
  const product = await admin.createProduct();
  await catalog.open();
  await expect(page.getByText(customer.email)).toBeVisible();
  await catalog.addToCart(product.name);
  await cart.open();
  await expect(cart.total).toBeVisible();
  await expectNoViolations(page);

  await cart.goToCheckout();
  await checkout.payWith('declined');
  await expect(checkout.message).toBeVisible();
  await expectNoViolations(page);
});
