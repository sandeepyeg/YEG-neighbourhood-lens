import { Component, computed, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MetricCardComponent } from '../../shared/components/metric-card/metric-card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PersonalFitBuilderComponent } from '../../shared/components/personal-fit-builder/personal-fit-builder.component';
import {
  neighbourhoodFixtures,
  housingFixtures,
  amenitiesFixtures,
  developmentFixtures,
  disruptionsFixtures,
  serviceRequestFixtures,
  percentilesFixtures,
} from '../../core/state/fixtures';
import type { PersonalFitPreference } from '../../models/neighbourhood.model';

@Component({
  selector: 'app-compare-page',
  imports: [FormsModule, EmptyStateComponent, PersonalFitBuilderComponent],
  template: `
    <main class="compare-page container">
      <h1 class="compare-title">Compare neighbourhoods</h1>
      <p class="compare-subtitle">Select two or three neighbourhoods and set your priorities to see what matters.</p>

      <!-- Selector -->
      <div class="selectors">
        @for (slot of [0, 1, 2]; track slot) {
          <select
            class="selector"
            [ngModel]="selectedSlugs()[slot] || ''"
            (ngModelChange)="selectSlot(slot, $event)"
          >
            <option value="">— {{ slot === 0 ? 'First' : slot === 1 ? 'Second' : 'Third' }} neighbourhood —</option>
            @for (n of neighbourhoodFixtures; track n.slug) {
              <option [value]="n.slug">{{ n.name }}</option>
            }
          </select>
        }
      </div>

      @if (selectedNeighbourhoods().length >= 2) {
        <!-- Priorities -->
        <section class="section-priorities">
          @if (selectedNeighbourhoods()[0]) {
            <app-personal-fit-builder
              [slug]="selectedNeighbourhoods()[0].slug"
              [percentiles]="percentilesFixtures[selectedNeighbourhoods()[0].slug]"
            />
          }
        </section>

        <!-- Housing -->
        <section class="compare-section">
          <h2>Housing</h2>
          <div class="compare-grid" [style.grid-template-columns]="'repeat(' + selectedNeighbourhoods().length + ', 1fr)'">
            @for (n of selectedNeighbourhoods(); track n.slug) {
              <div class="compare-col">
                <h3 class="col-name">{{ n.name }}</h3>
                <div class="col-metrics">
                  <div class="col-metric">
                    <span class="col-label">Median assessment</span>
                    <span class="col-value">{{ formatCurrency(housingFixtures[n.slug]?.medianAssessedValue) }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Middle 50% range</span>
                    <span class="col-value">{{ formatCurrency(housingFixtures[n.slug]?.lowerQuartileValue) }} – {{ formatCurrency(housingFixtures[n.slug]?.upperQuartileValue) }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Median year built</span>
                    <span class="col-value">{{ housingFixtures[n.slug]?.medianYearBuilt }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Garage</span>
                    <span class="col-value">{{ housingFixtures[n.slug]?.garagePercentage }}%</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Single detached</span>
                    <span class="col-value">{{ housingFixtures[n.slug]?.singleDetachedPercentage }}%</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Apartments</span>
                    <span class="col-value">{{ housingFixtures[n.slug]?.apartmentPercentage }}%</span>
                  </div>
                </div>
              </div>
            }
          </div>
        </section>

        <!-- Parks -->
        <section class="compare-section">
          <h2>Parks and recreation</h2>
          <div class="compare-grid" [style.grid-template-columns]="'repeat(' + selectedNeighbourhoods().length + ', 1fr)'">
            @for (n of selectedNeighbourhoods(); track n.slug) {
              <div class="compare-col">
                <div class="col-metrics">
                  <div class="col-metric">
                    <span class="col-label">Parks</span>
                    <span class="col-value">{{ amenitiesFixtures[n.slug]?.parks }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Playgrounds</span>
                    <span class="col-value">{{ amenitiesFixtures[n.slug]?.playgrounds }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Accessible playgrounds</span>
                    <span class="col-value">{{ amenitiesFixtures[n.slug]?.accessiblePlaygrounds }}</span>
                  </div>
                </div>
              </div>
            }
          </div>
        </section>

        <!-- Transit -->
        <section class="compare-section">
          <h2>Transit</h2>
          <div class="compare-grid" [style.grid-template-columns]="'repeat(' + selectedNeighbourhoods().length + ', 1fr)'">
            @for (n of selectedNeighbourhoods(); track n.slug) {
              <div class="compare-col">
                <div class="col-metrics">
                  <div class="col-metric">
                    <span class="col-label">Transit stops</span>
                    <span class="col-value">{{ amenitiesFixtures[n.slug]?.transitStops }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Stops per km²</span>
                    <span class="col-value">{{ amenitiesFixtures[n.slug]?.transitStopsPerSqKm }}</span>
                  </div>
                </div>
              </div>
            }
          </div>
        </section>

        <!-- Development -->
        <section class="compare-section">
          <h2>Development</h2>
          <div class="compare-grid" [style.grid-template-columns]="'repeat(' + selectedNeighbourhoods().length + ', 1fr)'">
            @for (n of selectedNeighbourhoods(); track n.slug) {
              <div class="compare-col">
                <div class="col-metrics">
                  <div class="col-metric">
                    <span class="col-label">Building permits</span>
                    <span class="col-value">{{ developmentFixtures[n.slug]?.buildingPermits12Months }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Development permits</span>
                    <span class="col-value">{{ developmentFixtures[n.slug]?.developmentPermits12Months }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Units added</span>
                    <span class="col-value">{{ developmentFixtures[n.slug]?.unitsAdded12Months }}</span>
                  </div>
                  <div class="col-metric">
                    <span class="col-label">Trend</span>
                    <span class="col-value">{{ developmentFixtures[n.slug]?.trend }}</span>
                  </div>
                </div>
              </div>
            }
          </div>
        </section>

        <!-- Disruptions -->
        <section class="compare-section">
          <h2>Construction disruption</h2>
          <div class="compare-grid" [style.grid-template-columns]="'repeat(' + selectedNeighbourhoods().length + ', 1fr)'">
            @for (n of selectedNeighbourhoods(); track n.slug) {
              <div class="compare-col">
                <div class="col-metrics">
                  <div class="col-metric">
                    <span class="col-label">Active disruptions</span>
                    <span class="col-value">{{ activeDisruptionCount(n.slug) }}</span>
                  </div>
                </div>
              </div>
            }
          </div>
        </section>

        <!-- Service -->
        <section class="compare-section">
          <h2>Community service requests</h2>
          <div class="compare-grid" [style.grid-template-columns]="'repeat(' + selectedNeighbourhoods().length + ', 1fr)'">
            @for (n of selectedNeighbourhoods(); track n.slug) {
              <div class="compare-col">
                <div class="col-metrics">
                  @for (sr of serviceRequestFixtures[n.slug] || []; track sr.category) {
                    <div class="col-metric">
                      <span class="col-label">{{ sr.category }}</span>
                      <span class="col-value">{{ sr.requestsPerThousand }}/1000</span>
                    </div>
                  }
                </div>
              </div>
            }
          </div>
        </section>
      } @else {
        <app-empty-state
          title="Select neighbourhoods to compare"
          description="Choose at least two neighbourhoods above to see a side-by-side comparison."
        />
      }
    </main>
  `,
  styles: [`
    .compare-page {
      padding: var(--space-12) var(--container-padding);
    }
    .compare-title {
      margin-bottom: var(--space-2);
    }
    .compare-subtitle {
      color: var(--color-text-secondary);
      margin-bottom: var(--space-8);
    }

    .selectors {
      display: flex;
      gap: var(--space-4);
      margin-bottom: var(--space-12);
      flex-wrap: wrap;
    }
    .selector {
      flex: 1;
      min-width: 200px;
      padding: var(--space-3) var(--space-4);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
      font-family: var(--font-body);
      font-size: var(--text-sm);
      background: var(--color-bg-surface);
      cursor: pointer;
      &:focus {
        border-color: var(--color-primary);
        outline: none;
      }
    }

    .section-priorities {
      margin-bottom: var(--space-12);
    }

    .compare-section {
      margin-bottom: var(--space-12);
      h2 {
        font-size: var(--text-2xl);
        margin-bottom: var(--space-6);
      }
    }

    .compare-grid {
      display: grid;
      gap: var(--space-4);
    }
    .compare-col {
      background: var(--color-bg-surface);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-lg);
      padding: var(--space-6);
    }
    .col-name {
      font-size: var(--text-lg);
      margin-bottom: var(--space-4);
      padding-bottom: var(--space-3);
      border-bottom: 1px solid var(--color-border);
    }
    .col-metrics {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
    }
    .col-metric {
      display: flex;
      flex-direction: column;
      gap: var(--space-1);
    }
    .col-label {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
    }
    .col-value {
      font-family: var(--font-mono);
      font-size: var(--text-base);
      font-weight: var(--weight-semibold);
    }
  `]
})
export class ComparePageComponent {
  neighbourhoodFixtures = neighbourhoodFixtures;
  housingFixtures = housingFixtures;
  amenitiesFixtures = amenitiesFixtures;
  developmentFixtures = developmentFixtures;
  disruptionsFixtures = disruptionsFixtures;
  serviceRequestFixtures = serviceRequestFixtures;
  percentilesFixtures = percentilesFixtures;

  selectedSlugs = signal<(string | null)[]>([null, null, null]);

  selectedNeighbourhoods = computed(() =>
    this.selectedSlugs()
      .map((slug) => neighbourhoodFixtures.find((n) => n.slug === slug))
      .filter((n): n is NonNullable<typeof n> => n != null)
  );

  constructor(private route: ActivatedRoute) {
    this.route.queryParamMap.subscribe((params) => {
      const a = params.get('a');
      const b = params.get('b');
      const c = params.get('c');
      this.selectedSlugs.set([a, b, c]);
    });
  }

  selectSlot(slot: number, slug: string): void {
    const current = [...this.selectedSlugs()];
    current[slot] = slug || null;
    this.selectedSlugs.set(current);
    this.updateUrl(current);
  }

  private updateUrl(slugs: (string | null)[]): void {
    const params: Record<string, string> = {};
    if (slugs[0]) params['a'] = slugs[0];
    if (slugs[1]) params['b'] = slugs[1];
    if (slugs[2]) params['c'] = slugs[2];
    const qs = new URLSearchParams(params).toString();
    window.history.replaceState({}, '', `${location.pathname}${qs ? '?' + qs : ''}`);
  }

  activeDisruptionCount(slug: string): number {
    return (disruptionsFixtures[slug] || []).filter((d) => d.status === 'Active').length;
  }

  formatCurrency(value: number | undefined): string {
    return value ? '$' + value.toLocaleString() : '—';
  }
}
