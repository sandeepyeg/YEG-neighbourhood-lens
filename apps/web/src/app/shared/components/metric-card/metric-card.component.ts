import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-metric-card',
  template: `
    <div class="metric-card" [class.has-color]="!!color">
      <div class="metric-value" [style.color]="color || 'var(--color-text)'">
        <span class="value-number">{{ value }}</span>
        @if (unit) {
          <span class="value-unit">{{ unit }}</span>
        }
      </div>
      <div class="metric-label">{{ label }}</div>
      @if (subtitle) {
        <div class="metric-subtitle">{{ subtitle }}</div>
      }
      @if (percentile !== undefined && percentile !== null) {
        <div class="metric-percentile">
          {{ percentilePhrase }}
        </div>
      }
      <ng-content></ng-content>
    </div>
  `,
  styles: [`
    :host {
      display: flex;
      flex-direction: column;
      height: 100%;
    }
    .metric-card {
      background: rgba(255, 255, 255, 0.55);
      border: 1px solid rgba(8, 21, 28, 0.06);
      border-radius: var(--radius-md);
      padding: var(--space-4) var(--space-5);
      display: flex;
      flex-direction: column;
      gap: var(--space-1);
      flex: 1;
      transition: all var(--duration-normal) var(--ease-out);
      backdrop-filter: blur(8px);
      -webkit-backdrop-filter: blur(8px);
      box-shadow: 0 2px 8px rgba(8, 21, 28, 0.01);

      &:hover {
        background: var(--white);
        border-color: var(--color-primary-light);
        box-shadow: var(--shadow-md);
        transform: translateY(-2px);
      }

      &.has-color {
        border-left: 3px solid;
      }
    }
    .metric-value {
      display: flex;
      align-items: baseline;
      gap: var(--space-1);
    }
    .value-number {
      font-family: var(--font-mono);
      font-size: var(--text-3xl);
      font-weight: var(--weight-bold);
      line-height: 1;
    }
    .value-unit {
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
    }
    .metric-label {
      font-size: var(--text-sm);
      font-weight: var(--weight-medium);
      color: var(--color-text);
    }
    .metric-subtitle {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
    }
    .metric-percentile {
      font-size: var(--text-xs);
      color: var(--stone-500);
      margin-top: var(--space-1);
    }
  `]
})
export class MetricCardComponent {
  @Input({ required: true }) value!: string | number;
  @Input() unit?: string;
  @Input({ required: true }) label!: string;
  @Input() subtitle?: string;
  @Input() percentile?: number | null;
  @Input() color?: string;

  get percentilePhrase(): string {
    if (this.percentile === undefined || this.percentile === null) {
      return '';
    }

    const percentile = Math.max(0, Math.min(this.percentile, 100));
    if (percentile <= 0.5) {
      return 'Among the lowest residential neighbourhoods';
    }

    if (percentile >= 99.5) {
      return 'Among the highest residential neighbourhoods';
    }

    if (Math.abs(percentile - 50) < 0.5) {
      return 'About the same as most residential neighbourhoods';
    }

    const value = percentile > 50 ? percentile : 100 - percentile;
    const comparison = percentile > 50 ? 'More than' : 'Less than';
    return `${comparison} ${Math.round(value)}% of residential neighbourhoods`;
  }
}
