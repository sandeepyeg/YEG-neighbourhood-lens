import { Component, computed, signal, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NeighbourhoodMapComponent } from '../../core/map/neighbourhood-map.component';
import { ApiService } from '../../core/api/api.service';
import type { Neighbourhood } from '../../models/neighbourhood.model';

@Component({
  selector: 'app-explore-page',
  imports: [FormsModule, RouterLink, NeighbourhoodMapComponent],
  template: `
    <div class="explore-layout">
      <div class="explore-map">
        <app-neighbourhood-map
          [selectedSlug]="selectedNeighbourhood()?.slug ?? null"
          (neighbourhoodClick)="selectNeighbourhood($event)"
        />
      </div>
      <aside class="explore-panel">
        <div class="search-section">
          <input
            type="text"
            class="search-input"
            placeholder="Search neighbourhoods..."
            [ngModel]="searchQuery()"
            (ngModelChange)="searchQuery.set($event)"
            aria-label="Search Edmonton neighbourhoods"
          />
        </div>
        <div class="results-list">
          @for (n of filteredNeighbourhoods(); track n.slug) {
            <button
              class="result-card"
              [class.selected]="selectedNeighbourhood()?.slug === n.slug"
              (click)="selectNeighbourhood(n.slug)"
            >
              <div class="result-name">{{ n.name }}</div>
              <div class="result-ward">{{ n.ward }}</div>
            </button>
          } @empty {
            <p class="no-results">No neighbourhoods found</p>
          }
        </div>
        @if (selectedNeighbourhood(); as n) {
          <div class="preview-section">
            <h2 class="preview-name">{{ n.name }}</h2>
            <div class="preview-metrics">
              @if (overview(); as ov) {
                <div class="preview-metric">
                  <span class="preview-label">Median assessment</span>
                  <span class="preview-value">{{ formatCurrency(ov.housing.medianAssessedValue) }}</span>
                </div>
                <div class="preview-metric">
                  <span class="preview-label">Median year built</span>
                  <span class="preview-value">{{ ov.housing.medianYearBuilt }}</span>
                </div>
                <div class="preview-metric">
                  <span class="preview-label">Parks</span>
                  <span class="preview-value">{{ ov.amenities.parks }}</span>
                </div>
                <div class="preview-metric">
                  <span class="preview-label">Transit stops/km²</span>
                  <span class="preview-value">{{ ov.amenities.transitStopsPerSqKm }}</span>
                </div>
                <div class="preview-metric">
                  <span class="preview-label">Active disruptions</span>
                  <span class="preview-value" [style.color]="ov.development.buildingPermits12Months > 80 ? 'var(--prairie-500)' : 'var(--spruce-600)'">
                    {{ ov.disruptions.length }}
                  </span>
                </div>
              }
            </div>
            <div class="preview-actions">
              <a [routerLink]="['/neighbourhood', n.slug]" class="btn btn-primary">View details</a>
              <a [routerLink]="['/compare']" [queryParams]="{a: n.slug}" class="btn btn-secondary">Add to compare</a>
            </div>
          </div>
        }
      </aside>
    </div>
  `,
  styles: [`
    .explore-layout { display: flex; height: calc(100vh - var(--header-height)); overflow: hidden; }
    .explore-map { flex: 1; min-width: 0; }
    .explore-panel { width: var(--sidebar-width); flex-shrink: 0; border-left: 1px solid var(--color-border); background: var(--color-bg-surface); display: flex; flex-direction: column; overflow: hidden; }
    .search-section { padding: var(--space-4); border-bottom: 1px solid var(--color-border); }
    .search-input { width: 100%; padding: var(--space-3) var(--space-4); border: 1px solid var(--color-border); border-radius: var(--radius-full); font-family: var(--font-body); font-size: var(--text-sm); background: var(--color-bg); outline: none; box-sizing: border-box; &:focus { border-color: var(--color-primary); box-shadow: 0 0 0 2px var(--color-primary-light); } }
    .results-list { flex: 1; overflow-y: auto; padding: var(--space-3); }
    .result-card { width: 100%; text-align: left; padding: var(--space-4); background: transparent; border: 1px solid transparent; border-radius: var(--radius-md); cursor: pointer; font-family: var(--font-body); &:hover { background: var(--stone-100); } &.selected { background: var(--color-primary-light); border-color: var(--color-primary); } }
    .result-name { font-weight: var(--weight-medium); font-size: var(--text-sm); margin-bottom: var(--space-1); }
    .result-ward { font-size: var(--text-xs); color: var(--color-text-secondary); }
    .no-results { text-align: center; padding: var(--space-8); color: var(--color-text-secondary); font-size: var(--text-sm); }
    .preview-section { border-top: 2px solid var(--color-border); padding: var(--space-6); background: var(--color-bg); }
    .preview-name { font-size: var(--text-xl); margin-bottom: var(--space-4); }
    .preview-metrics { display: grid; grid-template-columns: 1fr 1fr; gap: var(--space-3); margin-bottom: var(--space-6); }
    .preview-metric { display: flex; flex-direction: column; gap: var(--space-1); }
    .preview-label { font-size: var(--text-xs); color: var(--color-text-secondary); }
    .preview-value { font-family: var(--font-mono); font-size: var(--text-base); font-weight: var(--weight-semibold); }
    .preview-actions { display: flex; flex-direction: column; gap: var(--space-2); }
    @media (max-width: 768px) { .explore-layout { flex-direction: column; } .explore-map { height: 50vh; } .explore-panel { width: 100%; height: 50vh; } }
  `]
})
export class ExplorePageComponent implements OnInit {
  searchQuery = signal('');
  selectedSlug = signal<string | null>(null);
  neighbourhoods = signal<Neighbourhood[]>([]);
  overview = signal<any>(null);

  constructor(private api: ApiService) {}

  ngOnInit(): void {
    this.api.getNeighbourhoods().subscribe({
      next: (data) => this.neighbourhoods.set(data),
      error: () => this.neighbourhoods.set([]),
    });
  }

  selectedNeighbourhood = computed<Neighbourhood | null>(() => {
    const slug = this.selectedSlug();
    return this.neighbourhoods().find(n => n.slug === slug) ?? null;
  });

  filteredNeighbourhoods = computed<Neighbourhood[]>(() => {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return this.neighbourhoods();
    return this.neighbourhoods().filter(n =>
      n.name.toLowerCase().includes(q) || n.ward.toLowerCase().includes(q));
  });

  selectNeighbourhood(slug: string): void {
    this.selectedSlug.set(slug);
    this.api.getNeighbourhoodDetail(slug).subscribe({
      next: (data: any) => this.overview.set(data),
    });
  }

  formatCurrency(value: number | undefined): string {
    return value ? '$' + value.toLocaleString() : '—';
  }
}
