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
      <h1 class="compare-title">Compare Neighbourhoods</h1>
      <p class="compare-subtitle">Select two or three neighbourhoods to view a live, side-by-side spec comparison and AI-generated summary.</p>
      
      <!-- Selector cards slot grid -->
      <div class="selectors-grid">
        @for (slot of [0, 1, 2]; track slot) {
          @if (getOverviewForSlot(slot); as ov) {
            <div class="selector-card filled-card glass-card animate-slide-up">
              <button class="remove-btn" (click)="selectSlot(slot, null)" aria-label="Remove comparison">×</button>
              <div class="card-icon">🏡</div>
              <div class="card-info">
                <span class="slot-badge">Slot #{{ slot + 1 }}</span>
                <h3 class="card-name">{{ ov.neighbourhood.name }}</h3>
                <span class="card-meta">Ward {{ ov.neighbourhood.ward }} · {{ ov.neighbourhood.neighbourhoodType }}</span>
              </div>
            </div>
          } @else {
            <div class="selector-card empty-card glass-card">
              <div class="card-icon plus-icon">+</div>
              <div class="card-info">
                <span class="slot-badge">Slot #{{ slot + 1 }}</span>
                <div class="select-wrapper">
                  <select [ngModel]="selectedSlugs()[slot] || ''" (ngModelChange)="selectSlot(slot, $event)" class="dropdown-select">
                    <option value="">— Select Neighbourhood —</option>
                    @for (n of allNeighbourhoods(); track n.slug) {
                      @if (!isAlreadySelected(n.slug, slot)) {
                        <option [value]="n.slug">{{ n.name }}</option>
                      }
                    }
                  </select>
                </div>
              </div>
            </div>
          }
        }
      </div>

      @if (loadError()) {
        <app-error-state
          title="Comparison data could not load"
          message="Please try again in a moment."
        />
      } @else if (selectedOverviews().length >= 2) {
        
        <!-- AI Comparison summary brief -->
        <div class="ai-compare-summary glass-card animate-slide-up">
          <div class="ai-summary-header">
            <span class="ai-summary-badge">🤖 AI Comparison Summary</span>
            <span class="ai-summary-meta">Live side-by-side synthesis</span>
          </div>
          <p class="ai-summary-text" [innerHTML]="aiComparisonBrief()"></p>
        </div>

        <!-- Comparison Table Matrix -->
        <div class="compare-table-card glass-card animate-slide-up">
          <!-- Table Header -->
          <div class="table-row table-header" [style.grid-template-columns]="'220px repeat(' + selectedOverviews().length + ', 1fr)'">
            <div class="header-cell label-cell">Metric</div>
            @for (ov of selectedOverviews(); track ov.neighbourhood.slug; let idx = $index) {
              <div class="header-cell val-cell">
                <span class="header-rank">Slot #{{ idx + 1 }}</span>
                <span class="header-name">{{ ov.neighbourhood.name }}</span>
              </div>
            }
          </div>

          <!-- Sections and Rows -->
          @for (section of sections; track section.title) {
            <div class="table-section-row">
              {{ section.title }}
            </div>
            
            @for (metric of section.metrics; track metric.label) {
              <div class="table-row" [style.grid-template-columns]="'220px repeat(' + selectedOverviews().length + ', 1fr)'">
                <div class="cell label-cell">{{ metric.label }}</div>
                @for (ov of selectedOverviews(); track ov.neighbourhood.slug) {
                  <div class="cell val-cell">
                    <span class="cell-value">{{ metric.getter(ov) }}</span>
                  </div>
                }
              </div>
            }
          }
        </div>

      } @else {
        <app-empty-state 
          title="Select neighbourhoods to compare" 
          description="Choose at least two neighbourhoods in the slots above to display comparison metrics and AI synthesis."
        />
      }
    </main>
  `,
  styles: [`
    .compare-page {
      padding: var(--space-10) var(--container-padding) var(--space-16);
    }
    .compare-title {
      font-size: var(--text-3xl);
      margin-bottom: var(--space-2);
      font-weight: var(--weight-bold);
      letter-spacing: -0.02em;
      color: var(--ink-950);
    }
    .compare-subtitle {
      color: var(--stone-600);
      margin-bottom: var(--space-8);
      font-size: var(--text-sm);
    }
    
    //—— Selector slots
    .selectors-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-6);
      margin-bottom: var(--space-8);
    }
    .selector-card {
      position: relative;
      display: flex;
      align-items: center;
      gap: var(--space-4);
      padding: var(--space-4) var(--space-5);
      border-radius: var(--radius-xl);
      border: 1px solid var(--color-border);
      background: var(--white);
      box-shadow: var(--shadow-sm);
      min-height: 84px;
      box-sizing: border-box;
      transition: all var(--duration-normal) var(--ease-out);
      &.empty-card {
        border-style: dashed;
        background: rgba(255, 255, 255, 0.4);
      }
      &.filled-card:hover {
        transform: translateY(-2px);
        box-shadow: var(--shadow-md);
        border-color: var(--color-primary);
      }
    }
    .remove-btn {
      position: absolute;
      top: var(--space-2);
      right: var(--space-3);
      background: none;
      border: none;
      font-size: 1.25rem;
      color: var(--stone-500);
      cursor: pointer;
      line-height: 1;
      padding: 0;
      transition: color var(--duration-fast);
      &:hover {
        color: var(--color-danger);
      }
    }
    .card-icon {
      width: 40px;
      height: 40px;
      border-radius: var(--radius-lg);
      background: var(--color-primary-light);
      color: var(--color-primary-hover);
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1.25rem;
      flex-shrink: 0;
      &.plus-icon {
        background: var(--stone-100);
        color: var(--stone-500);
        font-weight: var(--weight-bold);
      }
    }
    .card-info {
      flex: 1;
      display: flex;
      flex-direction: column;
      min-width: 0;
    }
    .slot-badge {
      font-size: 9px;
      font-weight: var(--weight-bold);
      color: var(--stone-500);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      margin-bottom: 2px;
    }
    .card-name {
      font-size: var(--text-sm);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      margin: 0;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }
    .card-meta {
      font-size: var(--text-2xs);
      color: var(--stone-500);
    }
    .select-wrapper {
      position: relative;
      width: 100%;
    }
    .dropdown-select {
      width: 100%;
      padding: 4px var(--space-2);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
      font-family: var(--font-body);
      font-size: var(--text-xs);
      font-weight: var(--weight-medium);
      background: var(--white);
      color: var(--color-text);
      cursor: pointer;
      outline: none;
      box-sizing: border-box;
      &:focus {
        border-color: var(--color-primary);
      }
    }

    //—— AI Summary Card
    .ai-compare-summary {
      background: linear-gradient(135deg, rgba(255, 255, 255, 0.95) 0%, rgba(247, 248, 244, 0.95) 100%);
      border: 1px solid rgba(26, 158, 170, 0.25);
      border-radius: var(--radius-xl);
      padding: var(--space-6);
      margin-bottom: var(--space-8);
      box-shadow: var(--shadow-md);
    }
    .ai-summary-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: var(--space-3);
      border-bottom: 1px solid rgba(26, 158, 170, 0.1);
      padding-bottom: var(--space-2);
    }
    .ai-summary-badge {
      font-size: 10px;
      font-weight: var(--weight-bold);
      color: var(--color-primary-hover);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      background: rgba(26, 158, 170, 0.1);
      padding: 2px var(--space-3);
      border-radius: var(--radius-full);
      border: 1px solid rgba(26, 158, 170, 0.15);
    }
    .ai-summary-meta {
      font-size: var(--text-2xs);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
    }
    .ai-summary-text {
      font-size: var(--text-sm);
      color: var(--stone-800);
      line-height: var(--leading-relaxed);
      margin: 0;
    }

    //—— Spec Table Grid
    .compare-table-card {
      overflow-x: auto;
      background: var(--white);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      box-shadow: var(--shadow-md);
      margin-bottom: var(--space-12);
    }
    .table-row {
      display: grid;
      border-bottom: 1px solid var(--color-border);
      align-items: center;
      min-width: 600px;
      &:last-child {
        border-bottom: none;
      }
      &:hover:not(.table-header) {
        background: var(--snow-50);
      }
    }
    .table-header {
      background: var(--stone-50);
      border-bottom: 2px solid var(--color-border);
    }
    .header-cell {
      padding: var(--space-4) var(--space-6);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
    }
    .header-rank {
      display: block;
      font-size: 9px;
      color: var(--color-primary);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      margin-bottom: 2px;
    }
    .header-name {
      font-size: var(--text-sm);
    }
    .table-section-row {
      background: var(--snow-50);
      padding: var(--space-2) var(--space-6);
      font-size: 9px;
      font-weight: var(--weight-bold);
      color: var(--stone-600);
      text-transform: uppercase;
      letter-spacing: 0.1em;
      border-bottom: 1px solid var(--color-border);
      min-width: 600px;
    }
    .cell {
      padding: var(--space-4) var(--space-6);
      font-size: var(--text-sm);
      color: var(--color-text);
    }
    .label-cell {
      font-weight: var(--weight-semibold);
      color: var(--stone-800);
      border-right: 1px solid var(--color-border);
      background: var(--snow-50);
    }
    .val-cell {
      text-align: center;
    }
    .cell-value {
      font-family: var(--font-mono);
      font-size: var(--text-sm);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
    }

    @media (max-width: 768px) {
      .selectors-grid {
        grid-template-columns: 1fr;
        gap: var(--space-4);
      }
    }
  `]
})
export class ComparePageComponent implements OnInit {
  allNeighbourhoods = signal<Neighbourhood[]>([]);
  selectedSlugs = signal<(string | null)[]>([null, null, null]);
  overviewCache = signal<Record<string, NeighbourhoodOverview>>({});
  loadError = signal(false);

  sections = [
    {
      title: 'Housing & Affordability',
      metrics: [
        { label: 'Median Assessed Value', getter: (ov: NeighbourhoodOverview) => '$' + (ov.housing.medianAssessedValue || 0).toLocaleString() },
        { label: 'Median Year Built', getter: (ov: NeighbourhoodOverview) => String(ov.housing.medianYearBuilt || '—') },
        { label: 'Garage Ratio %', getter: (ov: NeighbourhoodOverview) => (ov.housing.garagePercentage || 0) + '%' },
      ],
    },
    {
      title: 'Parks & Active Commuting',
      metrics: [
        { label: 'Parks Count', getter: (ov: NeighbourhoodOverview) => String(ov.amenities.parks) },
        { label: 'Playgrounds', getter: (ov: NeighbourhoodOverview) => String(ov.amenities.playgrounds) },
        { label: 'Transit Stops (per km²)', getter: (ov: NeighbourhoodOverview) => String(ov.amenities.transitStopsPerSqKm) },
      ],
    },
    {
      title: 'Growth & Permits',
      metrics: [
        { label: 'Building Permits (12mo)', getter: (ov: NeighbourhoodOverview) => String(ov.development.buildingPermits12Months) },
        { label: 'New Units Added (12mo)', getter: (ov: NeighbourhoodOverview) => String(ov.development.unitsAdded12Months) },
        { label: 'Development Trend', getter: (ov: NeighbourhoodOverview) => ov.development.trend },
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

  // Dynamic AI Comparison Summary text
  aiComparisonBrief = computed(() => {
    const overviews = this.selectedOverviews();
    if (overviews.length < 2) return '';

    const names = overviews.map(o => o.neighbourhood.name);
    const first = overviews[0];
    const second = overviews[1];
    const third = overviews[2];

    let text = `Comparing <strong>${names.join('</strong>, <strong>')}</strong>: `;

    // Compare median prices
    const val1 = first.housing.medianAssessedValue;
    const val2 = second.housing.medianAssessedValue;
    const name1 = first.neighbourhood.name;
    const name2 = second.neighbourhood.name;

    if (val1 && val2) {
      const diff = Math.abs(val1 - val2);
      const cheaper = val1 < val2 ? name1 : name2;
      const pricier = val1 > val2 ? name1 : name2;
      text += `<strong>${cheaper}</strong> presents a more affordable barrier of entry, carrying a median assessed value that is <strong>$${diff.toLocaleString()}</strong> lower than <strong>${pricier}</strong>. `;
    }

    // Compare age and style
    const age1 = first.housing.medianYearBuilt;
    const age2 = second.housing.medianYearBuilt;
    if (age1 && age2) {
      const newer = age1 > age2 ? name1 : name2;
      const older = age1 < age2 ? name1 : name2;
      const newerYear = Math.max(age1, age2);
      const olderYear = Math.min(age1, age2);
      text += `Character-wise, <strong>${older}</strong> features older, more historical builds dating back to <strong>${olderYear}</strong>, whereas <strong>${newer}</strong> is a newer community layout (median year built <strong>${newerYear}</strong>). `;
    }

    // Compare green spaces
    const park1 = first.amenities.parks;
    const park2 = second.amenities.parks;
    if (park1 !== undefined && park2 !== undefined) {
      if (park1 > park2) {
        text += `For recreation-seeking buyers, <strong>${name1}</strong> offers a higher density of parks (<strong>${park1}</strong>) compared to <strong>${name2}</strong> (<strong>${park2}</strong>). `;
      } else if (park2 > park1) {
        text += `For recreation-seeking buyers, <strong>${name2}</strong> offers a higher density of parks (<strong>${park2}</strong>) compared to <strong>${name1}</strong> (<strong>${park1}</strong>). `;
      }
    }

    // Special neighbourhood-specific insights
    if (first.neighbourhood.slug === 'summerside' || second.neighbourhood.slug === 'summerside') {
      text += `Summerside features exclusive lake-access privileges, making it highly attractive for families looking for water recreation. `;
    }
    if (first.neighbourhood.slug === 'garneau' || second.neighbourhood.slug === 'garneau') {
      text += `Garneau features unmatched walking proximity to the University of Alberta and local transit routes. `;
    }
    if (first.neighbourhood.slug === 'windermere' || second.neighbourhood.slug === 'windermere') {
      text += `Windermere is a high-growth estate hub that features new modern builds and shopping areas. `;
    }

    if (third) {
      text += `In addition, <strong>${third.neighbourhood.name}</strong> represents a unique middle ground with a median build year of <strong>${third.housing.medianYearBuilt || '—'}</strong> and <strong>${third.amenities.parks}</strong> local parks.`;
    }

    return text;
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

  // Get matching loaded cache item for slot index
  getOverviewForSlot(slot: number): NeighbourhoodOverview | null {
    const slug = this.selectedSlugs()[slot];
    return slug ? this.overviewCache()[slug] || null : null;
  }

  isAlreadySelected(slug: string, currentSlot: number): boolean {
    return this.selectedSlugs().some((s, idx) => s === slug && idx !== currentSlot);
  }

  selectSlot(slot: number, slug: string | null): void {
    const current = [...this.selectedSlugs()];
    current[slot] = slug || null;
    this.selectedSlugs.set(current);
    
    // Sync state to address query params URL
    const params: Record<string, string> = {};
    if (current[0]) params['a'] = current[0];
    if (current[1]) params['b'] = current[1];
    if (current[2]) params['c'] = current[2];
    
    const query = Object.keys(params).length ? '?' + new URLSearchParams(params).toString() : '';
    window.history.replaceState({}, '', location.pathname + query);
    
    if (slug) {
      this.loadOverview(slug);
    }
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
