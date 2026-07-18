import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found-page',
  imports: [RouterLink],
  template: `
    <main class="not-found">
      <h1>404</h1>
      <p>Page not found</p>
      <a routerLink="/" class="btn btn-primary">Go home</a>
    </main>
  `,
  styles: [`
    .not-found {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      min-height: 60vh;
      text-align: center;
      h1 {
        font-size: 6rem;
        font-family: var(--font-mono);
        color: var(--stone-500);
        margin-bottom: var(--space-2);
      }
      p {
        font-size: var(--text-lg);
        color: var(--color-text-secondary);
        margin-bottom: var(--space-8);
      }
    }
  `]
})
export class NotFoundPageComponent {}
