import { HttpClient } from '@angular/common/http';
import { Service, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { CurrentUser } from '../api/models';

/** Who is signed in. The session itself is an HttpOnly cookie that JavaScript cannot read. */
@Service()
export class Session {
  private readonly http = inject(HttpClient);
  private readonly currentUser = signal<CurrentUser | null>(null);

  readonly user = this.currentUser.asReadonly();

  async restore(): Promise<void> {
    try {
      this.currentUser.set(await firstValueFrom(this.http.get<CurrentUser>('/api/auth/me')));
    } catch {
      this.currentUser.set(null); // Not signed in. Browsing must keep working either way.
    }
  }

  signIn(email: string, password: string): Promise<void> {
    return this.authenticate('/api/auth/login', email, password);
  }

  register(email: string, password: string): Promise<void> {
    return this.authenticate('/api/auth/register', email, password);
  }

  async signOut(): Promise<void> {
    await firstValueFrom(this.http.post('/api/auth/logout', null));
    this.currentUser.set(null);
  }

  private async authenticate(url: string, email: string, password: string): Promise<void> {
    this.currentUser.set(await firstValueFrom(this.http.post<CurrentUser>(url, { email, password })));
  }
}
