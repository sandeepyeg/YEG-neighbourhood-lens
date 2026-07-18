import { Component, Input } from '@angular/core';
import { DatePipe } from '@angular/common';
import type { DataSource } from '../../../models/neighbourhood.model';

@Component({
  selector: 'app-source-link',
  imports: [DatePipe],
  template: `
    <a [href]="sourceUrl" target="_blank" rel="noopener noreferrer" class="source-link">
      {{ source.name }}
      <span class="source-date">{{ source.sourceUpdatedUtc | date:'dd MMM yyyy' }}</span>
    </a>
  `,
  styles: [`
    .source-link {
      display: inline-flex;
      align-items: center;
      gap: var(--space-2);
      font-size: var(--text-xs);
      color: var(--stone-500);
      text-decoration: none;
      &:hover {
        color: var(--color-primary);
        text-decoration: underline;
      }
    }
    .source-date {
      color: var(--stone-500);
      opacity: 0.7;
    }
  `]
})
export class SourceLinkComponent {
  @Input({ required: true }) source!: DataSource;

  get sourceUrl(): string {
    return `https://data.edmonton.ca/d/${this.source.datasetId}`;
  }
}
