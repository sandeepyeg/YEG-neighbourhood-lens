import { Component } from '@angular/core';

@Component({
  selector: 'app-privacy-page',
  template: `
    <main class="static-page container">
      <h1>Privacy</h1>
      <p>YEG Neighbourhood Lens does not collect, store, or share personal information.</p>
      <p>Neighbourhood preference settings are stored locally in your browser and are never sent to any server. No accounts, logins, or cookies are used beyond what is necessary for basic site functionality.</p>
      <p>No analytics, tracking, or advertising services are used on this site.</p>
      <p>All data presented comes from publicly available City of Edmonton open data sources. Individual property records, account numbers, and personal information from source datasets are never exposed.</p>
    </main>
  `,
  styles: [`
    .static-page {
      padding: var(--space-12) var(--container-padding);
      max-width: 720px;
      h1 { margin-bottom: var(--space-8); }
      p { margin-bottom: var(--space-4); color: var(--color-text-secondary); line-height: var(--leading-relaxed); }
    }
  `]
})
export class PrivacyPageComponent {}
