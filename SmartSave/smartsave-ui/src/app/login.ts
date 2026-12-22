import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api, User } from './api';

@Component({ imports: [FormsModule], template: `
<div class="grid">
  <div class="card"><h1 class="big">Save a little. Watch it grow.</h1><p>Your account, goals and loans in one place.</p></div>
  <form class="panel" (ngSubmit)="submit()">
    <h2>{{ joining ? 'Create your account' : 'Sign in' }}</h2>
    @if (joining) { <input name="name" [(ngModel)]="name" placeholder="Full name" aria-label="Full name" required> }
    <input name="email" type="email" [(ngModel)]="email" placeholder="Email" aria-label="Email" required>
    <input name="password" type="password" [(ngModel)]="password" placeholder="Password" aria-label="Password" required>
    <button [disabled]="api.busy()">{{ joining ? 'Create account' : 'Sign in' }}</button>
    <button type="button" class="alt" (click)="joining = !joining">{{ joining ? 'I have an account' : 'I’m new here' }}</button>
  </form>
</div>` })
export class Login {
  api = inject(Api); router = inject(Router);
  joining = false; name = ''; email = ''; password = '';
  submit() {
    this.api.run(async () => {
      const { name, email, password } = this;
      this.api.signIn(await this.api.post<User>('auth/' + (this.joining ? 'register' : 'login'), { name, email, password }));
      this.router.navigateByUrl(this.api.user()!.role === 'Admin' ? '/admin' : '/home');
    });
  }
}
