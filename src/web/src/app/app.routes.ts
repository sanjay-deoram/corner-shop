import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { Session } from './auth/session';

export const requireSignIn: CanActivateFn = (_route, state) =>
  inject(Session).user()
    ? true
    : inject(Router).createUrlTree(['/sign-in'], { queryParams: { returnUrl: state.url } });

export const routes: Routes = [
  {
    path: '',
    title: 'Corner Shop',
    loadComponent: () => import('./catalog/catalog-page').then((m) => m.CatalogPage),
  },
  {
    path: 'cart',
    title: 'Your cart | Corner Shop',
    loadComponent: () => import('./cart/cart-page').then((m) => m.CartPage),
  },
  {
    path: 'sign-in',
    title: 'Sign in | Corner Shop',
    loadComponent: () => import('./auth/sign-in-page').then((m) => m.SignInPage),
  },
  {
    path: 'checkout',
    title: 'Checkout | Corner Shop',
    canActivate: [requireSignIn],
    loadComponent: () => import('./checkout/checkout-page').then((m) => m.CheckoutPage),
  },
  {
    path: 'orders/:id',
    title: 'Your order | Corner Shop',
    canActivate: [requireSignIn],
    loadComponent: () => import('./orders/order-page').then((m) => m.OrderPage),
  },
  { path: '**', redirectTo: '' },
];
