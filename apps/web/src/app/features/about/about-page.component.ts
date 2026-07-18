import { Component } from '@angular/core';

@Component({
  selector: 'app-about-page',
  template: `
    <main class="static-page container">
      <h1>About</h1>
      <p>YEG Neighbourhood Lens is an independent project that helps people understand Edmonton neighbourhoods before renting, buying, or moving.</p>
      <p>Built entirely from City of Edmonton open data, it combines information that would otherwise require checking a dozen different sources into one clean, honest, and easy-to-use experience.</p>
      <p>This project is not affiliated with or endorsed by the City of Edmonton. It is a personal project built to make public data more accessible to Edmonton residents and newcomers.</p>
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
export class AboutPageComponent {}
