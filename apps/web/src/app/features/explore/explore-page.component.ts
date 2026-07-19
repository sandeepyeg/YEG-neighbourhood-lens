import { Component, computed, signal, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NeighbourhoodMapComponent } from '../../core/map/neighbourhood-map.component';
import { ErrorStateComponent } from '../../shared/components/error-state/error-state.component';
import { ApiService } from '../../core/api/api.service';
import type { Neighbourhood } from '../../models/neighbourhood.model';

@Component({
  selector: 'app-explore-page',
  imports: [FormsModule, RouterLink, NeighbourhoodMapComponent, ErrorStateComponent],
  template: `
    <div class="mobile-tabs-bar">
      <button class="tab-btn" [class.active]="mobileView() === 'map'" (click)="setMobileView('map')" aria-label="Show Map View">
        🗺️ Map
      </button>
      <button class="tab-btn" [class.active]="mobileView() === 'list'" (click)="setMobileView('list')" aria-label="Show List & Details View">
        📋 List & Details
      </button>
    </div>

    <div class="explore-layout">
      <div class="explore-map" [class.mobile-hidden]="mobileView() === 'list'">
        <app-neighbourhood-map
          [selectedSlug]="selectedNeighbourhood()?.slug ?? null"
          (neighbourhoodClick)="selectNeighbourhood($event)"
        />
      </div>
      <aside class="explore-panel" [class.mobile-hidden]="mobileView() === 'map'">
        <div class="search-section">
          <input
            type="text"
            class="search-input focus-ring"
            placeholder="Search neighbourhoods..."
            [ngModel]="searchQuery()"
            (ngModelChange)="searchQuery.set($event)"
            aria-label="Search Edmonton neighbourhoods"
          />
        </div>
        <div class="results-list">
          @if (listError()) {
            <app-error-state
              title="Neighbourhoods could not load"
              message="Please try again in a moment."
            />
          } @else {
            @for (n of filteredNeighbourhoods(); track n.slug) {
            <button
              class="result-card focus-ring"
              [class.selected]="selectedNeighbourhood()?.slug === n.slug"
              (click)="selectNeighbourhood(n.slug)"
            >
              <div class="result-card-inner">
                <div class="result-name">{{ n.name }}</div>
                <div class="result-badge">{{ n.ward }}</div>
              </div>
            </button>
            } @empty {
            <div class="no-results">
              <span class="no-results-icon">🔍</span>
              <p>No neighbourhoods found matching "{{ searchQuery() }}"</p>
            </div>
            }
          }
        </div>
        @if (selectedNeighbourhood(); as n) {
          <div class="preview-section animate-slide-up">
            <h2 class="preview-name">{{ n.name }}</h2>
            <div class="preview-metrics">
              @if (overview(); as ov) {
                <div class="preview-metric">
                  <span class="preview-label">Median assessment</span>
                  <span class="preview-value">{{ formatCurrency(ov.housing.medianAssessedValue) }}</span>
                </div>
                <div class="preview-metric">
                  <span class="preview-label">Median year built</span>
                  <span class="preview-value">{{ ov.housing.medianYearBuilt || '—' }}</span>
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
                  <span class="preview-value" [style.color]="ov.disruptions.length > 0 ? 'var(--coral-500)' : 'var(--spruce-600)'">
                    {{ ov.disruptions.length }}
                  </span>
                </div>
              } @else {
                @if (previewError()) {
                  <div class="preview-loading">Metrics could not load. Please try again.</div>
                } @else {
                  <div class="preview-loading">Loading metrics...</div>
                }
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
    .mobile-tabs-bar {
      display: none;
      background: var(--color-bg-surface);
      border-bottom: 1px solid var(--color-border);
      height: 48px;
    }
    .tab-btn {
      flex: 1;
      border: none;
      background: transparent;
      font-family: var(--font-body);
      font-weight: var(--weight-medium);
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: var(--space-2);
      transition: all var(--duration-fast) var(--ease-out);
      &.active {
        color: var(--color-primary);
        border-bottom: 2px solid var(--color-primary);
        font-weight: var(--weight-semibold);
      }
    }
    .explore-layout {
      display: flex;
      height: calc(100vh - var(--header-height));
      overflow: hidden;
    }
    .explore-map {
      flex: 1;
      min-width: 0;
      transition: all var(--duration-normal) var(--ease-out);
    }
    .explore-panel {
      width: var(--sidebar-width);
      flex-shrink: 0;
      border-left: 1px solid var(--color-border);
      background: var(--color-bg-surface);
      display: flex;
      flex-direction: column;
      overflow: hidden;
      box-shadow: -4px 0 24px rgba(8, 21, 28, 0.03);
    }
    .search-section {
      padding: var(--space-5) var(--space-4);
      border-bottom: 1px solid var(--color-border);
      background: rgba(255, 255, 255, 0.4);
      backdrop-filter: blur(8px);
    }
    .search-input {
      width: 100%;
      padding: var(--space-3) var(--space-5);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-full);
      font-family: var(--font-body);
      font-size: var(--text-sm);
      background: rgba(255, 255, 255, 0.8);
      box-shadow: inset 0 2px 4px rgba(8, 21, 28, 0.02);
      box-sizing: border-box;
      transition: all var(--duration-normal) var(--ease-out);
      &:focus {
        border-color: var(--color-primary);
        background: var(--color-bg-surface);
        box-shadow: 0 0 0 3px var(--color-primary-light), inset 0 2px 4px rgba(8, 21, 28, 0.02);
      }
    }
    .results-list {
      flex: 1;
      overflow-y: auto;
      padding: var(--space-4) var(--space-3);
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }
    .result-card {
      width: 100%;
      text-align: left;
      padding: var(--space-4) var(--space-4);
      background: rgba(255, 255, 255, 0.7);
      border: 1px solid rgba(233, 236, 231, 0.6);
      border-radius: var(--radius-md);
      cursor: pointer;
      font-family: var(--font-body);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        border-color: var(--color-primary-light);
        background: var(--color-bg-surface);
        transform: translateY(-2px);
        box-shadow: var(--shadow-md);
        .result-badge {
          background: var(--color-primary-light);
          color: var(--color-primary-hover);
        }
      }
      &.selected {
        background: var(--color-primary-light);
        border-color: var(--color-primary);
        box-shadow: var(--shadow-md), 0 4px 20px rgba(26, 158, 170, 0.1);
        transform: translateY(-2px);
        .result-name {
          color: var(--color-primary-hover);
          font-weight: var(--weight-bold);
        }
        .result-badge {
          background: var(--color-primary);
          color: var(--white);
          box-shadow: var(--shadow-sm);
        }
      }
    }
    .result-card-inner {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .result-name {
      font-weight: var(--weight-medium);
      font-size: var(--text-sm);
      color: var(--color-text);
      transition: color var(--duration-fast) var(--ease-out);
    }
    .result-badge {
      font-size: var(--text-xs);
      color: var(--stone-700);
      background: var(--stone-100);
      padding: var(--space-1) var(--space-3);
      border-radius: var(--radius-full);
      font-weight: var(--weight-medium);
      transition: all var(--duration-normal) var(--ease-out);
    }
    .no-results {
      text-align: center;
      padding: var(--space-12) var(--space-4);
      color: var(--color-text-secondary);
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-2);
    }
    .no-results-icon {
      font-size: 2rem;
    }
    .preview-section {
      border-top: 1px solid var(--color-border);
      padding: var(--space-6);
      background: rgba(255, 255, 255, 0.85);
      backdrop-filter: blur(24px);
      -webkit-backdrop-filter: blur(24px);
      box-shadow: 0 -8px 30px rgba(8, 21, 28, 0.05);
    }
    .preview-name {
      font-size: var(--text-2xl);
      margin-bottom: var(--space-4);
      font-family: var(--font-heading);
      font-weight: var(--weight-bold);
      letter-spacing: -0.02em;
    }
    .preview-metrics {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: var(--space-3);
      margin-bottom: var(--space-6);
    }
    .preview-metric {
      display: flex;
      flex-direction: column;
      gap: var(--space-1);
      background: rgba(255, 255, 255, 0.5);
      backdrop-filter: blur(4px);
      padding: var(--space-3) var(--space-4);
      border-radius: var(--radius-md);
      border: 1px solid var(--color-border);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        background: var(--white);
        border-color: var(--color-primary-light);
        box-shadow: var(--shadow-sm);
      }
    }
    .preview-label {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
      font-weight: var(--weight-semibold);
    }
    .preview-value {
      font-family: var(--font-mono);
      font-size: var(--text-sm);
      font-weight: var(--weight-bold);
      color: var(--color-text);
    }
    .preview-loading {
      grid-column: span 2;
      text-align: center;
      padding: var(--space-4);
      color: var(--stone-500);
      font-size: var(--text-sm);
    }
    .preview-actions {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }

    @media (max-width: 768px) {
      .mobile-tabs-bar {
        display: flex;
      }
      .explore-layout {
        height: calc(100vh - var(--header-height) - 48px);
      }
      .explore-map {
        height: 100%;
        &.mobile-hidden {
          display: none;
        }
      }
      .explore-panel {
        width: 100%;
        height: 100%;
        border-left: none;
        &.mobile-hidden {
          display: none;
        }
      }
    }
  `]
})
export class ExplorePageComponent implements OnInit {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);

  searchQuery = signal('');
  selectedSlug = signal<string | null>(null);
  neighbourhoods = signal<Neighbourhood[]>([]);
  overview = signal<any>(null);
  listError = signal(false);
  previewError = signal(false);
  mobileView = signal<'map' | 'list'>('map');

  ngOnInit(): void {
    // Read route query parameters
    this.route.queryParamMap.subscribe((queryParams) => {
      const q = queryParams.get('q');
      if (q) {
        this.searchQuery.set(q);
        this.mobileView.set('list');
      }
    });

    this.api.getNeighbourhoods().subscribe({
      next: (data) => {
        this.neighbourhoods.set(data);
        this.listError.set(false);

        // Auto-select match if query parameter is set
        const query = this.searchQuery().toLowerCase().trim();
        if (query) {
          const match = data.find(
            (n) => n.name.toLowerCase() === query || n.slug === query
          );
          if (match) {
            this.selectNeighbourhood(match.slug);
          }
        }
      },
      error: () => {
        this.neighbourhoods.set([]);
        this.listError.set(true);
      },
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
    this.mobileView.set('list');
    this.overview.set(null);
    this.previewError.set(false);
    this.api.getNeighbourhoodDetail(slug).subscribe({
      next: (data: any) => this.overview.set(data),
      error: () => this.previewError.set(true),
    });
  }

  setMobileView(view: 'map' | 'list'): void {
    this.mobileView.set(view);
  }

  formatCurrency(value: number | undefined): string {
    return value ? '$' + value.toLocaleString() : '—';
  }
}
