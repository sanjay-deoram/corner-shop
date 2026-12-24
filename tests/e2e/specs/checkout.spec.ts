import { expect, test } from '../fixtures/test.ts';

test(
  'a new visitor can buy something',
  { tag: '@critical' },
  async ({ page, catalog, cart, checkout, admin, newAccount }) => {
    const product = await admin.createProduct({ price: 60, stock: 3 });

    await test.step('fill the cart without an account', async () => {
      await catalog.open();
      await catalog.addToCart(product.name);
      await cart.open();
      await expect(cart.line(product.name)).toBeVisible();
      await cart.applyCoupon('SAVE10');
      await expect(page.getByText('Coupon applied.')).toBeVisible();
      await expect(cart.total).toHaveText('$58.32'); // 60 - 6 + free shipping + 4.32 tax
      await cart.goToCheckout();
    });

    await test.step('create an account and come back to the checkout', async () => {
      await page.getByRole('button', { name: 'New here? Create an account' }).click();
      await page.getByLabel('Email').fill(newAccount.email);
      await page.getByLabel('Password').fill(newAccount.password);
      await page.getByRole('button', { name: 'Create account' }).click();
      await expect(page).toHaveURL('/checkout');
    });

    await test.step('pay', async () => {
      await expect(checkout.payButton).toHaveText('Pay $58.32');
      await checkout.payWith('approved');
      await expect(page.getByRole('heading', { name: 'Thank you for your order' })).toBeVisible();
      await expect(page.getByTestId('total')).toHaveText('$58.32');
    });

    await expect(catalog.cartLink).toHaveText('Cart (0)');
    expect(await admin.stockOf(product)).toBe(2);
  },
);

test.describe('when something goes wrong while paying', () => {
  // `customer` is not used by name, but asking for it signs the browser in.
  test.beforeEach(({ customer }) => void customer);

  test('a declined card can be replaced by another one', async ({ page, catalog, cart, checkout, admin }) => {
    const product = await admin.createProduct({ stock: 3 });
    await catalog.open();
    await catalog.addToCart(product.name);
    await cart.open();
    await cart.goToCheckout();

    await checkout.payWith('declined');
    await expect(checkout.message).toContainText('You have not been charged');
    await checkout.payWith('approved');

    await expect(page.getByRole('heading', { name: 'Thank you for your order' })).toBeVisible();
    expect(await admin.stockOf(product)).toBe(2);
  });

  test('losing the connection after paying does not buy twice', async ({
    page,
    catalog,
    cart,
    checkout,
    admin,
  }) => {
    const product = await admin.createProduct({ stock: 3 });
    await catalog.open();
    await catalog.addToCart(product.name);
    await cart.open();
    await cart.goToCheckout();
    // The order reaches the server and is paid, but the answer never makes it back to the browser.
    await page.route(
      '/api/orders',
      async (route) => {
        await route.fetch();
        await route.abort('connectionreset');
      },
      { times: 1 },
    );

    await checkout.payWith('approved');
    await expect(checkout.message).toContainText('you will not be charged twice');
    await checkout.payWith('approved');

    await expect(page.getByRole('heading', { name: 'Thank you for your order' })).toBeVisible();
    expect(await admin.stockOf(product)).toBe(2);
  });

  test('a price change is shown before the customer pays', async ({
    page,
    catalog,
    cart,
    checkout,
    admin,
  }) => {
    const product = await admin.createProduct({ price: 60 });
    await catalog.open();
    await catalog.addToCart(product.name);
    await cart.open();
    await cart.goToCheckout();
    await expect(checkout.payButton).toHaveText('Pay $64.80');
    await admin.change(product, { price: 70 });

    await checkout.payWith('approved');
    await expect(checkout.message).toContainText('The price has changed');
    await expect(checkout.payButton).toHaveText('Pay $75.60');
    await checkout.payWith('approved');

    await expect(page.getByTestId('total')).toHaveText('$75.60');
    await expect(page.getByRole('heading', { name: 'Thank you for your order' })).toBeVisible();
  });

  test('losing the last item to someone else is explained', async ({ catalog, cart, checkout, admin }) => {
    const product = await admin.createProduct({ stock: 1 });
    await catalog.open();
    await catalog.addToCart(product.name);
    await cart.open();
    await cart.goToCheckout();
    await admin.change(product, { stock: 0 });

    await checkout.payWith('approved');

    await expect(checkout.message).toContainText('just sold out');
  });

  test('a silent bank leaves the order in review', async ({ page, catalog, cart, checkout, admin }) => {
    const product = await admin.createProduct();
    await catalog.open();
    await catalog.addToCart(product.name);
    await cart.open();
    await cart.goToCheckout();

    await checkout.payWith('bank does not answer');

    await expect(page.getByRole('heading', { name: 'We are confirming your payment' })).toBeVisible();
  });
});
