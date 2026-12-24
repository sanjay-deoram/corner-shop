import { CurrencyPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import type { CheckoutRequest, Order } from '../api/models';
import { problemCode } from '../api/problem';
import { Cart } from '../cart/cart';
import { PriceSummary } from '../cart/price-summary';
import { quoteFor } from '../cart/quote';

@Component({
  selector: 'app-checkout-page',
  imports: [CurrencyPipe, PriceSummary, RouterLink],
  template: `
    <h1>Checkout</h1>
    @if (cart.isEmpty()) {
      <p>Your cart is empty.</p>
      <a class="button" routerLink="/">Browse products</a>
    } @else {
      <section class="narrow card" aria-label="Payment">
        @if (message()) {
          <p class="error" role="alert">{{ message() }}</p>
        }
        @if (quote.error()) {
          <p class="error" role="alert">We could not work out the price.</p>
          <button type="button" class="secondary" (click)="quote.reload()">Try again</button>
        } @else if (quote.hasValue()) {
          <app-price-summary [price]="quote.value()" />
          <label for="card">Card</label>
          <!-- A real shop embeds the payment provider's own form here, so card numbers never reach our servers. -->
          <select #card id="card">
            <option value="tok_visa">Test card: approved</option>
            <option value="tok_declined">Test card: declined</option>
            <option value="tok_timeout">Test card: bank does not answer</option>
          </select>
          <button type="button" [disabled]="paying()" (click)="pay(quote.value().total, card.value)">
            {{ paying() ? 'Paying…' : 'Pay ' + (quote.value().total | currency) }}
          </button>
        } @else {
          <p role="status">Updating price…</p>
        }
      </section>
    }
  `,
})
export class CheckoutPage {
  protected readonly cart = inject(Cart);
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  protected readonly quote = quoteFor(this.cart);
  protected readonly paying = signal(false);
  protected readonly message = signal('');

  /** Identifies one attempt to buy. Sent again unchanged when we do not know whether the last try worked. */
  private attemptKey = crypto.randomUUID();

  protected async pay(expectedTotal: number, paymentToken: string): Promise<void> {
    // A disabled button is not enough: a second click can arrive before the browser redraws it.
    if (this.paying()) {
      return;
    }

    this.paying.set(true);
    this.message.set('');
    const request: CheckoutRequest = {
      items: this.cart.items(),
      couponCode: this.cart.coupon() || null,
      expectedTotal,
      paymentToken,
    };
    try {
      const order = await firstValueFrom(
        this.http.post<Order>('/api/orders', request, {
          headers: { 'Idempotency-Key': this.attemptKey },
        }),
      );
      await this.router.navigate(['/orders', order.id]);
      this.cart.clear();
    } catch (error) {
      this.explain(problemCode(error));
    } finally {
      this.paying.set(false);
    }
  }

  private explain(code: string | undefined): void {
    switch (code) {
      case 'payment_declined':
        this.message.set('Your payment was declined. You have not been charged. Try another card.');
        break;
      case 'out_of_stock':
        this.message.set('Something in your cart just sold out. Change your cart and try again.');
        break;
      case 'price_changed':
        this.message.set('The price has changed. Check the new total before you pay.');
        this.quote.reload();
        break;
      default:
        // No clear answer, so the order may exist. Keep the same key: trying again cannot charge twice.
        this.message.set('We could not confirm your order. Try again: you will not be charged twice.');
        return;
    }

    // The shop gave a definite "no", so the next try is a new attempt.
    this.attemptKey = crypto.randomUUID();
  }
}
