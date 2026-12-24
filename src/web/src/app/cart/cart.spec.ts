import { TestBed } from '@angular/core/testing';
import { CART_STORAGE_KEY, Cart } from './cart';

const mug = { id: 'mug', name: 'Stoneware Mug' };
const lamp = { id: 'lamp', name: 'Desk Lamp' };

describe('Cart', () => {
  beforeEach(() => localStorage.clear());

  it('counts items, not lines', () => {
    const cart = TestBed.inject(Cart);

    cart.add(mug);
    cart.add(mug);
    cart.add(lamp);

    expect(cart.itemCount()).toBe(3);
    expect(cart.lines()).toHaveLength(2);
  });

  it('stops at 10 of one product', () => {
    const cart = TestBed.inject(Cart);

    for (let i = 0; i < 11; i++) {
      cart.add(mug);
    }

    expect(cart.lines()[0].quantity).toBe(10);
  });

  it.each([
    { asked: 0, got: 1 },
    { asked: 1, got: 1 },
    { asked: 10, got: 10 },
    { asked: 11, got: 10 },
  ])('setting the quantity to $asked gives $got', ({ asked, got }) => {
    const cart = TestBed.inject(Cart);
    cart.add(mug);

    cart.setQuantity('mug', asked);

    expect(cart.lines()[0].quantity).toBe(got);
  });

  it('removes only the chosen product', () => {
    const cart = TestBed.inject(Cart);
    cart.add(mug);
    cart.add(lamp);

    cart.remove('mug');

    expect(cart.lines().map((line) => line.productId)).toEqual(['lamp']);
  });

  it('is still there after the page reloads', () => {
    const before = TestBed.inject(Cart);
    before.add(mug);
    before.setCoupon(' SAVE10 ');
    TestBed.tick(); // lets the effect that saves the cart run

    const after = reloadPage();

    expect(after.lines()).toEqual([{ productId: 'mug', name: 'Stoneware Mug', quantity: 1 }]);
    expect(after.coupon()).toBe('SAVE10');
  });

  it.each([
    ['cut-off JSON', '{"lines":[{"produ'],
    ['the wrong shape', '{"lines":"mug"}'],
    ['a line without a quantity', '{"lines":[{"productId":"mug","name":"Mug"}]}'],
    ['a quantity over the limit', '{"lines":[{"productId":"mug","name":"Mug","quantity":999}]}'],
    ['null', 'null'],
  ])('starts empty when the saved cart is %s', (_description, saved) => {
    localStorage.setItem(CART_STORAGE_KEY, saved);

    expect(TestBed.inject(Cart).isEmpty()).toBe(true);
  });
});

function reloadPage(): Cart {
  TestBed.resetTestingModule();
  return TestBed.inject(Cart);
}
