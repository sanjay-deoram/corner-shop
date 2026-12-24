import type { Locator, Page } from '@playwright/test';

/** Page objects say how to reach things on a page. Deciding what is correct stays in the tests. */
export class CatalogPage {
  readonly products: Locator;
  readonly cartLink: Locator;

  constructor(private readonly page: Page) {
    this.products = page.getByRole('article');
    this.cartLink = page.getByRole('link', { name: /^Cart/ });
  }

  async open(): Promise<void> {
    await this.page.goto('/');
  }

  product(name: string): Locator {
    return this.page.getByRole('article', { name, exact: true });
  }

  async search(text: string): Promise<void> {
    await this.page.getByRole('searchbox', { name: 'Search products' }).fill(text);
    await this.page.getByRole('button', { name: 'Search' }).click();
  }

  async addToCart(name: string): Promise<void> {
    await this.search(name);
    await this.product(name)
      .getByRole('button', { name: /^Add to cart/ })
      .click();
  }
}
