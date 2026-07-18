import { Component } from '@angular/core';

@Component({
  selector: 'app-data-sources-page',
  template: `
    <main class="static-page container">
      <h1>Data Sources</h1>
      <p>All information on YEG Neighbourhood Lens comes from the City of Edmonton Open Data Portal. Each metric includes the source dataset name and last update date.</p>

      <section>
        <h2>Current Datasets</h2>
        <ul>
          <li><strong>Neighbourhoods</strong> (65fr-66s6) — Names, boundaries, and identifiers</li>
          <li><strong>Parks</strong> (gdd9-eqv9) — Park locations and areas</li>
          <li><strong>Playgrounds</strong> (9nqb-w48x) — Playground locations, surface types, and accessibility</li>
          <li><strong>Public Libraries</strong> (jn25-zspi) — Library branch locations and hours</li>
          <li><strong>ETS Bus Stops</strong> (bubb-yjc9) — Transit stop locations</li>
          <li><strong>EPSB School Locations</strong> (996c-239n) — Edmonton Public School locations</li>
          <li><strong>General Building Permits</strong> (24uj-dj8v) — Building permit activity</li>
          <li><strong>Development Permits</strong> (2ccn-pwtu) — Development application outcomes</li>
          <li><strong>Traffic Disruptions</strong> (k4tx-5k8p) — Road closures and construction impacts</li>
          <li><strong>311 Requests</strong> (q7ua-agfg) — Aggregated community service requests</li>
          <li><strong>Property Assessments</strong> (q7d6-ambg, qi6a-xuwt) — Aggregated assessment data</li>
        </ul>
      </section>

      <section>
        <h2>Data Limitations</h2>
        <p>Property assessment values represent City assessed values, not sale prices. School proximity does not guarantee attendance. Transit stop density reflects stop locations, not service frequency. All data is provided as-is from the City of Edmonton and may have gaps or delays.</p>
      </section>
    </main>
  `,
  styles: [`
    .static-page {
      padding: var(--space-12) var(--container-padding);
      max-width: 720px;
      h1 { margin-bottom: var(--space-4); }
      h2 { margin-top: var(--space-12); margin-bottom: var(--space-4); font-size: var(--text-xl); }
      p { margin-bottom: var(--space-4); color: var(--color-text-secondary); line-height: var(--leading-relaxed); }
      ul { padding-left: var(--space-5); }
      li { margin-bottom: var(--space-2); font-size: var(--text-sm); color: var(--color-text-secondary); }
    }
  `]
})
export class DataSourcesPageComponent {}
