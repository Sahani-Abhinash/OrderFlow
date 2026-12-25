import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header class="site-header">
      <div class="wrap">
        <a class="brand" routerLink="/">OrderFlow</a>
        <nav aria-label="Main">
          <a routerLink="/" routerLinkActive="active" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: true }">Shop</a>
          <a routerLink="/orders" routerLinkActive="active" ariaCurrentWhenActive="page">Orders</a>
          <a routerLink="/stock" routerLinkActive="active" ariaCurrentWhenActive="page">Stock</a>
        </nav>
      </div>
    </header>
    <main class="wrap"><router-outlet /></main>
  `,
})
export class App {}
