import type { Locator, Page } from '@playwright/test';

export class CartPage {
  readonly total: Locator;

  constructor(private readonly page: Page) {
    this.total = page.getByTestId('total');
  }

  async open(): Promise<void> {
    await this.page.getByRole('link', { name: /^Cart/ }).click();
  }

  line(name: string): Locator {
    return this.page.getByRole('listitem', { name, exact: true });
  }

  async applyCoupon(code: string): Promise<void> {
    await this.page.getByLabel('Coupon code').fill(code);
    await this.page.getByRole('button', { name: 'Apply' }).click();
  }

  async goToCheckout(): Promise<void> {
    await this.page.getByRole('link', { name: 'Go to checkout' }).click();
  }
}
