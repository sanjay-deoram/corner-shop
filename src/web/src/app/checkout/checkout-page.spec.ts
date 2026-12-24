import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { screen } from '@testing-library/angular';
import { aPrice, aProduct, renderPage } from '../../testing/render-page';
import { Cart } from '../cart/cart';
import { CheckoutPage } from './checkout-page';

describe('CheckoutPage', () => {
  beforeEach(() => localStorage.clear());

  it('sends one order when the button is double-clicked', async () => {
    const { user, http } = await openCheckout();

    await user.dblClick(payButton());

    expect(http.match('/api/orders')).toHaveLength(1);
  });

  it('sends the total the customer saw', async () => {
    const { user, http } = await openCheckout();

    await user.click(payButton());

    expect(http.expectOne('/api/orders').request.body).toEqual({
      items: [{ productId: 'mug', quantity: 1 }],
      couponCode: null,
      expectedTotal: 64.8,
      paymentToken: 'tok_visa',
    });
  });

  it('empties the cart and shows the order after paying', async () => {
    const { user, http } = await openCheckout();

    await user.click(payButton());
    http.expectOne('/api/orders').flush({ id: 'order-1' });

    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/orders/order-1'));
    await vi.waitFor(() => expect(TestBed.inject(Cart).isEmpty()).toBe(true));
  });

  it('keeps the same key when the connection drops, so the retry cannot charge twice', async () => {
    const { user, http } = await openCheckout();
    await user.click(payButton());
    const first = http.expectOne('/api/orders');

    first.error(new ProgressEvent('error'));
    expect((await screen.findByRole('alert')).textContent).toContain('you will not be charged twice');
    await user.click(payButton());

    expect(keyOf(http.expectOne('/api/orders'))).toBe(keyOf(first));
    expect(TestBed.inject(Cart).isEmpty()).toBe(false);
  });

  it('uses a new key after a declined card, so the next card is really tried', async () => {
    const { user, http } = await openCheckout();
    await user.click(payButton());
    const first = http.expectOne('/api/orders');

    refuse(first, 402, 'payment_declined');
    expect((await screen.findByRole('alert')).textContent).toContain('declined');
    await user.click(payButton());

    expect(keyOf(http.expectOne('/api/orders'))).not.toBe(keyOf(first));
  });

  it('fetches the new price when it changed and does not pay it unasked', async () => {
    const { user, http } = await openCheckout();
    await user.click(payButton());

    refuse(http.expectOne('/api/orders'), 409, 'price_changed');
    await answerQuote(http, 75.6);

    expect(await screen.findByRole('button', { name: 'Pay $75.60' })).toBeTruthy();
    http.expectNone('/api/orders');
  });
});

async function openCheckout() {
  const page = await renderPage(CheckoutPage);
  TestBed.inject(Cart).add(aProduct());
  await answerQuote(page.http, 64.8);
  await screen.findByRole('button', { name: 'Pay $64.80' });
  return page;
}

async function answerQuote(http: HttpTestingController, total: number): Promise<void> {
  await vi.waitFor(() => http.expectOne('/api/cart/quote').flush(aPrice({ total })));
}

const payButton = () => screen.getByRole('button', { name: /^Pay \$/ });
const keyOf = (request: TestRequest) => request.request.headers.get('Idempotency-Key');
const refuse = (request: TestRequest, status: number, code: string) =>
  request.flush({ code }, { status, statusText: 'Refused' });
