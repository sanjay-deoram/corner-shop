import { Service, computed, effect, signal } from '@angular/core';
import type { CartItem, Product } from '../api/models';

export interface CartLine {
  productId: string;
  name: string;
  quantity: number;
}

interface SavedCart {
  lines: CartLine[];
  coupon: string;
}

export const MAX_QUANTITY = 10;
export const CART_STORAGE_KEY = 'corner-shop.cart.v1';

/** What the visitor wants to buy. Lives in the browser, holds no prices: only the API decides those. */
@Service()
export class Cart {
  private readonly state = signal<SavedCart>(load());

  readonly lines = computed(() => this.state().lines);
  readonly coupon = computed(() => this.state().coupon);
  readonly itemCount = computed(() => this.lines().reduce((sum, line) => sum + line.quantity, 0));
  readonly isEmpty = computed(() => this.lines().length === 0);
  readonly items = computed<CartItem[]>(() =>
    this.lines().map(({ productId, quantity }) => ({ productId, quantity })),
  );

  constructor() {
    effect(() => localStorage.setItem(CART_STORAGE_KEY, JSON.stringify(this.state())));
  }

  add(product: Pick<Product, 'id' | 'name'>): void {
    const existing = this.lines().find((line) => line.productId === product.id);
    if (existing) {
      this.setQuantity(product.id, existing.quantity + 1);
    } else {
      this.setLines([...this.lines(), { productId: product.id, name: product.name, quantity: 1 }]);
    }
  }

  setQuantity(productId: string, quantity: number): void {
    const allowed = Math.min(Math.max(quantity, 1), MAX_QUANTITY);
    this.setLines(
      this.lines().map((line) => (line.productId === productId ? { ...line, quantity: allowed } : line)),
    );
  }

  remove(productId: string): void {
    this.setLines(this.lines().filter((line) => line.productId !== productId));
  }

  setCoupon(code: string): void {
    this.state.update((state) => ({ ...state, coupon: code.trim() }));
  }

  clear(): void {
    this.state.set({ lines: [], coupon: '' });
  }

  private setLines(lines: CartLine[]): void {
    this.state.update((state) => ({ ...state, lines }));
  }
}

// Saved carts come from the visitor's browser: possibly old, hand-edited or cut short.
// A bad one must cost them their cart, not the whole page.
function load(): SavedCart {
  const empty: SavedCart = { lines: [], coupon: '' };
  try {
    const saved = JSON.parse(localStorage.getItem(CART_STORAGE_KEY) ?? 'null');
    return Array.isArray(saved?.lines) && saved.lines.every(isCartLine)
      ? { lines: saved.lines, coupon: typeof saved.coupon === 'string' ? saved.coupon : '' }
      : empty;
  } catch {
    return empty;
  }
}

function isCartLine(value: unknown): value is CartLine {
  const line = value as CartLine | null;
  return (
    typeof line?.productId === 'string' &&
    typeof line.name === 'string' &&
    Number.isInteger(line.quantity) &&
    line.quantity >= 1 &&
    line.quantity <= MAX_QUANTITY
  );
}
