import { CurrencyPipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Order } from '../api/models';
import { problemCode } from '../api/problem';

@Component({
  selector: 'app-order-page',
  imports: [CurrencyPipe, RouterLink],
  template: `
    @if (order.error()) {
      <h1>{{ notFound() ? 'We could not find this order' : 'Something went wrong' }}</h1>
      <a class="button" routerLink="/">Back to the shop</a>
    } @else if (order.hasValue()) {
      <section class="narrow">
        @switch (order.value().status) {
          @case ('Paid') {
            <h1>Thank you for your order</h1>
            <p>Your payment went through.</p>
          }
          @case ('PaymentFailed') {
            <h1>This order was not paid</h1>
            <p>You have not been charged.</p>
          }
          @default {
            <h1>We are confirming your payment</h1>
            <p>Your bank has not answered yet. Please do not order again: we will email you.</p>
          }
        }
        <ul class="lines">
          @for (line of order.value().lines; track line.productId) {
            <li>
              <span class="name">{{ line.quantity }} × {{ line.productName }}</span>
              <span>{{ line.unitPrice * line.quantity | currency }}</span>
            </li>
          }
        </ul>
        <p>
          Total <strong data-testid="total">{{ order.value().total | currency }}</strong>
        </p>
        <a class="button" routerLink="/">Keep shopping</a>
      </section>
    } @else {
      <p role="status">Loading your order…</p>
    }
  `,
})
export class OrderPage {
  readonly id = input.required<string>();

  protected readonly order = httpResource<Order>(() => `/api/orders/${this.id()}`);

  protected notFound(): boolean {
    return problemCode(this.order.error()) === 'order_not_found';
  }
}
