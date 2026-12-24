import { randomUUID } from 'node:crypto';
import { expect, type APIRequestContext } from '@playwright/test';

export interface Product {
  id: string;
  name: string;
  category: string;
  price: number;
  stock: number;
}

/**
 * Prepares data through the shop's own admin API. Every test makes the products it needs, so no two
 * tests compete for the same stock and none depends on what is already in the database.
 */
export class ShopAdmin {
  constructor(private readonly request: APIRequestContext) {}

  async createProduct(details: Partial<Omit<Product, 'id'>> = {}): Promise<Product> {
    const data = {
      name: `E2E ${randomUUID().slice(0, 13)}`,
      category: 'Home',
      price: 30,
      stock: 10,
      ...details,
    };
    const response = await this.request.post('/api/admin/products', { data });
    expect(response.status(), await response.text()).toBe(201);
    return response.json();
  }

  async change(product: Product, changes: Partial<Omit<Product, 'id'>>): Promise<void> {
    const response = await this.request.put(`/api/admin/products/${product.id}`, {
      data: { ...product, ...changes },
    });
    expect(response.status(), await response.text()).toBe(200);
  }

  async stockOf(product: Product): Promise<number> {
    const response = await this.request.get(`/api/products/${product.id}`);
    return ((await response.json()) as Product).stock;
  }
}
