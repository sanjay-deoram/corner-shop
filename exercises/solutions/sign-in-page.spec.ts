import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { screen } from '@testing-library/angular';
import { renderPage } from '../../testing/render-page';
import { SignInPage } from './sign-in-page';

type Page = Awaited<ReturnType<typeof renderPage>>;

describe('SignInPage', () => {
  it('signs in and returns to where the customer came from', async () => {
    const page = await renderPage(SignInPage, { returnUrl: '/checkout' });

    await submit(page, 'Sign in');
    const request = page.http.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ email: 'ada@example.test', password: 'correct-horse-battery' });
    request.flush({ id: 'u1', email: 'ada@example.test' });

    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/checkout'));
  });

  it.each([
    ['wrong details', 401, { code: 'invalid_credentials' }, 'Email or password is incorrect.'],
    ['a server that is down', 503, null, 'Something went wrong. Please try again.'],
  ])('explains %s and lets the customer try again', async (_case, status, body, message) => {
    const page = await renderPage(SignInPage);

    await submit(page, 'Sign in');
    page.http.expectOne('/api/auth/login').flush(body, { status, statusText: 'Failed' });

    expect((await screen.findByRole('alert')).textContent).toBe(message);
    expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Sign in' }).disabled).toBe(false);
  });

  it('suggests signing in when the email already has an account', async () => {
    const page = await renderPage(SignInPage);
    await page.user.click(screen.getByRole('button', { name: 'New here? Create an account' }));

    await submit(page, 'Create account');
    page.http
      .expectOne('/api/auth/register')
      .flush({ code: 'email_taken' }, { status: 409, statusText: 'Conflict' });

    expect((await screen.findByRole('alert')).textContent).toContain('Sign in instead');
  });

  it('removes the old message when switching between signing in and creating an account', async () => {
    const page = await renderPage(SignInPage);
    await submit(page, 'Sign in');
    page.http
      .expectOne('/api/auth/login')
      .flush({ code: 'invalid_credentials' }, { status: 401, statusText: 'Unauthorized' });
    await screen.findByRole('alert');

    await page.user.click(screen.getByRole('button', { name: 'New here? Create an account' }));

    expect(screen.queryByRole('alert')).toBeNull();
    expect(screen.getByRole('heading', { name: 'Create an account' })).toBeTruthy();
  });
});

async function submit({ user }: Page, button: string): Promise<void> {
  await user.type(screen.getByLabelText('Email'), 'ada@example.test');
  await user.type(screen.getByLabelText('Password'), 'correct-horse-battery');
  await user.click(screen.getByRole('button', { name: button }));
}
