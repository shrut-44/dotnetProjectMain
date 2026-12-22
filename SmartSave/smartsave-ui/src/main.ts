import { Component, inject } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { CanActivateFn, Router, RouterLink, RouterLinkActive, RouterOutlet, provideRouter } from '@angular/router';
import { Api, auth } from './app/api';
import { Login } from './app/login';
import { Home } from './app/home';
import { Goals } from './app/goals';
import { Loans } from './app/loans';
import { Admin } from './app/admin';

const only = (role: string): CanActivateFn => () => inject(Api).user()?.role === role || inject(Router).parseUrl('/');

@Component({ selector: 'app-root', imports: [RouterOutlet, RouterLink, RouterLinkActive], template: `
<header><b>SmartSave</b>
  @if (api.user(); as u) {
    @if (u.role === 'Customer') { <a routerLink="/home" routerLinkActive="on">Account</a><a routerLink="/goals" routerLinkActive="on">Goals</a><a routerLink="/loans" routerLinkActive="on">Loans</a> }
    <button class="alt" (click)="api.signOut()">Sign out</button>
  }
</header>
<main><router-outlet /></main>
@if (api.message()) { <div class="toast" role="status">{{ api.message() }}</div> }` })
class App { api = inject(Api); }

bootstrapApplication(App, { providers: [
  provideHttpClient(withInterceptors([auth])),
  provideRouter([
    { path: '', component: Login },
    { path: 'home', component: Home, canActivate: [only('Customer')] },
    { path: 'goals', component: Goals, canActivate: [only('Customer')] },
    { path: 'loans', component: Loans, canActivate: [only('Customer')] },
    { path: 'admin', component: Admin, canActivate: [only('Admin')] },
    { path: '**', redirectTo: '' },
  ]),
] });
