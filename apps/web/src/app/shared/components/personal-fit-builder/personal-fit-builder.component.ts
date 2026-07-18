import { Component, Input, computed, signal } from '@angular/core';

interface PreferenceControl {
  key: string;
  label: string;
  description: string;
}

const PREFERENCES: PreferenceControl[] = [
  { key: 'parks', label: 'Parks and playgrounds', description: 'More parks and playgrounds nearby' },
  { key: 'transit', label: 'Transit access', description: 'Higher density of transit stops' },
  { key: 'newerHousing', label: 'Newer housing', description: 'More recently built homes' },
  { key: 'assessmentRange', label: 'Lower assessment range', description: 'More affordable assessed values' },
  { key: 'lowDisruption', label: 'Less active construction', description: 'Fewer current traffic disruptions' },
  { key: 'communityAmenities', label: 'Nearby schools and libraries', description: 'More schools and libraries' },
  { key: 'developmentActivity', label: 'Active development', description: 'More building and development activity' },
];

@Component({
  selector: 'app-personal-fit-builder',
  template: `
    <h2 class="title">What matters most to you?</h2>
    <p class="subtitle">Adjust the sliders based on your priorities. We'll calculate how well this neighbourhood matches.</p>

    @if (!needsMorePriorities()) {
      <div class="preferences">
        @for (pref of preferences; track pref.key) {
          <div class="pref-row">
            <div class="pref-header">
              <span class="pref-label">{{ pref.label }}</span>
              <span class="pref-value">{{ weights[pref.key]() }}</span>
            </div>
            <input
              type="range"
              min="0"
              max="5"
              step="1"
              [value]="weights[pref.key]()"
              (input)="setWeight(pref.key, $any($event.target).valueAsNumber)"
              class="pref-slider"
              [attr.aria-label]="pref.label"
            />
            <span class="pref-hint">{{ pref.description }}</span>
          </div>
        }
      </div>

      <div class="fit-result animate-fade-in">
        <div class="fit-badge-container">
          <span class="fit-badge" [class]="fitBadgeClass()">{{ fitBadgeText() }}</span>
        </div>
        <div class="fit-score">
          <span class="fit-number" [style.color]="fitColor()">{{ personalFitScore() }}</span>
          <span class="fit-label">/ 100</span>
        </div>
        <p class="fit-based">Based only on the priorities you selected</p>
        <p class="fit-disclaimer">This is a personal preference match, not a neighbourhood-quality rating.</p>

        @if (breakdown().length) {
          <details class="fit-breakdown">
            <summary>See how this was calculated</summary>
            <div class="breakdown-table">
              @for (item of breakdown(); track item.label) {
                <div class="breakdown-row">
                  <span class="breakdown-label">{{ item.label }}</span>
                  <span class="breakdown-metric">{{ item.metricValue.toFixed(0) }}</span>
                  <span class="breakdown-contrib">+{{ item.contribution.toFixed(0) }}</span>
                </div>
              }
            </div>
          </details>
        }
      </div>
    } @else {
      <p class="insufficient">Select at least two priorities above to see your personal fit.</p>
    }
  `,
  styles: [`
    .title {
      font-size: var(--text-2xl);
      margin-bottom: var(--space-3);
    }
    .subtitle {
      color: var(--color-text-secondary);
      margin-bottom: var(--space-8);
    }
    .insufficient {
      text-align: center;
      color: var(--stone-500);
      padding: var(--space-8);
    }

    .preferences {
      display: flex;
      flex-direction: column;
      gap: var(--space-6);
      margin-bottom: var(--space-10);
    }
    .pref-row {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }
    .pref-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .pref-label {
      font-size: var(--text-sm);
      font-weight: var(--weight-medium);
    }
    .pref-value {
      font-family: var(--font-mono);
      font-size: var(--text-sm);
      font-weight: var(--weight-semibold);
      color: var(--color-primary);
    }
    .pref-slider {
      -webkit-appearance: none;
      width: 100%;
      height: 8px;
      border-radius: var(--radius-full);
      background: var(--stone-200);
      outline: none;
      transition: background 0.3s;
      &::-webkit-slider-thumb {
        -webkit-appearance: none;
        appearance: none;
        width: 18px;
        height: 18px;
        border-radius: 50%;
        background: var(--color-primary);
        cursor: pointer;
        transition: transform 0.1s;
        border: 2px solid var(--white);
        box-shadow: var(--shadow-sm);
        &:hover {
          transform: scale(1.15);
        }
      }
      &::-moz-range-thumb {
        width: 18px;
        height: 18px;
        border-radius: 50%;
        background: var(--color-primary);
        cursor: pointer;
        transition: transform 0.1s;
        border: 2px solid var(--white);
        box-shadow: var(--shadow-sm);
        &:hover {
          transform: scale(1.15);
        }
      }
    }
    .pref-hint {
      font-size: var(--text-xs);
      color: var(--stone-500);
    }

    .fit-result {
      background: var(--ink-900);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-8);
      text-align: center;
      color: var(--color-text-inverse);
      box-shadow: var(--shadow-md);
    }
    .fit-badge-container {
      margin-bottom: var(--space-3);
    }
    .fit-badge {
      display: inline-block;
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      padding: var(--space-1) var(--space-3);
      border-radius: var(--radius-full);
      &.badge-emerald {
        background: rgba(52, 116, 92, 0.15);
        color: var(--spruce-400);
        border: 1px solid rgba(52, 116, 92, 0.3);
      }
      &.badge-teal {
        background: rgba(26, 158, 170, 0.15);
        color: var(--color-primary);
        border: 1px solid rgba(26, 158, 170, 0.3);
      }
      &.badge-gold {
        background: rgba(229, 169, 61, 0.15);
        color: var(--prairie-300);
        border: 1px solid rgba(229, 169, 61, 0.3);
      }
      &.badge-coral {
        background: rgba(229, 107, 93, 0.15);
        color: var(--coral-300);
        border: 1px solid rgba(229, 107, 93, 0.3);
      }
    }
    .fit-score {
      display: flex;
      align-items: baseline;
      justify-content: center;
      gap: var(--space-2);
      margin-bottom: var(--space-2);
    }
    .fit-number {
      font-family: var(--font-mono);
      font-size: 3.5rem;
      font-weight: var(--weight-bold);
      color: var(--color-primary);
    }
    .fit-label {
      font-size: var(--text-xl);
      color: var(--stone-500);
    }
    .fit-name {
      font-size: var(--text-lg);
      font-weight: var(--weight-medium);
      margin-bottom: var(--space-1);
    }
    .fit-based {
      font-size: var(--text-sm);
      color: var(--stone-500);
    }
    .fit-disclaimer {
      font-size: var(--text-xs);
      color: var(--stone-700);
      margin-top: var(--space-4);
      max-width: 400px;
      margin-left: auto;
      margin-right: auto;
    }

    .fit-breakdown {
      margin-top: var(--space-6);
      summary {
        font-size: var(--text-sm);
        color: var(--stone-500);
        cursor: pointer;
      }
    }
    .breakdown-table {
      margin-top: var(--space-4);
      background: var(--ink-800);
      border-radius: var(--radius-md);
      padding: var(--space-4);
    }
    .breakdown-row {
      display: flex;
      justify-content: space-between;
      padding: var(--space-2) 0;
      font-size: var(--text-xs);
      font-family: var(--font-mono);
      border-bottom: 1px solid var(--ink-700);
      &:last-child { border-bottom: none; }
    }
    .breakdown-label { color: var(--stone-100); }
    .breakdown-metric { color: var(--stone-500); }
    .breakdown-contrib { color: var(--color-primary); }
  `]
})
export class PersonalFitBuilderComponent {
  @Input({ required: true }) slug!: string;
  @Input({ required: true }) percentiles!: Record<string, number>;

  preferences = PREFERENCES;

  weights: Record<string, ReturnType<typeof signal<number>>> = {};
  constructor() {
    for (const p of PREFERENCES) {
      this.weights[p.key] = signal(0);
    }
  }

  setWeight(key: string, value: number): void {
    this.weights[key].set(value);
  }

  needsMorePriorities = computed(() => {
    const active = PREFERENCES.filter((p) => this.weights[p.key]() > 0);
    return active.length < 2;
  });

  personalFitScore = computed(() => {
    if (this.needsMorePriorities()) return 0;

    const p = this.percentiles;
    const w = this.weights;

    // Metric mapping: preference key → percentile key + whether lower is better
    const metrics: { key: string; lowerBetter: boolean }[] = [
      { key: 'parks', lowerBetter: false },
      { key: 'playgrounds', lowerBetter: false },
      { key: 'transitStopsPerSqKm', lowerBetter: false },
      { key: 'nearestLibraryKm', lowerBetter: true },
      { key: 'medianYearBuilt', lowerBetter: false },
      { key: 'medianAssessedValue', lowerBetter: false },
      { key: 'buildingPermits12Months', lowerBetter: false },
      { key: 'activeDisruptions', lowerBetter: true },
    ];

    // Preference to metric mapping
    const prefToMetricMap: Record<string, string[]> = {
      parks: ['parks', 'playgrounds'],
      transit: ['transitStopsPerSqKm'],
      newerHousing: ['medianYearBuilt'],
      assessmentRange: ['medianAssessedValue'],
      lowDisruption: ['activeDisruptions'],
      communityAmenities: ['nearestLibraryKm'],
      developmentActivity: ['buildingPermits12Months'],
    };

    let totalWeight = 0;
    let totalContribution = 0;

    for (const pref of PREFERENCES) {
      const weight = w[pref.key]();
      if (weight === 0) continue;

      const metricKeys = prefToMetricMap[pref.key] || [];
      if (metricKeys.length === 0) continue;

      // Average the mapped percentiles
      let avgAdjusted = 0;
      for (const mk of metricKeys) {
        const np = p[mk] ?? 0.5;
        // For "lower is better", invert the percentile
        const isLower = metrics.find(m => m.key === mk)?.lowerBetter ?? false;
        avgAdjusted += isLower ? (1 - np) : np;
      }
      avgAdjusted /= metricKeys.length;

      totalContribution += avgAdjusted * weight;
      totalWeight += weight;
    }

    if (totalWeight === 0) return 0;
    return Math.round((totalContribution / totalWeight) * 100);
  });

  breakdown = computed(() => {
    const p = this.percentiles;
    const w = this.weights;

    const prefToMetricMap: Record<string, string[]> = {
      parks: ['parks', 'playgrounds'],
      transit: ['transitStopsPerSqKm'],
      newerHousing: ['medianYearBuilt'],
      assessmentRange: ['medianAssessedValue'],
      lowDisruption: ['activeDisruptions'],
      communityAmenities: ['nearestLibraryKm'],
      developmentActivity: ['buildingPermits12Months'],
    };

    const lowerBetter = new Set(['medianAssessedValue', 'activeDisruptions', 'nearestLibraryKm']);

    return PREFERENCES
      .filter((pref) => w[pref.key]() > 0)
      .map((pref) => {
        const weight = w[pref.key]();
        const metricKeys = prefToMetricMap[pref.key] || [];
        let avgPercentile = 0;
        for (const mk of metricKeys) {
          const np = p[mk] ?? 0.5;
          avgPercentile += lowerBetter.has(mk) ? (1 - np) : np;
        }
        avgPercentile /= metricKeys.length || 1;

        const contribution = (avgPercentile * weight / 5) * 100;

        return {
          label: pref.label,
          metricValue: avgPercentile * 100,
          percentile: avgPercentile,
          adjustedValue: avgPercentile,
          weight,
          contribution,
        };
      });
  });

  fitBadgeClass = computed(() => {
    const score = this.personalFitScore();
    if (score >= 85) return 'badge-emerald';
    if (score >= 70) return 'badge-teal';
    if (score >= 50) return 'badge-gold';
    return 'badge-coral';
  });

  fitBadgeText = computed(() => {
    const score = this.personalFitScore();
    if (score >= 85) return 'Excellent Match';
    if (score >= 70) return 'Good Match';
    if (score >= 50) return 'Moderate Match';
    return 'Weak Match';
  });

  fitColor = computed(() => {
    const score = this.personalFitScore();
    if (score >= 85) return 'var(--spruce-400)';
    if (score >= 70) return 'var(--color-primary)';
    if (score >= 50) return 'var(--prairie-300)';
    return 'var(--coral-300)';
  });
}
