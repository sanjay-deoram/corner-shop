import { randomUUID } from 'node:crypto';
import { expect, test } from '../fixtures/test.ts';

// Loading, error and empty states are covered by catalog-page.spec.ts in milliseconds.
// Only things that need a real browser with a real address bar belong here.

test('a search survives a reload and the back button', async ({ page, catalog, admin }) => {
  const product = await admin.createProduct();
  await catalog.open();

  await catalog.search(product.name);
  await expect(catalog.products).toHaveCount(1);
  await page.reload();
  await expect(catalog.product(product.name)).toBeVisible();

  await page.goBack();
  await expect(page).toHaveURL('/');
  await expect(catalog.products).not.toHaveCount(1);
});

test('paging walks through every result once', async ({ page, catalog, admin }) => {
  const word = `Set${randomUUID().slice(0, 8)}`;
  await Promise.all(
    Array.from({ length: 13 }, (_, i) =>
      admin.createProduct({ name: `${word} ${String(i + 1).padStart(2, '0')}` }),
    ),
  );
  await catalog.open();

  await catalog.search(word);
  await expect(catalog.products).toHaveCount(12);
  await expect(page.getByText('Page 1 of 2')).toBeVisible();
  await page.getByRole('link', { name: 'Next' }).click();

  await expect(page.getByText('Page 2 of 2')).toBeVisible();
  await expect(catalog.products).toHaveCount(1);
  await expect(catalog.product(`${word} 13`)).toBeVisible();
});

test('the cart is still there after closing and reopening the tab', async ({
  page,
  context,
  catalog,
  admin,
}) => {
  const product = await admin.createProduct();
  await catalog.open();
  await catalog.addToCart(product.name);
  await expect(catalog.cartLink).toHaveText('Cart (1)');
  await page.close();

  const newTab = await context.newPage();
  await newTab.goto('/');

  await expect(newTab.getByRole('link', { name: /^Cart/ })).toHaveText('Cart (1)');
});
