import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AppHeaderComponent } from './shared/components/app-header/app-header.component';
import { AppFooterComponent } from './shared/components/app-footer/app-footer.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, AppHeaderComponent, AppFooterComponent],
  template: `
    <a href="#main-content" class="skip-link">Skip to main content</a>
    <app-header/>
    <main id="main-content">
      <router-outlet/>
    </main>
    <app-footer/>
  `,
  styles: [`
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100vh;
    }
    main {
      flex: 1;
    }
    .skip-link {
      position: absolute;
      top: -100%;
      left: var(--space-4);
      background: var(--color-primary);
      color: var(--white);
      padding: var(--space-2) var(--space-4);
      border-radius: var(--radius-full);
      z-index: 999;
      &:focus {
        top: var(--space-4);
      }
    }
  `]
})
export class AppComponent {}
