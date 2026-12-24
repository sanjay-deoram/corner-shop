import { Component, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { problemCode } from '../api/problem';
import { Session } from './session';

@Component({
  selector: 'app-sign-in-page',
  template: `
    <section class="narrow">
      <h1>{{ creating() ? 'Create an account' : 'Sign in' }}</h1>
      <form (submit)="submit($event, email.value, password.value)">
        <label for="email">Email</label>
        <input #email id="email" type="email" autocomplete="email" required />

        <label for="password">Password</label>
        <input
          #password
          id="password"
          type="password"
          required
          [attr.minlength]="creating() ? 12 : null"
          [autocomplete]="creating() ? 'new-password' : 'current-password'"
        />
        @if (creating()) {
          <p class="hint">At least 12 characters.</p>
        }
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        <button type="submit" [disabled]="busy()">{{ creating() ? 'Create account' : 'Sign in' }}</button>
      </form>
      <button type="button" class="link" (click)="toggle()">
        {{ creating() ? 'I already have an account' : 'New here? Create an account' }}
      </button>
    </section>
  `,
})
export class SignInPage {
  private readonly session = inject(Session);
  private readonly router = inject(Router);

  /** Filled from ?returnUrl= in the address. */
  readonly returnUrl = input<string>();

  protected readonly creating = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected toggle(): void {
    this.creating.update((creating) => !creating);
    this.error.set('');
  }

  protected async submit(event: Event, email: string, password: string): Promise<void> {
    event.preventDefault();
    this.busy.set(true);
    this.error.set('');
    try {
      await (this.creating() ? this.session.register(email, password) : this.session.signIn(email, password));
      await this.router.navigateByUrl(this.returnUrl() ?? '/');
    } catch (error) {
      this.error.set(messageFor(problemCode(error)));
    } finally {
      this.busy.set(false);
    }
  }
}

function messageFor(code: string | undefined): string {
  switch (code) {
    case 'invalid_credentials':
      return 'Email or password is incorrect.';
    case 'email_taken':
      return 'An account with this email already exists. Sign in instead.';
    default:
      return 'Something went wrong. Please try again.';
  }
}
