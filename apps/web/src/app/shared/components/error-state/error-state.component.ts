import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-error-state',
  template: `
    <div class="error-state">
      <h3 class="error-title">{{ title }}</h3>
      @if (message) {
        <p class="error-message">{{ message }}</p>
      }
      <ng-content></ng-content>
    </div>
  `,
  styles: [`
    .error-state {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      padding: var(--space-16) var(--space-6);
      text-align: center;
    }
    .error-title {
      font-family: var(--font-heading);
      font-size: var(--text-xl);
      color: var(--coral-500);
      margin-bottom: var(--space-2);
    }
    .error-message {
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
      max-width: 400px;
      margin-bottom: var(--space-6);
    }
  `]
})
export class ErrorStateComponent {
  @Input({ required: true }) title!: string;
  @Input() message?: string;
}
