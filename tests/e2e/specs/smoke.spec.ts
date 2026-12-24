import { expect, test } from '../fixtures/test.ts';

/**
 * "Is the shop up and wired together?" Runs after every deployment, including production.
 * Read-only on purpose: no accounts, no orders, no admin login. It must also not assume which
 * products exist, because production's catalogue is not ours to control.
 */
test.describe('smoke', { tag: '@smoke' }, () => {
  test('the shop is ready to serve customers', async ({ request }) => {
    const response = await request.get('/health/ready');

    expect(response.status()).toBe(200);
  });

  test('visitors see products and can search for one', async ({ catalog }) => {
    await catalog.open();
    await expect(catalog.products.first()).toBeVisible();
    const name = await catalog.products.first().getByRole('heading').innerText();

    await catalog.search(name);

    await expect(catalog.product(name).first()).toBeVisible();
  });

  test('opening the cart directly by its address works', async ({ page }) => {
    await page.goto('/cart');

    await expect(page.getByRole('heading', { name: 'Your cart' })).toBeVisible();
  });

  test('checkout asks visitors to sign in', async ({ page }) => {
    await page.goto('/checkout');

    await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible();
  });

  test('a mistyped API address is a 404, not a web page', async ({ request }) => {
    const response = await request.get('/api/no-such-thing');

    expect(response.status()).toBe(404);
  });
});
