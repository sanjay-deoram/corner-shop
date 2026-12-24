import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { Session } from './auth/session';
import { Cart } from './cart/cart';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterOutlet],
  template: `
    <header class="site-header">
      <a class="brand" routerLink="/">Corner Shop</a>
      <nav aria-label="Main">
        @if (session.user(); as user) {
          <span class="muted account">{{ user.email }}</span>
          <button type="button" class="link" (click)="signOut()">Sign out</button>
        } @else {
          <a routerLink="/sign-in">Sign in</a>
        }
        <a routerLink="/cart">Cart ({{ cart.itemCount() }})</a>
      </nav>
    </header>
    <main><router-outlet /></main>
  `,
})
export class App {
  protected readonly session = inject(Session);
  protected readonly cart = inject(Cart);
  private readonly router = inject(Router);

  protected async signOut(): Promise<void> {
    await this.session.signOut();
    await this.router.navigateByUrl('/');
  }
}
