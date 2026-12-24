import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { Session } from './auth/session';

describe('routes', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes)],
    });
  });

  it.each(['/checkout', '/orders/42'])(
    '%s sends visitors to sign in and remembers where they were',
    async (url) => {
      await RouterTestingHarness.create(url);

      expect(TestBed.inject(Router).url).toBe(`/sign-in?returnUrl=${encodeURIComponent(url)}`);
    },
  );

  it('lets signed-in customers reach the checkout', async () => {
    const restored = TestBed.inject(Session).restore();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/auth/me')
      .flush({ id: 'u1', email: 'ada@example.test' });
    await restored;

    await RouterTestingHarness.create('/checkout');

    expect(TestBed.inject(Router).url).toBe('/checkout');
  });
});
