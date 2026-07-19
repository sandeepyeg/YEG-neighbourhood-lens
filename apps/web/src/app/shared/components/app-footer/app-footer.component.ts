import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-footer',
  imports: [RouterLink],
  template: `
    <footer class="footer">
      <div class="footer-inner">
        <div class="footer-disclaimer">
          <p>YEG Neighbourhood Lens is an independent project and is not affiliated with or endorsed by the City of Edmonton. Information is provided for general research purposes and should be verified with official sources before making housing decisions.</p>
        </div>
        <div class="footer-bottom">
          <nav aria-label="Footer links">
            <a routerLink="/methodology">How It Works</a>
            <a routerLink="/data-sources">Data Sources</a>
            <a routerLink="/about">About</a>
            <a routerLink="/privacy">Privacy</a>
          </nav>
          <span class="footer-copy">Built with Edmonton open data</span>
        </div>
      </div>
    </footer>
  `,
  styles: [`
    .footer {
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
      margin-top: var(--space-8);
      padding: var(--space-8) 0 var(--space-6);
    }
    .footer-inner {
      max-width: var(--container-max);
      margin: 0 auto;
      padding: 0 var(--container-padding);
    }
    .footer-disclaimer {
      max-width: 720px;
      margin-bottom: var(--space-4);
      font-size: var(--text-sm);
      color: var(--stone-500);
      line-height: var(--leading-relaxed);
    }
    .footer-bottom {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: var(--space-4);
      border-top: 1px solid var(--ink-700);
      padding-top: var(--space-4);
      nav {
        display: flex;
        gap: var(--space-6);
        a {
          font-size: var(--text-sm);
          color: var(--stone-500);
          text-decoration: none;
          &:hover { color: var(--snow-50); }
        }
      }
    }
    .footer-copy {
      font-size: var(--text-xs);
      color: var(--stone-700);
    }
  `]
})
export class AppFooterComponent {}
