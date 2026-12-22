import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface User { token: string; userId: number; name: string; email: string; role: 'Customer' | 'Admin' }

export const auth: HttpInterceptorFn = (req, next) => {
  const u = JSON.parse(sessionStorage.getItem('user') ?? 'null');
  return next(u ? req.clone({ setHeaders: { Authorization: `Bearer ${u.token}` } }) : req);
};

@Injectable({ providedIn: 'root' })
export class Api {
  private http = inject(HttpClient);
  user = signal<User | null>(JSON.parse(sessionStorage.getItem('user') ?? 'null'));
  message = signal('');
  busy = signal(false);

  get<T = any>(url: string) { return firstValueFrom(this.http.get<T>('/api/' + url)); }
  post<T = any>(url: string, body: unknown = {}) { return firstValueFrom(this.http.post<T>('/api/' + url, body)); }
  del(url: string) { return firstValueFrom(this.http.delete('/api/' + url)); }

  async run(job: () => Promise<unknown>, done = '') {
    this.busy.set(true);
    this.message.set('');
    try { await job(); this.say(done); }
    catch (e: any) {
      if (e.status === 401 && this.user()) this.signOut();
      this.say(typeof e.error === 'string' && e.error.length < 200 ? e.error : 'That didn’t work. Check the services are running and try again.');
    } finally { this.busy.set(false); }
  }
  say(text: string) { this.message.set(text); if (text) setTimeout(() => this.message.set(''), 4000); }
  signIn(u: User) { sessionStorage.setItem('user', JSON.stringify(u)); this.user.set(u); }
  signOut() { sessionStorage.clear(); location.assign('/'); }
}
