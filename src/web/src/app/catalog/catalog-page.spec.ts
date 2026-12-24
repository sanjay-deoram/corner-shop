import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { screen } from '@testing-library/angular';
import { aProduct, renderPage } from '../../testing/render-page';
import type { Product } from '../api/models';
import { Cart } from '../cart/cart';
import { CatalogPage } from './catalog-page';

const isProductRequest = (request: { url: string }) => request.url === '/api/products';
const pageOf = (...items: Product[]) => ({ items, page: 1, pageSize: 12, totalItems: items.length });

describe('CatalogPage', () => {
  beforeEach(() => localStorage.clear());

  it('shows that it is loading, then the products', async () => {
    const { http } = await renderPage(CatalogPage);
    expect(screen.getByText('Loading products…')).toBeTruthy();

    http.expectOne(isProductRequest).flush(pageOf(aProduct()));

    expect(await screen.findByRole('heading', { name: 'Stoneware Mug' })).toBeTruthy();
    expect(screen.getByText('$14.50')).toBeTruthy();
    expect(screen.queryByText('Loading products…')).toBeNull();
  });

  it('offers to try again when loading fails, and recovers', async () => {
    const { user, http } = await renderPage(CatalogPage);
    http.expectOne(isProductRequest).flush(null, { status: 503, statusText: 'Unavailable' });

    await user.click(await screen.findByRole('button', { name: 'Try again' }));
    http.expectOne(isProductRequest).flush(pageOf(aProduct()));

    expect(await screen.findByRole('heading', { name: 'Stoneware Mug' })).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('explains an empty search result', async () => {
    const { http } = await renderPage(CatalogPage, { q: 'zebra' });

    http.expectOne(isProductRequest).flush(pageOf());

    expect(await screen.findByText('Nothing matches "zebra". Try a shorter word.')).toBeTruthy();
  });

  it('leads back to the first page when the page in the address no longer exists', async () => {
    const { user, http } = await renderPage(CatalogPage, { q: 'mug', page: '9' });
    await TestBed.inject(Router).navigateByUrl('/?q=mug&page=9');
    http.expectOne(isProductRequest).flush({ items: [], page: 9, pageSize: 12, totalItems: 16 });

    await user.click(await screen.findByRole('link', { name: 'Go to the first page' }));

    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/?q=mug'));
    expect(screen.queryByText(/Nothing matches/)).toBeNull();
    expect(screen.queryByText('Page 9 of 2')).toBeNull();
  });

  it('does not blame a search when the shop has no products yet', async () => {
    const { http } = await renderPage(CatalogPage);

    http.expectOne(isProductRequest).flush(pageOf());

    expect(await screen.findByText('There are no products yet.')).toBeTruthy();
    expect(screen.queryByText(/Nothing matches/)).toBeNull();
  });

  it('does not sell what is sold out', async () => {
    const { http } = await renderPage(CatalogPage);

    http.expectOne(isProductRequest).flush(pageOf(aProduct({ stock: 0 })));

    expect(await screen.findByText('Sold out')).toBeTruthy();
    expect(screen.queryByRole('button', { name: /Add to cart/ })).toBeNull();
  });

  it('adds a product to the cart and says so', async () => {
    const { user, http } = await renderPage(CatalogPage);
    http.expectOne(isProductRequest).flush(pageOf(aProduct()));

    await user.click(await screen.findByRole('button', { name: 'Add to cart: Stoneware Mug' }));

    expect(TestBed.inject(Cart).itemCount()).toBe(1);
    expect(await screen.findByText('Stoneware Mug added to your cart.')).toBeTruthy();
  });

  it('goes back to page 1 for a new search', async () => {
    const { user, http } = await renderPage(CatalogPage, { q: 'mug', page: '3' });
    expect(http.expectOne(isProductRequest).request.params.get('page')).toBe('3');

    const box = screen.getByRole('searchbox', { name: 'Search products' });
    await user.clear(box);
    await user.type(box, ' lamp {Enter}');

    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/?q=lamp'));
  });

  it('never asks for a page number the API refuses', async () => {
    const { http } = await renderPage(CatalogPage, { page: '99999' });

    expect(http.expectOne(isProductRequest).request.params.get('page')).toBe('10000');
  });

  it.each(['abc', '0', '-2'])('treats ?page=%s as page 1', async (page) => {
    const { http } = await renderPage(CatalogPage, { page });

    expect(http.expectOne(isProductRequest).request.params.get('page')).toBe('1');
  });
});
