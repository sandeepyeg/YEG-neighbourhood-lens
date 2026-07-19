import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AppHeaderComponent } from './shared/components/app-header/app-header.component';
import { AppFooterComponent } from './shared/components/app-footer/app-footer.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, AppHeaderComponent, AppFooterComponent],
  template: `
    <a href="#main-content" class="skip-link">Skip to main content</a>
    <div class="dev-banner">
      <div class="container dev-banner-content">
        <span>
          ⚠️ <strong>Active Development:</strong> YEG Lens is under active development. You may encounter minor inconsistencies. More premium features and UI/UX updates are on the way!
        </span>
        <a href="https://github.com/sandeepyeg/YEG-neighbourhood-lens" target="_blank" rel="noopener" class="github-link">
          💻 Github Code & Contribute
        </a>
      </div>
    </div>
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
    .dev-banner {
      background: linear-gradient(90deg, #fffbeb, #fef3c7);
      border-bottom: 1px solid #fde68a;
      padding: var(--space-2) 0;
      font-size: var(--text-xs);
      color: #92400e;
      font-weight: var(--weight-medium);
      line-height: var(--leading-normal);
      z-index: 1000;
    }
    .dev-banner-content {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: var(--space-4);
      flex-wrap: wrap;
    }
    .github-link {
      background: #78350f;
      color: var(--white);
      padding: 4px var(--space-3);
      border-radius: var(--radius-full);
      text-decoration: none;
      font-weight: var(--weight-bold);
      white-space: nowrap;
      transition: all var(--duration-fast) var(--ease-out);
      &:hover {
        background: #92400e;
        transform: translateY(-1px);
        box-shadow: 0 2px 6px rgba(146, 64, 14, 0.2);
      }
    }
    @media (max-width: 768px) {
      .dev-banner-content {
        flex-direction: column;
        text-align: center;
        gap: var(--space-2);
      }
    }
  `]
})
export class AppComponent {}
