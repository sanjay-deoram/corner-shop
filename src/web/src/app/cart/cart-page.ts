import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { CouponStatus } from '../api/models';
import { Cart, MAX_QUANTITY } from './cart';
import { PriceSummary } from './price-summary';
import { quoteFor } from './quote';

const COUPON_MESSAGES: Record<CouponStatus, string> = {
  NotProvided: '',
  Applied: 'Coupon applied.',
  Unknown: 'We do not recognise this code.',
  Expired: 'This coupon has expired.',
  MinimumNotMet: 'Your cart is below the minimum for this coupon.',
};

@Component({
  selector: 'app-cart-page',
  imports: [PriceSummary, RouterLink],
  template: `
    <h1>Your cart</h1>
    @if (cart.isEmpty()) {
      <p>Your cart is empty.</p>
      <a class="button" routerLink="/">Browse products</a>
    } @else {
      <div class="columns">
        <ul class="lines">
          @for (line of cart.lines(); track line.productId) {
            <li [attr.aria-label]="line.name">
              <span class="name">{{ line.name }}</span>
              <span class="stepper">
                <button
                  type="button"
                  [attr.aria-label]="'One less ' + line.name"
                  [disabled]="line.quantity === 1"
                  (click)="cart.setQuantity(line.productId, line.quantity - 1)"
                >
                  −
                </button>
                <span data-testid="quantity">{{ line.quantity }}</span>
                <button
                  type="button"
                  [attr.aria-label]="'One more ' + line.name"
                  [disabled]="line.quantity === max"
                  (click)="cart.setQuantity(line.productId, line.quantity + 1)"
                >
                  +
                </button>
              </span>
              <button
                type="button"
                class="link"
                [attr.aria-label]="'Remove ' + line.name"
                (click)="cart.remove(line.productId)"
              >
                Remove
              </button>
            </li>
          }
        </ul>

        <section class="card" aria-label="Order summary">
          <form class="coupon" (submit)="applyCoupon($event, code.value)">
            <label for="coupon">Coupon code</label>
            <input #code id="coupon" maxlength="30" autocomplete="off" [value]="cart.coupon()" />
            <button type="submit" class="secondary">Apply</button>
          </form>
          @if (couponMessage()) {
            <p class="hint" role="status">{{ couponMessage() }}</p>
          }
          @if (quote.error()) {
            <div role="alert">
              <p class="error">We could not work out the price.</p>
              <button type="button" class="secondary" (click)="quote.reload()">Try again</button>
            </div>
          } @else if (quote.hasValue()) {
            <app-price-summary [price]="quote.value()" />
            <a class="button" routerLink="/checkout">Go to checkout</a>
          } @else {
            <p role="status">Updating price…</p>
          }
        </section>
      </div>
    }
  `,
})
export class CartPage {
  protected readonly cart = inject(Cart);
  protected readonly quote = quoteFor(this.cart);
  protected readonly max = MAX_QUANTITY;
  protected readonly couponMessage = computed(() =>
    this.quote.hasValue() ? COUPON_MESSAGES[this.quote.value().couponStatus] : '',
  );

  protected applyCoupon(event: Event, code: string): void {
    event.preventDefault();
    this.cart.setCoupon(code);
  }
}
