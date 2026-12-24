import { httpResource } from '@angular/common/http';
import type { Price } from '../api/models';
import type { Cart } from './cart';

/** Asks the API for the price again whenever the cart or coupon changes. */
export function quoteFor(cart: Cart) {
  return httpResource<Price>(() =>
    cart.isEmpty()
      ? undefined
      : {
          url: '/api/cart/quote',
          method: 'POST',
          body: { items: cart.items(), couponCode: cart.coupon() || null },
        },
  );
}
