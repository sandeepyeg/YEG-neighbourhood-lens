import { Component } from '@angular/core';

@Component({
  selector: 'app-methodology-page',
  template: `
    <main class="static-page container">
      <h1>How It Works</h1>

      <section>
        <h2>Our Approach</h2>
        <p>YEG Neighbourhood Lens transforms publicly available City of Edmonton data into understandable neighbourhood profiles. We do not create rankings or declare neighbourhoods "good" or "bad" — we provide facts, context, and explanations so you can make your own informed decisions.</p>
      </section>

      <section>
        <h2>Three Layers of Information</h2>

        <h3>1. Facts</h3>
        <p>Every metric comes directly from City open data: number of parks, transit stops, median assessed values, building permits, and more. Every number includes its source and last update date.</p>

        <h3>2. Context</h3>
        <p>We show how each neighbourhood compares with other residential neighbourhoods in Edmonton, whether development activity is increasing or decreasing, and whether housing stock is newer or older.</p>

        <h3>3. Explanation</h3>
        <p>A plain-language summary explains notable strengths, potential trade-offs, recent changes, and what you should independently verify.</p>
      </section>

      <section>
        <h2>Personal Fit Calculation</h2>
        <p>The personal fit score is a preference match, not a quality rating. You select what matters to you (parks, transit, newer housing, etc.) on a 0–5 scale, and we calculate how well each neighbourhood aligns with those specific priorities using percentile comparisons.</p>
        <p>The formula is fully transparent — you can see the exact contribution of each preference.</p>
      </section>

      <section>
        <h2>What We Do Not Do</h2>
        <ul>
          <li>Create a universal "best neighbourhood" ranking</li>
          <li>Use crime data or make safety claims</li>
          <li>Rank schools or guarantee attendance boundaries</li>
          <li>Make financial predictions or investment recommendations</li>
          <li>Use protected demographic characteristics</li>
        </ul>
      </section>
    </main>
  `,
  styles: [`
    .static-page {
      padding: var(--space-12) var(--container-padding);
      max-width: 720px;
      h1 { margin-bottom: var(--space-8); }
      h2 { margin-top: var(--space-12); margin-bottom: var(--space-4); font-size: var(--text-xl); }
      h3 { margin-bottom: var(--space-2); font-size: var(--text-lg); }
      p { margin-bottom: var(--space-4); color: var(--color-text-secondary); line-height: var(--leading-relaxed); }
      ul { padding-left: var(--space-5); }
      li { margin-bottom: var(--space-2); font-size: var(--text-sm); color: var(--color-text-secondary); }
    }
  `]
})
export class MethodologyPageComponent {}
