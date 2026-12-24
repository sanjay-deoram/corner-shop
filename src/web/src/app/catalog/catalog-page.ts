import { CurrencyPipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { Product, ProductPage } from '../api/models';
import { Cart } from '../cart/cart';

const PAGE_SIZE = 12;
const HIGHEST_PAGE_THE_API_ACCEPTS = 10_000;

@Component({
  selector: 'app-catalog-page',
  imports: [CurrencyPipe, RouterLink],
  template: `
    <h1>Good things for everyday</h1>
    <form class="search" role="search" (submit)="search($event, box.value)">
      <label class="visually-hidden" for="search">Search products</label>
      <input
        #box
        id="search"
        type="search"
        placeholder="Search products"
        maxlength="100"
        [value]="q() ?? ''"
      />
      <button type="submit">Search</button>
    </form>

    @if (products.error()) {
      <div class="notice" role="alert">
        <p>We could not load the products.</p>
        <button type="button" (click)="products.reload()">Try again</button>
      </div>
    } @else if (products.hasValue()) {
      <p class="muted" role="status">{{ products.value().totalItems }} products</p>
      @if (pageIsGone()) {
        <div class="notice">
          <p>This page does not exist any more.</p>
          <a [routerLink]="[]" [queryParams]="{ page: null }" queryParamsHandling="merge"
            >Go to the first page</a
          >
        </div>
      } @else if (products.value().totalItems === 0) {
        <p class="notice">
          {{ q() ? 'Nothing matches "' + q() + '". Try a shorter word.' : 'There are no products yet.' }}
        </p>
      }
      <ul class="products">
        @for (product of products.value().items; track product.id) {
          <li>
            <article [attr.aria-labelledby]="'name-' + product.id">
              <span class="swatch" [attr.data-category]="product.category" aria-hidden="true">{{
                product.name.charAt(0)
              }}</span>
              <h2 [id]="'name-' + product.id">{{ product.name }}</h2>
              <p class="price">{{ product.price | currency }}</p>
              @if (product.stock === 0) {
                <p class="muted">Sold out</p>
              } @else {
                <button
                  type="button"
                  [attr.aria-label]="'Add to cart: ' + product.name"
                  (click)="add(product)"
                >
                  Add to cart
                </button>
              }
            </article>
          </li>
        }
      </ul>
      @if (lastPage() > 1 && !pageIsGone()) {
        <nav class="pages" aria-label="Pages">
          @if (pageNumber() > 1) {
            <a [routerLink]="[]" [queryParams]="{ page: pageNumber() - 1 }" queryParamsHandling="merge"
              >Previous</a
            >
          }
          <span>Page {{ pageNumber() }} of {{ lastPage() }}</span>
          @if (pageNumber() < lastPage()) {
            <a [routerLink]="[]" [queryParams]="{ page: pageNumber() + 1 }" queryParamsHandling="merge"
              >Next</a
            >
          }
        </nav>
      }
    } @else {
      <p role="status">Loading products…</p>
    }

    <p class="toast" role="status" [class.visible]="added()">{{ added() }}</p>
  `,
})
export class CatalogPage {
  private readonly cart = inject(Cart);
  private readonly router = inject(Router);

  /** ?q= and ?page= in the address, so searches can be bookmarked, shared and reloaded. */
  readonly q = input<string>();
  readonly page = input(1, { transform: (value: unknown) => numberAttribute(value, 1) });

  protected readonly pageNumber = computed(() =>
    Math.min(Math.max(1, Math.trunc(this.page())), HIGHEST_PAGE_THE_API_ACCEPTS),
  );
  protected readonly products = httpResource<ProductPage>(() => ({
    url: '/api/products',
    params: { search: this.q() ?? '', page: this.pageNumber(), pageSize: PAGE_SIZE },
  }));
  protected readonly lastPage = computed(() =>
    this.products.hasValue() ? Math.ceil(this.products.value().totalItems / PAGE_SIZE) : 1,
  );
  /** Old bookmarks and shared links can point past the last page. That is not the same as "nothing found". */
  protected readonly pageIsGone = computed(
    () =>
      this.products.hasValue() &&
      this.products.value().items.length === 0 &&
      this.products.value().totalItems > 0,
  );
  protected readonly added = signal('');

  protected search(event: Event, text: string): void {
    event.preventDefault();
    // A new search starts on page 1. Staying on page 3 of the old results would often look empty.
    void this.router.navigate(['/'], { queryParams: { q: text.trim() || null } });
  }

  protected add(product: Product): void {
    this.cart.add(product);
    this.added.set(`${product.name} added to your cart.`);
  }
}
