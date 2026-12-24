import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import type { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import type { Price, Product } from '../app/api/models';

/** Renders a page the way the app does, with a fake network that the test answers by hand. */
export async function renderPage<T>(page: Type<T>, inputs: Record<string, unknown> = {}) {
  await render(page, {
    inputs: inputs as never,
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([{ path: '**', children: [] }]),
    ],
  });
  return { user: userEvent.setup(), http: TestBed.inject(HttpTestingController) };
}

export function aProduct(overrides: Partial<Product> = {}): Product {
  return { id: 'mug', name: 'Stoneware Mug', category: 'Kitchen', price: 14.5, stock: 8, ...overrides };
}

export function aPrice(overrides: Partial<Price> = {}): Price {
  return {
    subtotal: 60,
    discount: 0,
    shipping: 0,
    tax: 4.8,
    total: 64.8,
    couponStatus: 'NotProvided',
    ...overrides,
  };
}
