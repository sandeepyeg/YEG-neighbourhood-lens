import { Component, computed, signal, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../shared/components/error-state/error-state.component';
import { ApiService } from '../../core/api/api.service';
import type { Neighbourhood, NeighbourhoodOverview } from '../../models/neighbourhood.model';

@Component({
  selector: 'app-compare-page',
  imports: [FormsModule, EmptyStateComponent, ErrorStateComponent],
  template: `
    <main class="compare-page container">
      <h1 class="compare-title">Compare neighbourhoods</h1>
      <p class="compare-subtitle">Select two or three neighbourhoods to see a side-by-side comparison.</p>
      <div class="selectors">
        @for (slot of [0, 1, 2]; track slot) {
          <select class="selector" [ngModel]="selectedSlugs()[slot] || ''" (ngModelChange)="selectSlot(slot, $event)">
            <option value="">— {{ slot === 0 ? 'First' : slot === 1 ? 'Second' : 'Third' }} neighbourhood —</option>
            @for (n of allNeighbourhoods(); track n.slug) {
              <option [value]="n.slug">{{ n.name }}</option>
            }
          </select>
        }
      </div>
      @if (loadError()) {
        <app-error-state
          title="Comparison data could not load"
          message="Please try again in a moment."
        />
      } @else if (selectedOverviews().length >= 2) {
        @for (section of sections; track section.title) {
          <section class="compare-section">
            <h2>{{ section.title }}</h2>
            <div class="compare-grid" [style.grid-template-columns]="'repeat(' + selectedOverviews().length + ', 1fr)'">
              @for (ov of selectedOverviews(); track ov.neighbourhood.slug) {
                <div class="compare-col">
                  <h3 class="col-name">{{ ov.neighbourhood.name }}</h3>
                  <div class="col-metrics">
                    @for (metric of section.metrics; track metric.label) {
                      <div class="col-metric">
                        <span class="col-label">{{ metric.label }}</span>
                        <span class="col-value">{{ metric.getter(ov) }}</span>
                      </div>
                    }
                  </div>
                </div>
              }
            </div>
          </section>
        }
      } @else {
        <app-empty-state title="Select neighbourhoods to compare" description="Choose at least two neighbourhoods above."/>
      }
    </main>
  `,
  styles: [`
    .compare-page { padding: var(--space-12) var(--container-padding); }
    .compare-title { margin-bottom: var(--space-2); font-weight: var(--weight-bold); letter-spacing: -0.02em; }
    .compare-subtitle { color: var(--color-text-secondary); margin-bottom: var(--space-10); }
    .selectors { display: flex; gap: var(--space-4); margin-bottom: var(--space-12); flex-wrap: wrap; }
    .selector {
      flex: 1;
      min-width: 220px;
      padding: var(--space-3) var(--space-5);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-lg);
      font-family: var(--font-body);
      font-size: var(--text-sm);
      font-weight: var(--weight-medium);
      color: var(--color-text);
      background: rgba(255, 255, 255, 0.85);
      box-shadow: var(--shadow-sm);
      cursor: pointer;
      outline: none;
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        border-color: var(--color-primary-light);
        box-shadow: var(--shadow-md);
      }
      &:focus {
        border-color: var(--color-primary);
        box-shadow: 0 0 0 3px var(--color-primary-light);
      }
    }
    .compare-section { margin-bottom: var(--space-16); }
    .compare-section h2 { font-size: var(--text-2xl); font-weight: var(--weight-bold); margin-bottom: var(--space-6); letter-spacing: -0.01em; }
    .compare-grid { display: grid; gap: var(--space-6); }
    .compare-col {
      background: rgba(255, 255, 255, 0.7);
      backdrop-filter: blur(12px);
      -webkit-backdrop-filter: blur(12px);
      border: 1px solid rgba(233, 236, 231, 0.8);
      border-top: 4px solid var(--color-primary);
      border-radius: var(--radius-lg);
      padding: var(--space-6) var(--space-8);
      box-shadow: var(--shadow-sm);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        transform: translateY(-2px);
        box-shadow: var(--shadow-md);
        background: var(--white);
      }
    }
    .col-name { font-size: var(--text-xl); font-weight: var(--weight-bold); margin-bottom: var(--space-4); border-bottom: 1px solid var(--color-border); padding-bottom: var(--space-3); color: var(--ink-950); }
    .col-metrics { display: flex; flex-direction: column; gap: var(--space-4); }
    .col-metric { display: flex; flex-direction: column; gap: var(--space-1); }
    .col-label { font-size: var(--text-xs); color: var(--color-text-secondary); font-weight: var(--weight-semibold); }
    .col-value { font-family: var(--font-mono); font-size: var(--text-base); font-weight: var(--weight-bold); color: var(--color-text); }
  `]
})
export class ComparePageComponent implements OnInit {
  allNeighbourhoods = signal<Neighbourhood[]>([]);
  selectedSlugs = signal<(string | null)[]>([null, null, null]);
  overviewCache = signal<Record<string, NeighbourhoodOverview>>({});
  loadError = signal(false);

  sections = [
    {
      title: 'Housing',
      metrics: [
        { label: 'Median assessed value', getter: (ov: NeighbourhoodOverview) => '$' + (ov.housing.medianAssessedValue || 0).toLocaleString() },
        { label: 'Median year built', getter: (ov: NeighbourhoodOverview) => String(ov.housing.medianYearBuilt || '—') },
        { label: 'Garage %', getter: (ov: NeighbourhoodOverview) => (ov.housing.garagePercentage || 0) + '%' },
      ],
    },
    {
      title: 'Parks and recreation',
      metrics: [
        { label: 'Parks', getter: (ov: NeighbourhoodOverview) => String(ov.amenities.parks) },
        { label: 'Playgrounds', getter: (ov: NeighbourhoodOverview) => String(ov.amenities.playgrounds) },
        { label: 'Transit stops/km²', getter: (ov: NeighbourhoodOverview) => String(ov.amenities.transitStopsPerSqKm) },
      ],
    },
    {
      title: 'Development',
      metrics: [
        { label: 'Building permits (12mo)', getter: (ov: NeighbourhoodOverview) => String(ov.development.buildingPermits12Months) },
        { label: 'Units added (12mo)', getter: (ov: NeighbourhoodOverview) => String(ov.development.unitsAdded12Months) },
        { label: 'Trend', getter: (ov: NeighbourhoodOverview) => ov.development.trend },
      ],
    },
  ];

  selectedOverviews = computed<NeighbourhoodOverview[]>(() => {
    const cache = this.overviewCache();
    return this.selectedSlugs()
      .filter(Boolean)
      .map(slug => cache[slug!])
      .filter(Boolean);
  });

  constructor(private route: ActivatedRoute, private api: ApiService) {
    this.route.queryParamMap.subscribe(params => {
      const a = params.get('a');
      const b = params.get('b');
      const c = params.get('c');
      this.selectedSlugs.set([a, b, c]);
      [a, b, c].filter(Boolean).forEach(slug => this.loadOverview(slug!));
    });
  }

  ngOnInit(): void {
    this.api.getNeighbourhoods().subscribe({
      next: (data) => {
        this.allNeighbourhoods.set(data);
        this.loadError.set(false);
      },
      error: () => this.loadError.set(true),
    });
  }

  selectSlot(slot: number, slug: string): void {
    const current = [...this.selectedSlugs()];
    current[slot] = slug || null;
    this.selectedSlugs.set(current);
    const params: Record<string, string> = {};
    if (current[0]) params['a'] = current[0];
    if (current[1]) params['b'] = current[1];
    if (current[2]) params['c'] = current[2];
    window.history.replaceState({}, '', location.pathname + (Object.keys(params).length ? '?' + new URLSearchParams(params) : ''));
    if (slug) this.loadOverview(slug);
  }

  private loadOverview(slug: string): void {
    this.api.getNeighbourhoodDetail(slug).subscribe({
      next: (data) => {
        const cache = { ...this.overviewCache(), [slug]: data };
        this.overviewCache.set(cache);
        this.loadError.set(false);
      },
      error: () => this.loadError.set(true),
    });
  }
}
