import type { Locator, Page } from '@playwright/test';

export type TestCard = 'approved' | 'declined' | 'bank does not answer';

export class CheckoutPage {
  readonly payButton: Locator;
  readonly message: Locator;

  constructor(private readonly page: Page) {
    this.payButton = page.getByRole('button', { name: /^Pay/ });
    this.message = page.getByRole('alert');
  }

  async payWith(card: TestCard): Promise<void> {
    await this.page.getByLabel('Card').selectOption({ label: `Test card: ${card}` });
    await this.payButton.click();
  }
}
