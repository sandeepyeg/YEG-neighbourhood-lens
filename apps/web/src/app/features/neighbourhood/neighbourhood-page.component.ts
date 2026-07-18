import { Component, computed, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { MetricCardComponent } from '../../shared/components/metric-card/metric-card.component';
import { DataFreshnessComponent } from '../../shared/components/data-freshness/data-freshness.component';
import { SourceLinkComponent } from '../../shared/components/source-link/source-link.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PersonalFitBuilderComponent } from '../../shared/components/personal-fit-builder/personal-fit-builder.component';
import { ApiService } from '../../core/api/api.service';
import type { NeighbourhoodOverview } from '../../models/neighbourhood.model';

@Component({
  selector: 'app-neighbourhood-page',
  imports: [
    RouterLink,
    DatePipe,
    MetricCardComponent,
    DataFreshnessComponent,
    SourceLinkComponent,
    EmptyStateComponent,
    PersonalFitBuilderComponent,
  ],
  template: `
    @if (overview(); as data) {
      <main class="detail-page">
        <!-- Section 1: Hero -->
        <section class="section-hero">
          <div class="hero-bg"></div>
          <div class="hero-content container">
            <div class="hero-breadcrumb">
              <a routerLink="/explore">← All neighbourhoods</a>
            </div>
            <h1 class="hero-name">{{ data.neighbourhood.name }}</h1>
            <p class="hero-description">{{ data.neighbourhood.description }}</p>
            <div class="hero-facts">
              <div class="hero-fact">
                <span class="fact-value">{{ formatCurrency(data.housing.medianAssessedValue) }}</span>
                <span class="fact-label">Median assessment</span>
              </div>
              <div class="hero-fact">
                <span class="fact-value">{{ data.housing.medianYearBuilt }}</span>
                <span class="fact-label">Typical year built</span>
              </div>
              <div class="hero-fact">
                <span class="fact-value">{{ data.amenities.parks }}</span>
                <span class="fact-label">Parks</span>
              </div>
              <div class="hero-fact">
                <span class="fact-value">{{ data.amenities.transitStopsPerSqKm }}</span>
                <span class="fact-label">Transit stops/km²</span>
              </div>
              <div class="hero-fact">
                <span class="fact-value">{{ data.development.buildingPermits12Months }}</span>
                <span class="fact-label">Recent permits</span>
              </div>
            </div>
            <div class="hero-actions">
              <a [routerLink]="['/compare']" [queryParams]="{a: data.neighbourhood.slug}" class="btn btn-primary">Add to compare</a>
              <button class="btn btn-secondary" (click)="copyUrl()">Copy link</button>
            </div>
          </div>
        </section>

        <!-- Section 2: At a Glance -->
        <section class="section-glance container">
          <h2 class="section-title">At a glance</h2>
          <div class="glance-grid">
            <app-metric-card
              [value]="data.amenities.playgrounds"
              label="Playgrounds"
              [percentile]="data.percentiles['playgrounds'] * 100"
              [color]="'var(--spruce-600)'"
            >
              <app-data-freshness [source]="data.freshness.sources[2] || data.freshness.sources[0]"/>
            </app-metric-card>
            <app-metric-card
              [value]="data.amenities.accessiblePlaygrounds"
              label="Accessible playgrounds"
              [percentile]="data.percentiles['accessiblePlaygrounds'] * 100"
              [color]="'var(--spruce-600)'"
            />
            <app-metric-card
              [value]="data.amenities.transitStopsPerSqKm"
              label="Transit stops per km²"
              [percentile]="data.percentiles['transitStopsPerSqKm'] * 100"
              [color]="'var(--river-500)'"
            />
            <app-metric-card
              [value]="data.housing.medianAssessedValue"
              [unit]="'dollars'"
              label="Median assessed value"
              [percentile]="data.percentiles['medianAssessedValue'] * 100"
              [subtitle]="'Middle 50%: ' + formatCurrency(data.housing.lowerQuartileValue) + ' – ' + formatCurrency(data.housing.upperQuartileValue)"
            />
            <app-metric-card
              [value]="data.housing.medianYearBuilt"
              label="Median year built"
              [percentile]="data.percentiles['medianYearBuilt'] * 100"
            />
            <app-metric-card
              [value]="data.development.buildingPermits12Months"
              label="Building permits (12 months)"
              [percentile]="data.percentiles['buildingPermits12Months'] * 100"
              [color]="'var(--prairie-500)'"
            />
          </div>
        </section>

        <!-- Section 3: Personal Fit -->
        <section class="section-fit container">
          <app-personal-fit-builder
            [slug]="data.neighbourhood.slug"
            [percentiles]="data.percentiles"
          />
        </section>

        <!-- Section 4: Housing Snapshot -->
        <section class="section-housing container">
          <h2 class="section-title">Housing snapshot</h2>
          <p class="section-disclaimer">
            Assessment values are not the same as sale prices. Data is for general interpretation. Verify information through official sources.
          </p>
          <div class="housing-grid">
            <div class="housing-chart">
              <h3>Assessment trend</h3>
              <div class="trend-bars">
                @for (point of data.housing.assessmentTrend; track point.year) {
                  <div class="trend-bar-wrapper">
                    <div class="trend-value">{{ formatCurrency(point.medianValue) }}</div>
                    <div
                      class="trend-bar"
                      [style.height]="(point.medianValue / maxAssessment(data) * 120) + 'px'"
                    ></div>
                    <div class="trend-year">{{ point.year }}</div>
                  </div>
                }
              </div>
            </div>
            <div class="housing-type">
              <h3>Housing type distribution</h3>
              <div class="type-bars">
                <div class="type-row">
                  <span class="type-label">Single detached</span>
                  <div class="type-track">
                    <div class="type-fill" [style.width.%]="data.housing.singleDetachedPercentage"></div>
                  </div>
                  <span class="type-pct">{{ data.housing.singleDetachedPercentage }}%</span>
                </div>
                <div class="type-row">
                  <span class="type-label">Row house</span>
                  <div class="type-track">
                    <div class="type-fill" [style.width.%]="data.housing.rowHousePercentage" [style.background]="'var(--prairie-500)'"></div>
                  </div>
                  <span class="type-pct">{{ data.housing.rowHousePercentage }}%</span>
                </div>
                <div class="type-row">
                  <span class="type-label">Apartment</span>
                  <div class="type-track">
                    <div class="type-fill" [style.width.%]="data.housing.apartmentPercentage" [style.background]="'var(--river-500)'"></div>
                  </div>
                  <span class="type-pct">{{ data.housing.apartmentPercentage }}%</span>
                </div>
              </div>
              <div class="housing-extra">
                <span>{{ data.housing.residentialPropertyCount.toLocaleString() }} residential properties</span>
                <span>{{ data.housing.garagePercentage }}% with garage</span>
              </div>
            </div>
          </div>
        </section>

        <!-- Section 5: Everyday Access -->
        <section class="section-access container">
          <h2 class="section-title">Everyday access</h2>
          <div class="access-grid">
            <app-metric-card
              [value]="data.amenities.parks"
              label="Parks"
              [color]="'var(--spruce-600)'"
            />
            <app-metric-card
              [value]="data.amenities.playgrounds"
              label="Playgrounds"
              [color]="'var(--spruce-600)'"
            />
            <app-metric-card
              [value]="data.amenities.schoolsNearby"
              label="Nearby schools"
              [subtitle]="data.amenities.schools + ' within neighbourhood'"
              [color]="'var(--sky-300)'"
            />
            <app-metric-card
              [value]="data.amenities.librariesNearby"
              label="Nearby libraries"
              [subtitle]="data.amenities.libraries + ' within neighbourhood'"
              [color]="'var(--sky-300)'"
            />
          </div>
          @if (data.amenities.nearestLibraryKm !== null) {
            <p class="access-note">
              Nearest library approximately {{ data.amenities.nearestLibraryKm }} km from neighbourhood centroid.
              This uses a centre point, not your specific address.
            </p>
          }
        </section>

        <!-- Section 6: Development -->
        <section class="section-development container">
          <h2 class="section-title">What is changing</h2>
          <div class="dev-metrics">
            <app-metric-card
              [value]="data.development.buildingPermits12Months"
              label="Building permits (12 months)"
              [percentile]="data.percentiles['buildingPermits12Months'] * 100"
              [color]="'var(--prairie-500)'"
            />
            <app-metric-card
              [value]="data.development.developmentPermits12Months"
              label="Development permits (12 months)"
              [color]="'var(--prairie-500)'"
            />
            <app-metric-card
              [value]="data.development.unitsAdded12Months"
              label="Residential units added"
              [color]="'var(--prairie-500)'"
            />
            <app-metric-card
              [value]="data.development.trend"
              label="Activity trend"
              [color]="'var(--prairie-500)'"
            />
          </div>
          <div class="dev-categories">
            <h3>Top permit categories</h3>
            <ul>
              @for (cat of data.development.topCategories; track cat) {
                <li>{{ cat }}</li>
              }
            </ul>
          </div>
        </section>

        <!-- Section 7: Disruptions -->
        <section class="section-disruptions container">
          <h2 class="section-title">Current disruptions</h2>
          @if (data.disruptions.length) {
            <div class="disruption-list">
              @for (d of data.disruptions; track d.id) {
                <div class="disruption-card">
                  <div class="disruption-status" [class.active]="d.status === 'Active'">{{ d.status }}</div>
                  <div class="disruption-body">
                    <div class="disruption-type">{{ d.type }}</div>
                    <div class="disruption-desc">{{ d.description }}</div>
                    <div class="disruption-dates">
                      {{ d.startDate | date:'dd MMM yyyy' }} —
                      {{ d.finishDate ? (d.finishDate | date:'dd MMM yyyy') : 'Ongoing' }}
                    </div>
                  </div>
                </div>
              }
            </div>
          } @else {
            <app-empty-state
              title="No active disruptions"
              description="No traffic disruptions are currently reported for this neighbourhood."
            />
          }
        </section>

        <!-- Section 8: Community Service -->
        <section class="section-service container">
          <h2 class="section-title">Community service requests</h2>
          <p class="section-disclaimer">
            Request volume may reflect population, reporting behaviour, and temporary events — not service quality.
          </p>
          <div class="service-list">
            @for (sr of data.serviceRequests; track sr.category) {
              <div class="service-row">
                <div class="service-name">{{ sr.category }}</div>
                <div class="service-bar-wrapper">
                  <div
                    class="service-bar"
                    [style.width.%]="(sr.requestsPerThousand / maxRequests(data) * 100)"
                  ></div>
                </div>
                <div class="service-value">
                  {{ sr.requestsPerThousand }} per 1,000
                  <span class="service-vs">(city avg: {{ sr.cityAveragePerThousand }})</span>
                </div>
              </div>
            }
          </div>
        </section>

        <!-- Section 9: Brief -->
        <section class="section-brief container">
          <h2 class="section-title">Plain-language neighbourhood brief</h2>
          <div class="brief-box">
            <p class="brief-overview">{{ data.summary.overview }}</p>

            <h3>What stands out</h3>
            <ul>
              @for (s of data.summary.strengths; track s) {
                <li>{{ s }}</li>
              }
            </ul>

            <h3>Potential trade-offs</h3>
            <ul>
              @for (t of data.summary.tradeoffs; track t) {
                <li>{{ t }}</li>
              }
            </ul>

            <h3>What has changed recently</h3>
            <ul>
              @for (c of data.summary.recentChanges; track c) {
                <li>{{ c }}</li>
              }
            </ul>

            <h3>What to verify before moving</h3>
            <ul>
              @for (v of data.summary.verificationItems; track v) {
                <li>{{ v }}</li>
              }
            </ul>

            <p class="brief-limitations">{{ data.summary.dataLimitations }}</p>
          </div>
        </section>

        <!-- Section 10: Sources -->
        <section class="section-sources container">
          <h2 class="section-title">Sources and methodology</h2>
          <div class="sources-list">
            @for (source of data.freshness.sources; track source.datasetId) {
              <div class="source-row">
                <app-source-link [source]="source"/>
                <span class="source-imported">Imported {{ source.importedUtc | date:'dd MMM yyyy' }}</span>
              </div>
            }
          </div>
        </section>
      </main>
    }
  `,
  styles: [`
    .detail-page {
      overflow-x: hidden;
    }

    //—— Common
    .section-title {
      margin-bottom: var(--space-8);
      font-size: var(--text-2xl);
    }
    .section-disclaimer {
      font-size: var(--text-sm);
      color: var(--stone-500);
      margin-bottom: var(--space-6);
      max-width: 600px;
    }

    //———— Hero
    .section-hero {
      position: relative;
      padding: var(--space-16) 0;
      overflow: hidden;
    }
    .hero-bg {
      position: absolute;
      inset: 0;
      background: linear-gradient(135deg, var(--color-primary-light) 0%, var(--snow-50) 50%, var(--prairie-100) 100%);
      opacity: 0.6;
    }
    .hero-content {
      position: relative;
    }
    .hero-breadcrumb {
      margin-bottom: var(--space-6);
      a {
        font-size: var(--text-sm);
        color: var(--color-text-secondary);
      }
    }
    .hero-name {
      font-size: clamp(2rem, 5vw, 3rem);
      letter-spacing: -0.03em;
      margin-bottom: var(--space-4);
    }
    .hero-description {
      font-size: var(--text-lg);
      color: var(--stone-700);
      max-width: 600px;
      margin-bottom: var(--space-8);
    }
    .hero-facts {
      display: flex;
      gap: var(--space-4);
      flex-wrap: wrap;
      margin-bottom: var(--space-8);
    }
    .hero-fact {
      display: flex;
      flex-direction: column;
      background: rgba(255, 255, 255, 0.45);
      border: 1px solid var(--color-border);
      padding: var(--space-3) var(--space-5);
      border-radius: var(--radius-md);
      backdrop-filter: blur(8px);
      min-width: 140px;
      transition: all var(--duration-fast) var(--ease-out);
      position: relative;
      overflow: hidden;
      &::before {
        content: '';
        position: absolute;
        top: 0;
        left: 0;
        right: 0;
        height: 3px;
        background: var(--stone-500);
      }
      &:nth-child(1)::before { background: var(--color-primary); }
      &:nth-child(2)::before { background: var(--color-text-secondary); }
      &:nth-child(3)::before { background: var(--color-accent-parks); }
      &:nth-child(4)::before { background: var(--color-accent-transit); }
      &:nth-child(5)::before { background: var(--color-accent-development); }
      &:hover {
        transform: translateY(-2px);
        background: rgba(255, 255, 255, 0.85);
        box-shadow: var(--shadow-md);
      }
    }
    .fact-value {
      font-family: var(--font-mono);
      font-size: var(--text-xl);
      font-weight: var(--weight-bold);
      color: var(--color-text);
    }
    .fact-label {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
    }
    .hero-actions {
      display: flex;
      gap: var(--space-3);
      flex-wrap: wrap;
    }

    //—— Glance
    .section-glance {
      padding: var(--space-20) var(--container-padding);
    }
    .glance-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-4);
    }

    //—— Fit
    .section-fit {
      padding: 0 var(--container-padding) var(--space-20);
    }

    //—— Housing
    .section-housing {
      padding: var(--space-20) var(--container-padding);
    }
    .housing-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: var(--space-8);
    }
    .housing-chart, .housing-type {
      background: var(--color-bg-surface);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-8);
      box-shadow: var(--shadow-sm);
      h3 {
        font-size: var(--text-lg);
        margin-bottom: var(--space-6);
      }
    }
    .trend-bars {
      display: flex;
      align-items: flex-end;
      justify-content: space-around;
      gap: var(--space-4);
      height: 160px;
    }
    .trend-bar-wrapper {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-1);
    }
    .trend-value {
      font-family: var(--font-mono);
      font-size: var(--text-xs);
    }
    .trend-bar {
      width: 48px;
      background: linear-gradient(to top, var(--color-primary-light), var(--color-primary));
      border-radius: var(--radius-sm) var(--radius-sm) 0 0;
      transition: all var(--duration-normal) var(--ease-out);
      cursor: pointer;
      &:hover {
        filter: brightness(1.05);
        box-shadow: 0 0 12px var(--color-primary-light);
        transform: scaleX(1.05);
      }
    }
    .trend-year {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
    }
    .type-row {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      margin-bottom: var(--space-4);
    }
    .type-label {
      font-size: var(--text-sm);
      width: 120px;
    }
    .type-track {
      flex: 1;
      height: 8px;
      background: var(--stone-200);
      border-radius: var(--radius-full);
      overflow: hidden;
    }
    .type-fill {
      height: 100%;
      background: linear-gradient(to right, var(--spruce-400), var(--spruce-600));
      border-radius: var(--radius-full);
      transition: width var(--duration-slow) var(--ease-out);
    }
    .type-pct {
      font-family: var(--font-mono);
      font-size: var(--text-sm);
      width: 40px;
      text-align: right;
    }
    .housing-extra {
      display: flex;
      gap: var(--space-8);
      margin-top: var(--space-6);
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
    }

    //—— Access
    .section-access {
      padding: var(--space-20) var(--container-padding);
    }
    .access-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: var(--space-4);
    }
    .access-note {
      font-size: var(--text-xs);
      color: var(--stone-500);
      margin-top: var(--space-3);
    }

    //—— Development
    .section-development {
      padding: var(--space-20) var(--container-padding);
    }
    .dev-metrics {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: var(--space-4);
      margin-bottom: var(--space-8);
    }
    .dev-categories {
      ul {
        list-style: none;
        padding: 0;
        margin: var(--space-3) 0 0;
        display: flex;
        flex-wrap: wrap;
        gap: var(--space-2);
        li {
          background: var(--prairie-100);
          color: var(--ink-900);
          font-size: var(--text-xs);
          padding: var(--space-1) var(--space-3);
          border-radius: var(--radius-full);
        }
      }
    }

    //—— Disruptions
    .section-disruptions {
      padding: var(--space-20) var(--container-padding);
    }
    .disruption-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
    }
    .disruption-card {
      display: flex;
      gap: var(--space-4);
      padding: var(--space-4);
      background: var(--color-bg-surface);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
    }
    .disruption-status {
      font-size: var(--text-xs);
      padding: var(--space-1) var(--space-2);
      border-radius: var(--radius-full);
      background: var(--stone-200);
      white-space: nowrap;
      align-self: flex-start;
      &.active {
        background: var(--coral-100);
        color: var(--coral-500);
      }
    }
    .disruption-body {
      flex: 1;
    }
    .disruption-type {
      font-weight: var(--weight-medium);
      font-size: var(--text-sm);
      margin-bottom: var(--space-1);
    }
    .disruption-desc {
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
      margin-bottom: var(--space-1);
    }
    .disruption-dates {
      font-size: var(--text-xs);
      color: var(--stone-500);
    }

    //—— Service requests
    .section-service {
      padding: var(--space-20) var(--container-padding);
    }
    .service-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
    }
    .service-row {
      display: flex;
      align-items: center;
      gap: var(--space-4);
    }
    .service-name {
      font-size: var(--text-sm);
      width: 180px;
      flex-shrink: 0;
    }
    .service-bar-wrapper {
      flex: 1;
      height: 8px;
      background: var(--stone-200);
      border-radius: var(--radius-full);
      overflow: hidden;
    }
    .service-bar {
      height: 100%;
      background: var(--sky-300);
      border-radius: var(--radius-full);
      transition: width var(--duration-slow) var(--ease-out);
    }
    .service-value {
      font-size: var(--text-sm);
      width: 200px;
      flex-shrink: 0;
      text-align: right;
    }
    .service-vs {
      font-size: var(--text-xs);
      color: var(--stone-500);
    }

    //—— Brief
    .section-brief {
      padding: var(--space-20) var(--container-padding);
    }
    .brief-box {
      background: var(--color-bg-surface);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-8);
      h3 {
        font-size: var(--text-base);
        margin-top: var(--space-6);
        margin-bottom: var(--space-3);
      }
      ul {
        margin: 0;
        padding-left: var(--space-5);
      }
      li {
        font-size: var(--text-sm);
        line-height: var(--leading-relaxed);
        margin-bottom: var(--space-1);
      }
    }
    .brief-overview {
      font-size: var(--text-lg);
      line-height: var(--leading-relaxed);
      color: var(--color-text);
    }
    .brief-limitations {
      margin-top: var(--space-6);
      padding: var(--space-4);
      background: var(--color-bg);
      border-radius: var(--radius-md);
      font-size: var(--text-xs);
      color: var(--stone-500);
    }

    //—— Sources
    .section-sources {
      padding: var(--space-20) var(--container-padding);
    }
    .source-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: var(--space-3) 0;
      border-bottom: 1px solid var(--color-border);
    }
    .source-imported {
      font-size: var(--text-xs);
      color: var(--stone-500);
    }

    //—— Responsive
    @media (max-width: 768px) {
      .hero-facts { gap: var(--space-4); }
      .hero-fact { flex: 1 1 40%; }
      .glance-grid { grid-template-columns: 1fr 1fr; }
      .housing-grid { grid-template-columns: 1fr; }
      .access-grid { grid-template-columns: 1fr 1fr; }
      .dev-metrics { grid-template-columns: 1fr 1fr; }
      .service-name { width: 120px; }
      .service-value { width: 120px; }
    }
    @media (max-width: 480px) {
      .glance-grid { grid-template-columns: 1fr; }
      .access-grid { grid-template-columns: 1fr; }
      .dev-metrics { grid-template-columns: 1fr; }
      .service-row { flex-direction: column; align-items: flex-start; gap: var(--space-2); }
      .service-value { width: auto; text-align: left; }
    }
  `]
})
export class NeighbourhoodPageComponent {
  overview = signal<NeighbourhoodOverview | null>(null);

  constructor(private route: ActivatedRoute, private api: ApiService) {
    this.route.paramMap.subscribe((params) => {
      const slug = params.get('slug');
      if (slug) {
        this.api.getNeighbourhoodDetail(slug).subscribe({
          next: (data) => this.overview.set(data),
          error: () => this.overview.set(null),
        });
      }
    });
  }

  formatCurrency(value: number): string {
    return '$' + value.toLocaleString();
  }

  maxAssessment(data: NeighbourhoodOverview): number {
    return Math.max(...data.housing.assessmentTrend.map((p) => p.medianValue));
  }

  maxRequests(data: NeighbourhoodOverview): number {
    return Math.max(...data.serviceRequests.map((s) => s.requestsPerThousand), 1);
  }

  copyUrl(): void {
    navigator.clipboard.writeText(window.location.href);
  }
}
