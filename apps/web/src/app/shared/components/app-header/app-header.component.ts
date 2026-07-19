import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-header',
  imports: [RouterLink, RouterLinkActive],
  template: `
    <header class="header">
      <div class="header-inner">
        <a routerLink="/" class="header-logo" aria-label="YEG Neighbourhood Lens — Home">
          <span class="logo-icon">
            <svg width="28" height="28" viewBox="0 0 28 28" fill="none">
              <path d="M4 8L14 3L24 8V20L14 25L4 20V8Z" stroke="currentColor" stroke-width="2" fill="none"/>
              <path d="M14 3V25" stroke="currentColor" stroke-width="1.5" stroke-dasharray="3 3"/>
              <circle cx="14" cy="14" r="3" fill="currentColor"/>
            </svg>
          </span>
          <span class="logo-text">YEG Neighbourhood <span class="logo-highlight">Lens</span><span class="logo-ai-badge">AI</span></span>
        </a>
        <nav class="header-nav" aria-label="Main navigation">
          <a routerLink="/explore" routerLinkActive="active" class="nav-link">Explore</a>
          <a routerLink="/compare" routerLinkActive="active" class="nav-link">Compare</a>
          <a routerLink="/methodology" routerLinkActive="active" class="nav-link">How It Works</a>
        </nav>
      </div>
    </header>
  `,
  styles: [`
    .header {
      position: sticky;
      top: 0;
      z-index: 100;
      background: rgba(255, 255, 255, 0.92);
      backdrop-filter: blur(12px);
      border-bottom: 1px solid var(--color-border);
      height: var(--header-height);
    }
    .header-inner {
      max-width: var(--container-max);
      margin: 0 auto;
      padding: 0 var(--container-padding);
      display: flex;
      align-items: center;
      height: 100%;
      gap: var(--space-8);
    }
    .header-logo {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      text-decoration: none;
      color: var(--color-text);
      &:hover { text-decoration: none; }
    }
    .logo-icon {
      color: var(--color-primary);
      display: flex;
    }
    .logo-text {
      font-family: var(--font-heading);
      font-weight: var(--weight-bold);
      font-size: var(--text-lg);
      letter-spacing: -0.02em;
    }
    .logo-highlight {
      color: var(--color-primary);
    }
    .logo-ai-badge {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      font-size: 9px;
      font-weight: var(--weight-bold);
      background: linear-gradient(135deg, var(--color-primary), var(--color-primary-hover));
      color: var(--white);
      padding: 1px 5px;
      border-radius: var(--radius-full);
      margin-left: var(--space-1-5);
      letter-spacing: 0.05em;
      text-transform: uppercase;
      vertical-align: middle;
      box-shadow: 0 2px 8px rgba(26, 158, 170, 0.2);
    }
    .header-nav {
      display: flex;
      gap: var(--space-2);
      margin-left: auto;
    }
    .nav-link {
      padding: var(--space-2) var(--space-4);
      border-radius: var(--radius-full);
      font-size: var(--text-sm);
      font-weight: var(--weight-medium);
      color: var(--color-text-secondary);
      text-decoration: none;
      transition: all var(--duration-fast) var(--ease-out);
      &:hover {
        background: var(--stone-100);
        text-decoration: none;
        color: var(--color-text);
      }
      &.active {
        background: var(--color-primary-light);
        color: var(--color-primary-hover);
      }
    }
    @media (max-width: 640px) {
      .logo-text { display: none; }
      .nav-link { padding: var(--space-2) var(--space-3); font-size: var(--text-xs); }
    }
  `]
})
export class AppHeaderComponent {}
