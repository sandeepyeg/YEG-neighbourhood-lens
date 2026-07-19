import { Component, Input, computed, signal } from '@angular/core';

interface PreferenceControl {
  key: string;
  label: string;
  description: string;
}

const PREFERENCES: PreferenceControl[] = [
  { key: 'parks', label: 'Parks & playgrounds', description: 'More parks and playgrounds nearby' },
  { key: 'transit', label: 'Transit access', description: 'Higher density of transit stops' },
  { key: 'newerHousing', label: 'Newer housing', description: 'More recently built homes' },
  { key: 'assessmentRange', label: 'Affordable assessed values', description: 'More affordable assessed values' },
  { key: 'lowDisruption', label: 'Less construction', description: 'Fewer active traffic disruptions' },
  { key: 'communityAmenities', label: 'Schools & libraries', description: 'More schools and libraries' },
  { key: 'developmentActivity', label: 'Active development', description: 'More building permit activity' },
];

@Component({
  selector: 'app-personal-fit-builder',
  template: `
    <div class="fit-builder-container">
      <!-- Left Inputs Column -->
      <div class="builder-inputs">
        <h2 class="title">What matters most to you?</h2>
        <p class="subtitle">
          Click any card to cycle its priority: <strong>Not Important</strong> ➔ <strong>⭐ Important</strong> ➔ <strong>🔥 Essential</strong>. 
          We'll instantly calculate a personalized compatibility score.
        </p>

        <div class="preferences-grid">
          @for (pref of preferences; track pref.key) {
            <div
              class="pref-chip-card"
              [class.active-important]="weights[pref.key]() === 3"
              [class.active-essential]="weights[pref.key]() === 5"
              (click)="cycleWeight(pref.key)"
            >
              <div class="pref-chip-header">
                <span class="pref-emoji">{{ getEmoji(pref.key) }}</span>
                <div class="pref-chip-text">
                  <span class="pref-title">{{ pref.label }}</span>
                  <span class="pref-desc">{{ pref.description }}</span>
                </div>
              </div>
              <div class="pref-status-indicator">
                @if (weights[pref.key]() === 0) {
                  <span class="status-lbl">Not important</span>
                } @else if (weights[pref.key]() === 3) {
                  <span class="status-lbl important-lbl">⭐ Important</span>
                } @else if (weights[pref.key]() === 5) {
                  <span class="status-lbl essential-lbl">🔥 Essential</span>
                }
              </div>
            </div>
          }
        </div>
      </div>

      <!-- Right Output Column -->
      <div class="builder-output">
        @if (!needsMorePriorities()) {
          <div class="fit-result animate-fade-in">
            <div>
              <h3 class="output-title">Your Fit Compatibility</h3>
              
              <!-- Circular Progress Gauge -->
              <div class="radial-progress-container">
                <svg class="radial-ring" viewBox="0 0 120 120">
                  <circle class="ring-bg" cx="60" cy="60" r="50" fill="none" stroke-width="8"></circle>
                  <circle
                    class="ring-active"
                    cx="60"
                    cy="60"
                    r="50"
                    fill="none"
                    stroke-width="8"
                    [attr.stroke-dasharray]="314.16"
                    [attr.stroke-dashoffset]="314.16 - (personalFitScore() / 100 * 314.16)"
                    [style.stroke]="fitColor()"
                  ></circle>
                </svg>
                <div class="radial-text">
                  <span class="score-number">{{ personalFitScore() }}</span>
                  <span class="score-pct">%</span>
                </div>
              </div>

              <div class="fit-badge-container">
                <span class="fit-badge" [class]="fitBadgeClass()">{{ fitBadgeText() }}</span>
              </div>
            </div>

            <!-- Detailed matches list -->
            <div class="matched-priorities">
              <h4>Matched Priorities</h4>
              <div class="priority-matching-list">
                @for (item of breakdown(); track item.label) {
                  <div class="match-item-row">
                    <span class="match-item-icon" [class.high-match]="item.adjustedValue >= 0.6" [class.med-match]="item.adjustedValue >= 0.35 && item.adjustedValue < 0.6" [class.low-match]="item.adjustedValue < 0.35">
                      @if (item.adjustedValue >= 0.6) { ✓ } @else if (item.adjustedValue >= 0.35) { ⚡ } @else { ✕ }
                    </span>
                    <div class="match-item-info">
                      <span class="match-item-lbl">{{ item.label }}</span>
                      <span class="match-item-score">
                        @if (item.adjustedValue >= 0.6) { Excellent Match } @else if (item.adjustedValue >= 0.35) { Good Match } @else { Below target }
                      </span>
                    </div>
                  </div>
                }
              </div>
            </div>
            
            <p class="fit-disclaimer">This calculation aggregates percentiles of selected metrics relative to all YEG neighbourhoods.</p>
          </div>
        } @else {
          <div class="insufficient-output">
            <div class="insufficient-icon">⚖️</div>
            <h3>Compatibility Analyzer</h3>
            <p>Select 2 or more priorities on the left to analyze how well this area matches what matters to you.</p>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .fit-builder-container {
      display: grid;
      grid-template-columns: 1.2fr 0.8fr;
      gap: var(--space-8);
      align-items: stretch;
    }
    
    .title {
      font-size: var(--text-xl);
      font-weight: var(--weight-bold);
      margin-bottom: var(--space-1);
      color: var(--ink-950);
    }
    .subtitle {
      font-size: var(--text-xs);
      color: var(--stone-500);
      margin-bottom: var(--space-6);
    }
    
    .preferences-grid {
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
    }
    
    .pref-chip-card {
      background: var(--white);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-lg);
      padding: var(--space-3) var(--space-4);
      cursor: pointer;
      display: flex;
      justify-content: space-between;
      align-items: center;
      transition: all var(--duration-normal) var(--ease-out);
      user-select: none;
      
      &:hover {
        border-color: var(--color-primary-light);
        background: var(--snow-50);
        transform: translateX(3px);
      }
      
      &.active-important {
        border-color: var(--color-primary);
        background: rgba(26, 158, 170, 0.04);
        box-shadow: 0 2px 8px rgba(26, 158, 170, 0.05);
      }
      
      &.active-essential {
        border-color: var(--prairie-400);
        background: rgba(229, 169, 61, 0.04);
        box-shadow: 0 2px 10px rgba(229, 169, 61, 0.08);
      }
    }
    
    .pref-chip-header {
      display: flex;
      align-items: center;
      gap: var(--space-3);
    }
    .pref-emoji {
      font-size: 1.4rem;
      display: flex;
      align-items: center;
      justify-content: center;
      width: 32px;
      height: 32px;
      background: var(--stone-100);
      border-radius: var(--radius-md);
    }
    .pref-chip-text {
      display: flex;
      flex-direction: column;
    }
    .pref-title {
      font-size: var(--text-sm);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
    }
    .pref-desc {
      font-size: 10px;
      color: var(--stone-500);
    }
    
    .pref-status-indicator {
      .status-lbl {
        font-size: 10px;
        font-weight: var(--weight-bold);
        padding: 4px var(--space-3);
        border-radius: var(--radius-full);
        background: var(--stone-100);
        color: var(--stone-500);
        transition: all var(--duration-fast);
      }
      .important-lbl {
        background: rgba(26, 158, 170, 0.12);
        color: var(--color-primary-hover);
      }
      .essential-lbl {
        background: rgba(229, 169, 61, 0.12);
        color: var(--prairie-600);
      }
    }

    /* Output Column Styles */
    .builder-output {
      display: flex;
      flex-direction: column;
      height: 100%;
    }
    
    .fit-result {
      background: var(--ink-950);
      border-radius: var(--radius-xl);
      padding: var(--space-6);
      text-align: center;
      color: var(--white);
      height: 100%;
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      border: 1px solid rgba(255, 255, 255, 0.05);
      box-shadow: var(--shadow-lg);
      box-sizing: border-box;
    }
    
    .output-title {
      font-size: var(--text-sm);
      font-weight: var(--weight-bold);
      color: var(--stone-400);
      margin-bottom: var(--space-1);
    }
    
    .radial-progress-container {
      position: relative;
      width: 120px;
      height: 120px;
      margin: var(--space-4) auto;
    }
    .radial-ring {
      width: 100%;
      height: 100%;
      transform: rotate(-90deg);
    }
    .ring-bg {
      stroke: rgba(255, 255, 255, 0.08);
    }
    .ring-active {
      stroke-linecap: round;
      transition: stroke-dashoffset var(--duration-slow) var(--ease-out);
    }
    .radial-text {
      position: absolute;
      inset: 0;
      display: flex;
      align-items: center;
      justify-content: center;
      font-weight: var(--weight-bold);
      color: var(--white);
      padding-top: var(--space-1);
    }
    .score-number {
      font-size: 2.25rem;
      font-family: var(--font-mono);
      line-height: 1;
    }
    .score-pct {
      font-size: var(--text-sm);
      margin-left: 1px;
      color: var(--stone-400);
    }
    
    .fit-badge-container {
      margin-bottom: var(--space-4);
    }
    .fit-badge {
      display: inline-block;
      font-size: 10px;
      font-weight: var(--weight-bold);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      padding: var(--space-1) var(--space-3);
      border-radius: var(--radius-full);
      &.badge-emerald {
        background: rgba(52, 116, 92, 0.2);
        color: var(--spruce-400);
        border: 1px solid rgba(52, 116, 92, 0.4);
      }
      &.badge-teal {
        background: rgba(26, 158, 170, 0.2);
        color: var(--color-primary-light);
        border: 1px solid rgba(26, 158, 170, 0.4);
      }
      &.badge-gold {
        background: rgba(229, 169, 61, 0.2);
        color: var(--prairie-300);
        border: 1px solid rgba(229, 169, 61, 0.4);
      }
      &.badge-coral {
        background: rgba(229, 107, 93, 0.2);
        color: var(--coral-300);
        border: 1px solid rgba(229, 107, 93, 0.4);
      }
    }

    .matched-priorities {
      margin-top: var(--space-2);
      border-top: 1px solid rgba(255, 255, 255, 0.08);
      padding-top: var(--space-4);
      text-align: left;
      
      h4 {
        font-size: 11px;
        font-weight: var(--weight-bold);
        text-transform: uppercase;
        color: var(--stone-400);
        letter-spacing: 0.05em;
        margin-bottom: var(--space-3);
      }
    }
    
    .priority-matching-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-2-5);
      max-height: 180px;
      overflow-y: auto;
      padding-right: var(--space-1);
    }
    
    .match-item-row {
      display: flex;
      align-items: center;
      gap: var(--space-3);
    }
    .match-item-icon {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 18px;
      height: 18px;
      border-radius: 50%;
      font-size: 10px;
      font-weight: var(--weight-bold);
      flex-shrink: 0;
      
      &.high-match {
        background: rgba(52, 116, 92, 0.2);
        color: var(--spruce-400);
      }
      &.med-match {
        background: rgba(229, 169, 61, 0.15);
        color: var(--prairie-300);
      }
      &.low-match {
        background: rgba(229, 107, 93, 0.2);
        color: var(--coral-300);
      }
    }
    
    .match-item-info {
      display: flex;
      flex-direction: column;
    }
    .match-item-lbl {
      font-size: var(--text-xs);
      font-weight: var(--weight-semibold);
      color: var(--white);
    }
    .match-item-score {
      font-size: 10px;
      color: var(--stone-400);
    }
    
    .fit-disclaimer {
      font-size: 9px;
      color: var(--stone-500);
      line-height: 1.3;
      margin-top: var(--space-4);
    }
    
    .insufficient-output {
      background: rgba(8, 21, 28, 0.015);
      border: 1px dashed var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-8) var(--space-6);
      text-align: center;
      color: var(--stone-500);
      height: 100%;
      display: flex;
      flex-direction: column;
      justify-content: center;
      align-items: center;
      gap: var(--space-3);
      box-sizing: border-box;
      
      .insufficient-icon {
        font-size: 2.5rem;
        display: flex;
        align-items: center;
        justify-content: center;
        width: 64px;
        height: 64px;
        background: var(--stone-100);
        border-radius: 50%;
        margin-bottom: var(--space-2);
      }
      
      h3 {
        font-size: var(--text-base);
        font-weight: var(--weight-bold);
        color: var(--ink-950);
        margin: 0;
      }
      
      p {
        font-size: var(--text-xs);
        line-height: var(--leading-relaxed);
        max-width: 240px;
        margin: 0;
      }
    }

    @media (max-width: 768px) {
      .fit-builder-container {
        grid-template-columns: 1fr;
        gap: var(--space-6);
      }
    }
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

  cycleWeight(key: string): void {
    const current = this.weights[key]();
    if (current === 0) {
      this.weights[key].set(3); // Important
    } else if (current === 3) {
      this.weights[key].set(5); // Essential
    } else {
      this.weights[key].set(0); // Off
    }
  }

  getEmoji(key: string): string {
    switch (key) {
      case 'parks': return '🌲';
      case 'transit': return '🚌';
      case 'newerHousing': return '🏠';
      case 'assessmentRange': return '💰';
      case 'lowDisruption': return '🚧';
      case 'communityAmenities': return '📚';
      case 'developmentActivity': return '🏗️';
      default: return '📍';
    }
  }

  needsMorePriorities = computed(() => {
    const active = PREFERENCES.filter((p) => this.weights[p.key]() > 0);
    return active.length < 2;
  });

  personalFitScore = computed(() => {
    if (this.needsMorePriorities()) return 0;

    const p = this.percentiles;
    const w = this.weights;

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

    const lowerBetter = new Set(['medianAssessedValue', 'activeDisruptions', 'nearestLibraryKm']);

    let totalWeight = 0;
    let totalContribution = 0;

    for (const pref of PREFERENCES) {
      const weight = w[pref.key]();
      if (weight === 0) continue;

      const metricKeys = prefToMetricMap[pref.key] || [];
      if (metricKeys.length === 0) continue;

      let avgAdjusted = 0;
      for (const mk of metricKeys) {
        const np = p[mk] ?? 0.5;
        avgAdjusted += lowerBetter.has(mk) ? (1 - np) : np;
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
    if (score >= 70) return 'var(--color-primary-light)';
    if (score >= 50) return 'var(--prairie-300)';
    return 'var(--coral-300)';
  });
}
