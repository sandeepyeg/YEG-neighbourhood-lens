import { Component, Input } from '@angular/core';
import { DatePipe } from '@angular/common';
import type { DataSource } from '../../../models/neighbourhood.model';

@Component({
  selector: 'app-data-freshness',
  imports: [DatePipe],
  template: `
    <div class="freshness" [attr.aria-label]="'Data last updated ' + (source.importedUtc | date:'mediumDate')">
      <svg width="14" height="14" viewBox="0 0 14 14" fill="none" class="freshness-icon">
        <circle cx="7" cy="7" r="6" stroke="currentColor" stroke-width="1.5"/>
        <path d="M7 3.5V7L9.5 9" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
      </svg>
      <span class="freshness-text">{{ source.name }} · {{ source.sourceUpdatedUtc | date:'dd MMM yyyy' }}</span>
    </div>
  `,
  styles: [`
    .freshness {
      display: inline-flex;
      align-items: center;
      gap: var(--space-1);
      font-size: var(--text-xs);
      color: var(--stone-500);
    }
    .freshness-icon {
      flex-shrink: 0;
    }
  `]
})
export class DataFreshnessComponent {
  @Input({ required: true }) source!: DataSource;
}
