import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { getFeaturedComparisons } from '../../core/state/fixtures';

@Component({
  selector: 'app-landing-page',
  imports: [RouterLink],
  template: `
    <main class="landing">
      <!-- Hero -->
      <section class="hero">
        <div class="hero-bg">
          <div class="hero-map-shape"></div>
          <div class="hero-gradient"></div>
        </div>
        <div class="hero-content container">
          <h1 class="hero-heading">Know the neighbourhood before<br>you make the move.</h1>
          <p class="hero-subtitle">
            Explore Edmonton neighbourhoods using public data on parks, transit, property assessments, development, construction and community services.
          </p>
          <div class="hero-actions">
            <a routerLink="/explore" class="btn btn-primary btn-lg">Explore the Map</a>
            <a routerLink="/compare" class="btn btn-secondary btn-lg">Compare Neighbourhoods</a>
          </div>
        </div>
      </section>

      <!-- How It Works -->
      <section class="how container">
        <h2 class="section-heading">How it works</h2>
        <div class="steps">
          <div class="step">
            <div class="step-number">1</div>
            <h3>Choose neighbourhoods</h3>
            <p>Browse the interactive map or search by name to find neighbourhoods you want to learn about.</p>
          </div>
          <div class="step">
            <div class="step-number">2</div>
            <h3>Select what matters to you</h3>
            <p>Tell us your priorities — parks, transit, newer housing, or anything else. We'll calculate your personal fit.</p>
          </div>
          <div class="step">
            <div class="step-number">3</div>
            <h3>Explore facts, comparisons and trade-offs</h3>
            <p>Compare neighbourhoods side by side with transparent data, real sources, and plain-language explanations.</p>
          </div>
        </div>
      </section>

      <!-- Featured Comparisons -->
      <section class="featured container">
        <h2 class="section-heading">Popular comparisons</h2>
        <div class="comparison-grid">
          @for (pair of featuredComparisons; track pair.slug1) {
            <a
              [routerLink]="['/compare']"
              [queryParams]="{a: pair.slug1, b: pair.slug2}"
              class="comparison-card"
            >
              <span class="comparison-label">{{ pair.label }}</span>
              <span class="comparison-arrow">→</span>
            </a>
          }
        </div>
      </section>

      <!-- Trust -->
      <section class="trust container">
        <div class="trust-box">
          <h2 class="trust-heading">Built from City of Edmonton open data</h2>
          <div class="trust-items">
            <div class="trust-item">
              <span class="trust-icon">📋</span>
              <span>Every metric includes its source and update date</span>
            </div>
            <div class="trust-item">
              <span class="trust-icon">⚖</span>
              <span>No paid listings or sponsored rankings</span>
            </div>
            <div class="trust-item">
              <span class="trust-icon">🔍</span>
              <span>Transparent methodology — always know how numbers are calculated</span>
            </div>
          </div>
        </div>
      </section>

      <!-- CTA -->
      <section class="cta container">
        <h2 class="cta-heading">Start exploring Edmonton</h2>
        <a routerLink="/explore" class="btn btn-primary btn-lg">Explore the Map</a>
      </section>
    </main>
  `,
  styles: [`
    .landing {
      overflow-x: hidden;
    }

    //—— Hero
    .hero {
      position: relative;
      min-height: 600px;
      display: flex;
      align-items: center;
      overflow: hidden;
    }
    .hero-bg {
      position: absolute;
      inset: 0;
      z-index: 0;
    }
    .hero-map-shape {
      position: absolute;
      inset: -50px;
      background:
        radial-gradient(ellipse 80% 60% at 75% 50%, var(--river-100) 0%, transparent 70%),
        radial-gradient(ellipse 40% 50% at 25% 70%, var(--prairie-100) 0%, transparent 60%),
        radial-gradient(ellipse 30% 40% at 60% 30%, var(--spruce-200) 0%, transparent 60%);
      background-size: 200% 200%;
      opacity: 0.7;
      animation: fluidGradient 15s ease-in-out infinite alternate;
    }
    .hero-gradient {
      position: absolute;
      inset: 0;
      background: linear-gradient(135deg, var(--snow-50) 10%, rgba(247, 248, 244, 0.4) 50%, var(--snow-50) 90%);
    }
    .hero-content {
      position: relative;
      z-index: 1;
      max-width: 650px;
      padding-top: var(--space-20);
      padding-bottom: var(--space-20);
    }
    .hero-heading {
      font-size: clamp(2.25rem, 6vw, 3.75rem);
      line-height: 1.1;
      letter-spacing: -0.03em;
      margin-bottom: var(--space-6);
      color: var(--ink-950);
    }
    .hero-subtitle {
      font-size: var(--text-lg);
      color: var(--stone-700);
      line-height: var(--leading-relaxed);
      margin-bottom: var(--space-10);
      max-width: 520px;
    }
    .hero-actions {
      display: flex;
      gap: var(--space-4);
      flex-wrap: wrap;
    }

    //—— Section headings
    .section-heading {
      text-align: center;
      margin-bottom: var(--space-12);
      font-size: var(--text-3xl);
      font-weight: var(--weight-bold);
      letter-spacing: -0.01em;
    }

    //—— How it works
    .how {
      padding: var(--space-24) var(--container-padding);
    }
    .steps {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-8);
    }
    .step {
      text-align: center;
      padding: var(--space-10) var(--space-6);
      background: var(--color-bg-surface);
      border-radius: var(--radius-xl);
      border: 1px solid var(--color-border);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        transform: translateY(-5px);
        box-shadow: var(--shadow-lg);
        border-color: var(--color-primary-light);
      }
    }
    .step-number {
      width: 44px;
      height: 44px;
      border-radius: var(--radius-full);
      background: var(--color-primary-light);
      color: var(--color-primary-hover);
      font-family: var(--font-heading);
      font-weight: var(--weight-bold);
      font-size: var(--text-lg);
      display: flex;
      align-items: center;
      justify-content: center;
      margin: 0 auto var(--space-5);
      box-shadow: 0 4px 10px rgba(26, 158, 170, 0.15);
    }
    .step h3 {
      margin-bottom: var(--space-3);
      font-size: var(--text-lg);
      font-weight: var(--weight-semibold);
    }
    .step p {
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
      line-height: var(--leading-relaxed);
    }

    //—— Featured comparisons
    .featured {
      padding: var(--space-20) var(--container-padding);
    }
    .comparison-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: var(--space-4);
      max-width: 800px;
      margin: 0 auto;
    }
    .comparison-card {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: var(--space-6);
      background: rgba(255, 255, 255, 0.75);
      backdrop-filter: blur(12px);
      -webkit-backdrop-filter: blur(12px);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-lg);
      text-decoration: none;
      color: var(--color-text);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        border-color: var(--color-primary);
        background: var(--white);
        transform: translateY(-3px);
        box-shadow: var(--shadow-lg), 0 8px 24px rgba(26, 158, 170, 0.08);
        text-decoration: none;
        .comparison-arrow {
          transform: translateX(6px);
        }
      }
    }
    .comparison-label {
      font-weight: var(--weight-semibold);
      font-size: var(--text-sm);
    }
    .comparison-arrow {
      color: var(--color-primary);
      font-size: var(--text-lg);
      transition: transform var(--duration-normal) var(--ease-out);
    }

    //—— Trust
    .trust {
      padding: var(--space-20) var(--container-padding);
    }
    .trust-box {
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
      border-radius: var(--radius-xl);
      padding: var(--space-12) var(--space-10);
      text-align: center;
    }
    .trust-heading {
      margin-bottom: var(--space-8);
      font-size: var(--text-2xl);
    }
    .trust-items {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      max-width: 480px;
      margin: 0 auto;
      text-align: left;
    }
    .trust-item {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      font-size: var(--text-sm);
      color: var(--stone-100);
    }
    .trust-icon {
      font-size: 1.25rem;
    }

    //—— CTA
    .cta {
      text-align: center;
      padding: var(--space-20) var(--container-padding);
    }
    .cta-heading {
      margin-bottom: var(--space-8);
      font-size: var(--text-3xl);
    }

    //—— Responsive
    @media (max-width: 768px) {
      .hero {
        min-height: auto;
        padding: var(--space-12) 0;
      }
      .steps {
        grid-template-columns: 1fr;
      }
      .comparison-grid {
        grid-template-columns: 1fr;
      }
      .trust-box {
        padding: var(--space-8) var(--space-6);
      }
    }
  `]
})
export class LandingPageComponent {
  featuredComparisons = getFeaturedComparisons();
}
