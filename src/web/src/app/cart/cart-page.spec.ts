import { TestBed } from '@angular/core/testing';
import { screen } from '@testing-library/angular';
import { aPrice, aProduct, renderPage } from '../../testing/render-page';
import type { CouponStatus } from '../api/models';
import { Cart } from './cart';
import { CartPage } from './cart-page';

describe('CartPage', () => {
  beforeEach(() => localStorage.clear());

  it('says so when the cart is empty and does not ask for a price', async () => {
    const { http } = await renderPage(CartPage);

    expect(screen.getByText('Your cart is empty.')).toBeTruthy();
    http.expectNone('/api/cart/quote');
  });

  it('asks for a new price when the quantity changes', async () => {
    const { user, http } = await renderPage(CartPage);
    TestBed.inject(Cart).add(aProduct());
    await vi.waitFor(() => http.expectOne('/api/cart/quote').flush(aPrice({ total: 21.65 })));
    expect((await screen.findByTestId('total')).textContent).toBe('$21.65');

    await user.click(screen.getByRole('button', { name: 'One more Stoneware Mug' }));

    const quote = await vi.waitFor(() => http.expectOne('/api/cart/quote'));
    expect(quote.request.body.items).toEqual([{ productId: 'mug', quantity: 2 }]);
    quote.flush(aPrice({ total: 37.31 }));
    expect((await screen.findByTestId('total')).textContent).toBe('$37.31');
  });

  it.each<[CouponStatus, string]>([
    ['Applied', 'Coupon applied.'],
    ['Unknown', 'We do not recognise this code.'],
    ['Expired', 'This coupon has expired.'],
    ['MinimumNotMet', 'Your cart is below the minimum for this coupon.'],
  ])('explains a coupon that comes back as %s', async (couponStatus, message) => {
    const { http } = await renderPage(CartPage);
    TestBed.inject(Cart).add(aProduct());

    await vi.waitFor(() => http.expectOne('/api/cart/quote').flush(aPrice({ couponStatus })));

    expect(await screen.findByText(message)).toBeTruthy();
  });
});
