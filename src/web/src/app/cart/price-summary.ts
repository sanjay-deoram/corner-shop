import { CurrencyPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import type { Price } from '../api/models';

@Component({
  selector: 'app-price-summary',
  imports: [CurrencyPipe],
  template: `
    <dl class="summary">
      <dt>Subtotal</dt>
      <dd>{{ price().subtotal | currency }}</dd>
      @if (price().discount > 0) {
        <dt>Discount</dt>
        <dd>−{{ price().discount | currency }}</dd>
      }
      <dt>Shipping</dt>
      <dd>{{ price().shipping === 0 ? 'Free' : (price().shipping | currency) }}</dd>
      <dt>Tax</dt>
      <dd>{{ price().tax | currency }}</dd>
      <dt class="total">Total</dt>
      <dd class="total" data-testid="total">{{ price().total | currency }}</dd>
    </dl>
  `,
})
export class PriceSummary {
  readonly price = input.required<Price>();
}
