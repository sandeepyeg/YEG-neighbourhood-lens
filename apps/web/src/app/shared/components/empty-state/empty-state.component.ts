import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-empty-state',
  template: `
    <div class="empty-state">
      <div class="empty-icon">{{ icon }}</div>
      <h3 class="empty-title">{{ title }}</h3>
      @if (description) {
        <p class="empty-description">{{ description }}</p>
      }
    </div>
  `,
  styles: [`
    .empty-state {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      padding: var(--space-16) var(--space-6);
      text-align: center;
    }
    .empty-icon {
      font-size: 2.5rem;
      margin-bottom: var(--space-4);
      opacity: 0.5;
    }
    .empty-title {
      font-family: var(--font-heading);
      font-size: var(--text-xl);
      margin-bottom: var(--space-2);
      color: var(--color-text);
    }
    .empty-description {
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
      max-width: 360px;
    }
  `]
})
export class EmptyStateComponent {
  @Input({ required: true }) title!: string;
  @Input() description?: string;
  @Input() icon = '—';
}
