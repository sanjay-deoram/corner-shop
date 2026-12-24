import { expect, test } from '@playwright/test';

/**
 * DO NOT COPY. Run with: npm run anti-patterns -w tests/e2e
 * The good versions are in tests/e2e/specs.
 */

// Problem 1: fixed waits. Two seconds is wasted when the shop is fast and not enough when it is slow.
// Problem 2: CSS paths. They break when the design changes, not when the shop does.
// Problem 3: a product from the demo data. Whoever renames it or sells it out breaks this test.
// Better: checkout.spec.ts, "a new visitor can buy something".
test('add to cart', async ({ page }) => {
  await page.goto('/');
  await page.waitForTimeout(2000);
  await page.locator('ul.products > li:nth-child(2) > article > button').click();
  await page.waitForTimeout(500);
  expect(await page.locator('header nav a').last().textContent()).toBe('Cart (1)');
});

// Problem: a locator is a description of an element, and a description is always truthy.
// This passes although the button does not exist.
// Better: await expect(page.getByRole('button', { name: '...' })).toBeVisible()
test('buy now button is shown', async ({ page }) => {
  await page.goto('/');
  const button = page.getByRole('button', { name: 'Buy now with one click' });
  expect(button).toBeTruthy();
});

// Problem: when the thing under test is missing, the test skips its own check and passes.
// `isVisible()` also answers immediately, before the products have loaded, so it is always false here.
// Better: create a sold-out product, then expect the text without an `if`.
test('sold out products cannot be bought', async ({ page }) => {
  await page.goto('/');
  if (await page.getByText('Sold out').isVisible()) {
    await expect(page.getByRole('button', { name: 'Add to cart: Wall Clock' })).toHaveCount(0);
  }
});
