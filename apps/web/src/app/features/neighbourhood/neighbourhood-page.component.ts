import { Component, computed, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { MetricCardComponent } from '../../shared/components/metric-card/metric-card.component';
import { DataFreshnessComponent } from '../../shared/components/data-freshness/data-freshness.component';
import { SourceLinkComponent } from '../../shared/components/source-link/source-link.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../shared/components/error-state/error-state.component';
import { PersonalFitBuilderComponent } from '../../shared/components/personal-fit-builder/personal-fit-builder.component';
import { ApiService } from '../../core/api/api.service';
import type { NeighbourhoodOverview } from '../../models/neighbourhood.model';

@Component({
  selector: 'app-neighbourhood-page',
  imports: [
    RouterLink,
    DatePipe,
    DecimalPipe,
    MetricCardComponent,
    DataFreshnessComponent,
    SourceLinkComponent,
    EmptyStateComponent,
    ErrorStateComponent,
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
                <span class="fact-value">{{ formatYear(data.housing.medianYearBuilt) }}</span>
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
              @if (sourceByDataset(data, '9nqb-w48x'); as source) {
                <app-data-freshness [source]="source"/>
              }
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
              [value]="formatCurrency(data.housing.medianAssessedValue)"
              label="Median assessed value"
              [percentile]="data.percentiles['medianAssessedValue'] * 100"
              [subtitle]="'Middle 50%: ' + formatCurrency(data.housing.lowerQuartileValue) + ' – ' + formatCurrency(data.housing.upperQuartileValue)"
            />
            <app-metric-card
              [value]="formatYear(data.housing.medianYearBuilt)"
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
              @if (hasHousingTypeData(data)) {
                <div class="type-bars">
                  <div class="type-row">
                    <span class="type-label">Single detached</span>
                    <div class="type-track">
                      <div class="type-fill" [style.width.%]="percentageWidth(data.housing.singleDetachedPercentage)"></div>
                    </div>
                    <span class="type-pct">{{ formatPercent(data.housing.singleDetachedPercentage) }}</span>
                  </div>
                  <div class="type-row">
                    <span class="type-label">Row house</span>
                    <div class="type-track">
                      <div class="type-fill" [style.width.%]="percentageWidth(data.housing.rowHousePercentage)" [style.background]="'var(--prairie-500)'"></div>
                    </div>
                    <span class="type-pct">{{ formatPercent(data.housing.rowHousePercentage) }}</span>
                  </div>
                  <div class="type-row">
                    <span class="type-label">Apartment</span>
                    <div class="type-track">
                      <div class="type-fill" [style.width.%]="percentageWidth(data.housing.apartmentPercentage)" [style.background]="'var(--river-500)'"></div>
                    </div>
                    <span class="type-pct">{{ formatPercent(data.housing.apartmentPercentage) }}</span>
                  </div>
                </div>
              } @else {
                <app-empty-state
                  title="Housing type data unavailable"
                  description="The current assessment source does not provide a reliable detached, row-house, and apartment split yet."
                />
              }
              <div class="housing-extra">
                <span>{{ data.housing.residentialPropertyCount.toLocaleString() }} residential properties</span>
                <span>{{ formatPercent(data.housing.garagePercentage) }} with garage</span>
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

        <!-- Section 6: Recreation & Community -->
        <section class="section-recreation container">
          <h2 class="section-title">Recreation & community</h2>
          @if (hasImportedSource(data, ['nz3t-vyg3', 'kaps-rk7z', 'jyra-si4k', 'my5s-s4eh', 'gngq-scch', 'h5ce-uubp'])) {
            <div class="recreation-grid">
              <app-metric-card
                [value]="data.recreation?.facilityCount ?? 0"
                label="Recreation facilities"
                [percentile]="(data.percentiles['recreationFacility'] ?? 0) * 100"
                [color]="'var(--river-500)'"
              />
              <app-metric-card
                [value]="data.community?.hallCount ?? 0"
                label="Community league halls"
                [color]="'var(--prairie-500)'"
              />
              <app-metric-card
                [value]="data.familyAmenities?.sprayParks ?? 0"
                label="Spray parks"
                [percentile]="(data.percentiles['sprayPark'] ?? 0) * 100"
                [color]="'var(--sky-300)'"
              />
              <app-metric-card
                [value]="data.familyAmenities?.outdoorPools ?? 0"
                label="Outdoor pools"
                [color]="'var(--sky-300)'"
              />
              <app-metric-card
                [value]="data.familyAmenities?.sportsFields ?? 0"
                label="Sports fields"
                [percentile]="(data.percentiles['sportsField'] ?? 0) * 100"
                [color]="'var(--spruce-600)'"
              />
              <app-metric-card
                [value]="data.familyAmenities?.tennisCourts ?? 0"
                label="Tennis courts"
                [color]="'var(--spruce-600)'"
              />
            </div>
            @if (data.familyAmenities?.greenShackInfo) {
              <p class="access-note">{{ data.familyAmenities!.greenShackInfo }}</p>
            }
          } @else {
            <app-empty-state
              title="Recreation data pending"
              description="Recreation facility data has not been imported yet."
            />
          }
        </section>

        <!-- Section 7: Getting Around -->
        <section class="section-transit container">
          <h2 class="section-title">Getting around</h2>
          <div class="transit-grid">
            <app-metric-card
              [value]="data.amenities.transitStops"
              label="Bus stops"
              [percentile]="(data.percentiles['transitStopsPerSqKm'] ?? 0) * 100"
              [color]="'var(--river-500)'"
            />
            <app-metric-card
              [value]="data.transit?.lrtStationCount ?? 0"
              label="LRT stations"
              [percentile]="(data.transit?.lrtStationCount ?? 0) > 0 ? (data.percentiles['transitStopsPlusLrt'] ?? 0) * 100 : null"
              [color]="'var(--river-500)'"
            />
            <app-metric-card
              [value]="data.transit?.routesNearby ?? 0"
              label="Transit routes"
              [color]="'var(--river-500)'"
            />
            <app-metric-card
              [value]="formatDistanceKm(data.cycling?.bikeRouteLengthKm)"
              [unit]="'km'"
              label="Bike routes"
              [percentile]="(data.percentiles['bikeRoute'] ?? 0) * 100"
              [color]="'var(--spruce-600)'"
            />
          </div>
          @if (data.transit?.nearestLrtMetres != null || data.cycling?.nearestRouteMetres != null) {
            <p class="access-note">
              @if (data.transit?.nearestLrtMetres != null) {
                Nearest LRT station approximately {{ (data.transit!.nearestLrtMetres! / 1000) | number:'1.1-1' }} km away.
              }
              @if (data.cycling?.nearestRouteMetres != null) {
                Nearest bike route approximately {{ (data.cycling!.nearestRouteMetres! / 1000) | number:'1.1-1' }} km away.
              }
              Distances measured from neighbourhood centroid.
            </p>
          }
        </section>

        <!-- Section 8: Green Space & Trails -->
        <section class="section-greenspace container">
          <h2 class="section-title">Green space & trails</h2>
          @if (hasImportedSource(data, ['eecg-fc54', 'ct88-r8tk'])) {
            <div class="greenspace-grid">
              <app-metric-card
                [value]="(data.greenSpace?.treeCount ?? 0).toLocaleString()"
                label="City-maintained trees"
                [percentile]="(data.percentiles['treeDensity'] ?? 0) * 100"
                [color]="'var(--spruce-600)'"
              />
              <app-metric-card
                [value]="formatNumber(data.greenSpace?.treesPerSqKm)"
                label="Trees per km²"
                [color]="'var(--spruce-600)'"
              />
              <app-metric-card
                [value]="formatSmallPercent(data.greenSpace?.naturalizedAreaPct)"
                [unit]="'%'"
                label="Naturalized areas"
                [percentile]="(data.greenSpace?.naturalizedAreaPct ?? 0) > 0 ? (data.percentiles['naturalizedArea'] ?? 0) * 100 : null"
                [color]="'var(--prairie-500)'"
              />
            </div>
            @if (data.greenSpace?.limitations) {
              <p class="green-limitation">{{ data.greenSpace!.limitations }}</p>
            }
          } @else {
            <app-empty-state
              title="Green space data pending"
              description="Tree and naturalized area data has not been imported yet."
            />
          }
        </section>

        <!-- Section 9: Accessibility -->
        <section class="section-accessibility container">
          <h2 class="section-title">Accessibility</h2>
          @if (hasImportedSource(data, ['9nqb-w48x', 'fw8s-c5qn'])) {
            <div class="accessibility-grid">
              <app-metric-card
                [value]="data.amenities.accessiblePlaygrounds"
                label="Accessible playgrounds"
                [color]="'var(--river-500)'"
              />
              <app-metric-card
                [value]="data.accessibility?.accessibleAmenities ?? 0"
                label="Accessible amenities"
                [color]="'var(--river-500)'"
              />
              <app-metric-card
                [value]="data.accessibility?.washroomCount ?? 0"
                label="Public washrooms"
                [color]="'var(--river-500)'"
              />
            </div>
            @if (data.accessibility?.hoursInfo) {
              <p class="access-note">{{ data.accessibility!.hoursInfo }}</p>
            }
          } @else {
            <app-empty-state
              title="Accessibility data pending"
              description="Accessibility information has not been imported yet."
            />
          }
        </section>

        <!-- Section 10: Pet-Friendly Living -->
        <section class="section-pets container">
          <h2 class="section-title">Pet-friendly living</h2>
          @if (hasImportedSource(data, ['5squ-mg4w'])) {
            <p class="pet-label-note">Currently licensed pets</p>
            <div class="pets-grid">
              <app-metric-card
                [value]="data.pets?.licensedDogs ?? 0"
                label="Licensed dogs"
                [color]="'var(--prairie-500)'"
              />
              <app-metric-card
                [value]="data.pets?.licensedCats ?? 0"
                label="Licensed cats"
                [color]="'var(--prairie-500)'"
              />
              <app-metric-card
                [value]="formatNumber(data.pets?.dogsPerThousand)"
                label="Dogs per 1,000 properties"
                [color]="'var(--prairie-500)'"
              />
              <app-metric-card
                [value]="formatNumber(data.pets?.catsPerThousand)"
                label="Cats per 1,000 properties"
                [color]="'var(--prairie-500)'"
              />
            </div>
          } @else {
            <app-empty-state
              title="Pet data pending"
              description="Pet licence data has not been imported yet."
            />
          }
        </section>

        <!-- Section 11: Winter Information -->
        @if (data.winter?.activeSnowRoutes) {
          <section class="section-winter container">
            <h2 class="section-title">Winter information</h2>
            <div class="winter-alert">
              <span class="winter-icon">❄</span>
              <div>
                <p class="winter-status">{{ data.winter!.activeSnowRoutes }} active snow-clearing routes in progress.</p>
                <p class="winter-disclaimer">Conditions change quickly. This status is updated frequently but may not reflect the latest conditions on the ground.</p>
              </div>
            </div>
          </section>
        }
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
          @if (data.development.topCategories.length) {
          <div class="dev-categories">
            <h3>Top permit categories</h3>
            <ul>
              @for (cat of data.development.topCategories; track cat) {
                <li>{{ cat }}</li>
              }
            </ul>
          </div>
          }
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
        @if (hasSummary(data)) {
        <section class="section-brief container">
          <h2 class="section-title">Plain-language neighbourhood brief</h2>
          <div class="brief-box">
            @if (data.summary.overview) {
              <p class="brief-overview">{{ data.summary.overview }}</p>
            }

            @if (data.summary.strengths.length) {
            <h3>What stands out</h3>
            <ul>
              @for (s of data.summary.strengths; track s) {
                <li>{{ s }}</li>
              }
            </ul>
            }

            @if (data.summary.tradeoffs.length) {
            <h3>Potential trade-offs</h3>
            <ul>
              @for (t of data.summary.tradeoffs; track t) {
                <li>{{ t }}</li>
              }
            </ul>
            }

            @if (data.summary.recentChanges.length) {
            <h3>What has changed recently</h3>
            <ul>
              @for (c of data.summary.recentChanges; track c) {
                <li>{{ c }}</li>
              }
            </ul>
            }

            @if (data.summary.verificationItems.length) {
            <h3>What to verify before moving</h3>
            <ul>
              @for (v of data.summary.verificationItems; track v) {
                <li>{{ v }}</li>
              }
            </ul>
            }

            @if (data.summary.dataLimitations) {
            <p class="brief-limitations">{{ data.summary.dataLimitations }}</p>
            }
          </div>
        </section>
        }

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
    } @else if (loadError()) {
      <app-error-state
        title="Neighbourhood data could not load"
        message="Please try again in a moment. The app did not receive usable data for this page."
      />
    } @else {
      <div class="page-loading">Loading neighbourhood data...</div>
    }
  `,
  styles: [`
    .detail-page {
      overflow-x: hidden;
    }
    .page-loading {
      min-height: calc(100vh - var(--header-height));
      display: flex;
      align-items: center;
      justify-content: center;
      color: var(--color-text-secondary);
      font-weight: var(--weight-medium);
    }

    //—— Common
    .section-title {
      margin-bottom: var(--space-8);
      font-size: var(--text-2xl);
      font-weight: var(--weight-bold);
      letter-spacing: -0.01em;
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
      inset: -50px;
      background: linear-gradient(135deg, var(--color-primary-light) 0%, var(--snow-50) 50%, var(--prairie-100) 100%);
      background-size: 200% 200%;
      opacity: 0.7;
      animation: fluidGradient 18s ease-in-out infinite alternate;
    }
    .hero-content {
      position: relative;
    }
    .hero-breadcrumb {
      margin-bottom: var(--space-6);
      a {
        font-size: var(--text-sm);
        color: var(--color-text-secondary);
        font-weight: var(--weight-medium);
        transition: color var(--duration-fast) var(--ease-out);
        &:hover {
          color: var(--color-primary);
          text-decoration: none;
        }
      }
    }
    .hero-name {
      font-size: clamp(2.25rem, 5vw, 3.25rem);
      letter-spacing: -0.03em;
      margin-bottom: var(--space-4);
      font-weight: var(--weight-bold);
    }
    .hero-description {
      font-size: var(--text-lg);
      color: var(--stone-700);
      max-width: 600px;
      margin-bottom: var(--space-8);
      line-height: var(--leading-relaxed);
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
      background: rgba(255, 255, 255, 0.6);
      border: 1px solid var(--color-border);
      padding: var(--space-4) var(--space-6);
      border-radius: var(--radius-lg);
      backdrop-filter: blur(12px);
      -webkit-backdrop-filter: blur(12px);
      min-width: 150px;
      transition: all var(--duration-normal) var(--ease-out);
      position: relative;
      overflow: hidden;
      &::before {
        content: '';
        position: absolute;
        top: 0;
        left: 0;
        right: 0;
        height: 4px;
        background: var(--stone-500);
      }
      &:nth-child(1)::before { background: var(--color-primary); }
      &:nth-child(2)::before { background: var(--color-text-secondary); }
      &:nth-child(3)::before { background: var(--color-accent-parks); }
      &:nth-child(4)::before { background: var(--color-accent-transit); }
      &:nth-child(5)::before { background: var(--color-accent-development); }
      &:hover {
        transform: translateY(-3px);
        background: rgba(255, 255, 255, 0.9);
        box-shadow: var(--shadow-lg);
      }
    }
    .fact-value {
      font-family: var(--font-mono);
      font-size: var(--text-2xl);
      font-weight: var(--weight-bold);
      color: var(--color-text);
      line-height: 1.1;
      margin-bottom: var(--space-1);
    }
    .fact-label {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
      font-weight: var(--weight-semibold);
    }
    .hero-actions {
      display: flex;
      gap: var(--space-3);
      flex-wrap: wrap;
    }

    //—— Glance
    .section-glance {
      padding: var(--space-24) var(--container-padding);
    }
    .glance-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-5);
    }

    //—— Fit
    .section-fit {
      padding: 0 var(--container-padding) var(--space-24);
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
      background: rgba(255, 255, 255, 0.7);
      backdrop-filter: blur(12px);
      -webkit-backdrop-filter: blur(12px);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-8);
      box-shadow: var(--shadow-sm);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        background: var(--white);
        box-shadow: var(--shadow-md);
      }
      h3 {
        font-size: var(--text-xl);
        font-weight: var(--weight-bold);
        margin-bottom: var(--space-6);
        letter-spacing: -0.01em;
      }
    }
    .trend-bars {
      display: flex;
      align-items: flex-end;
      justify-content: space-around;
      gap: var(--space-4);
      height: 180px;
      padding-bottom: var(--space-2);
    }
    .trend-bar-wrapper {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-2);
    }
    .trend-value {
      font-family: var(--font-mono);
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      color: var(--color-text);
    }
    .trend-bar {
      width: 52px;
      background: linear-gradient(to top, var(--color-primary-light), var(--color-primary));
      border-radius: var(--radius-sm) var(--radius-sm) 0 0;
      transition: all var(--duration-normal) var(--ease-out);
      cursor: pointer;
      &:hover {
        filter: brightness(1.05);
        box-shadow: 0 0 16px var(--color-primary-light);
        transform: scaleX(1.05);
      }
    }
    .trend-year {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
      font-weight: var(--weight-medium);
    }
    .type-row {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      margin-bottom: var(--space-5);
    }
    .type-label {
      font-size: var(--text-sm);
      width: 130px;
      font-weight: var(--weight-medium);
    }
    .type-track {
      flex: 1;
      height: 10px;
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
      font-weight: var(--weight-semibold);
      width: 45px;
      text-align: right;
    }
    .housing-extra {
      display: flex;
      gap: var(--space-8);
      margin-top: var(--space-8);
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
      font-weight: var(--weight-medium);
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
      h3 { font-size: var(--text-base); font-weight: var(--weight-bold); }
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
          padding: 6px var(--space-3);
          border-radius: var(--radius-full);
          font-weight: var(--weight-medium);
          box-shadow: var(--shadow-sm);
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
      padding: var(--space-5) var(--space-6);
      background: var(--color-bg-surface);
      border: 1px solid var(--color-border);
      border-left: 4px solid var(--color-accent-disruption);
      border-radius: var(--radius-md);
      box-shadow: var(--shadow-sm);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        transform: translateY(-2px);
        box-shadow: var(--shadow-md);
      }
    }
    .disruption-status {
      font-size: var(--text-xs);
      padding: var(--space-1) var(--space-3);
      border-radius: var(--radius-full);
      background: var(--stone-200);
      white-space: nowrap;
      align-self: flex-start;
      font-weight: var(--weight-bold);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      &.active {
        background: var(--coral-100);
        color: var(--coral-500);
      }
    }
    .disruption-body {
      flex: 1;
    }
    .disruption-type {
      font-weight: var(--weight-bold);
      font-size: var(--text-base);
      margin-bottom: var(--space-1);
      color: var(--ink-950);
    }
    .disruption-desc {
      font-size: var(--text-sm);
      color: var(--color-text-secondary);
      margin-bottom: var(--space-2);
      line-height: var(--leading-normal);
    }
    .disruption-dates {
      font-size: var(--text-xs);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
    }

    //—— Service requests
    .section-service {
      padding: var(--space-20) var(--container-padding);
    }
    .service-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-5);
      background: rgba(255, 255, 255, 0.6);
      backdrop-filter: blur(12px);
      -webkit-backdrop-filter: blur(12px);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-8);
      box-shadow: var(--shadow-sm);
    }
    .service-row {
      display: flex;
      align-items: center;
      gap: var(--space-4);
    }
    .service-name {
      font-size: var(--text-sm);
      font-weight: var(--weight-semibold);
      width: 200px;
      flex-shrink: 0;
    }
    .service-bar-wrapper {
      flex: 1;
      height: 10px;
      background: var(--stone-200);
      border-radius: var(--radius-full);
      overflow: hidden;
    }
    .service-bar {
      height: 100%;
      background: linear-gradient(to right, var(--river-300), var(--river-500));
      border-radius: var(--radius-full);
      transition: width var(--duration-slow) var(--ease-out);
    }
    .service-value {
      font-size: var(--text-sm);
      font-weight: var(--weight-semibold);
      width: 220px;
      flex-shrink: 0;
      text-align: right;
    }
    .service-vs {
      font-size: var(--text-xs);
      color: var(--stone-500);
      font-weight: var(--weight-normal);
    }

    //—— Brief
    .section-brief {
      padding: var(--space-20) var(--container-padding);
    }
    .brief-box {
      background: rgba(255, 255, 255, 0.75);
      backdrop-filter: blur(16px);
      -webkit-backdrop-filter: blur(16px);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-10);
      box-shadow: var(--shadow-md);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        background: var(--white);
        box-shadow: var(--shadow-lg);
      }
      h3 {
        font-size: var(--text-base);
        font-weight: var(--weight-bold);
        margin-top: var(--space-6);
        margin-bottom: var(--space-3);
        color: var(--ink-950);
      }
      ul {
        margin: 0;
        padding-left: var(--space-5);
      }
      li {
        font-size: var(--text-sm);
        line-height: var(--leading-relaxed);
        margin-bottom: var(--space-2);
        color: var(--color-text-secondary);
      }
    }
    .brief-overview {
      font-size: var(--text-lg);
      line-height: var(--leading-relaxed);
      color: var(--color-text);
      font-weight: var(--weight-medium);
      border-left: 4px solid var(--color-primary);
      padding-left: var(--space-4);
      margin-bottom: var(--space-8);
    }
    .brief-limitations {
      margin-top: var(--space-8);
      padding: var(--space-5);
      background: var(--stone-100);
      border-radius: var(--radius-lg);
      font-size: var(--text-xs);
      color: var(--stone-700);
      line-height: var(--leading-normal);
      border-left: 3px solid var(--stone-500);
    }

    //—— Sources
    .section-sources {
      padding: var(--space-20) var(--container-padding);
    }
    .source-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: var(--space-4) 0;
      border-bottom: 1px solid var(--color-border);
    }
    .source-imported {
      font-size: var(--text-xs);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
    }

    //—— Recreation
    .section-recreation {
      padding: var(--space-20) var(--container-padding);
    }
    .recreation-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-4);
    }

    //—— Transit
    .section-transit {
      padding: var(--space-20) var(--container-padding);
    }
    .transit-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: var(--space-4);
    }

    //—— Green space
    .section-greenspace {
      padding: var(--space-20) var(--container-padding);
    }
    .greenspace-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-4);
    }
    .green-limitation {
      margin-top: var(--space-4);
      padding: var(--space-4);
      background: var(--stone-100);
      border-left: 3px solid var(--stone-400);
      border-radius: var(--radius-md);
      font-size: var(--text-xs);
      color: var(--stone-700);
      line-height: var(--leading-normal);
    }

    //—— Accessibility
    .section-accessibility {
      padding: var(--space-20) var(--container-padding);
    }
    .accessibility-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-4);
    }

    //—— Pets
    .section-pets {
      padding: var(--space-20) var(--container-padding);
    }
    .pet-label-note {
      font-size: var(--text-xs);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
      margin-bottom: var(--space-4);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }
    .pets-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: var(--space-4);
    }

    //—— Winter
    .section-winter {
      padding: var(--space-20) var(--container-padding);
    }
    .winter-alert {
      display: flex;
      gap: var(--space-4);
      padding: var(--space-6);
      background: var(--sky-100);
      border: 1px solid var(--sky-300);
      border-radius: var(--radius-lg);
      align-items: flex-start;
    }
    .winter-icon {
      font-size: var(--text-2xl);
      flex-shrink: 0;
    }
    .winter-status {
      font-weight: var(--weight-bold);
      font-size: var(--text-base);
      margin-bottom: var(--space-1);
    }
    .winter-disclaimer {
      font-size: var(--text-xs);
      color: var(--stone-600);
      line-height: var(--leading-normal);
    }

    //—— Responsive
    @media (max-width: 768px) {
      .hero-facts { gap: var(--space-4); }
      .hero-fact { flex: 1 1 40%; }
      .glance-grid { grid-template-columns: 1fr 1fr; }
      .housing-grid { grid-template-columns: 1fr; }
      .access-grid { grid-template-columns: 1fr 1fr; }
      .dev-metrics { grid-template-columns: 1fr 1fr; }
      .recreation-grid { grid-template-columns: 1fr 1fr; }
      .transit-grid { grid-template-columns: 1fr 1fr; }
      .greenspace-grid { grid-template-columns: 1fr 1fr; }
      .accessibility-grid { grid-template-columns: 1fr 1fr; }
      .pets-grid { grid-template-columns: 1fr 1fr; }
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
  loadError = signal(false);

  constructor(private route: ActivatedRoute, private api: ApiService) {
    this.route.paramMap.subscribe((params) => {
      const slug = params.get('slug');
      if (slug) {
        this.overview.set(null);
        this.loadError.set(false);
        this.api.getNeighbourhoodDetail(slug).subscribe({
          next: (data) => {
            this.overview.set(data);
            this.loadError.set(false);
          },
          error: () => {
            this.overview.set(null);
            this.loadError.set(true);
          },
        });
      }
    });
  }

  formatCurrency(value: number | null): string {
    if (value === null || value === undefined || value <= 0) {
      return 'No data';
    }

    return '$' + value.toLocaleString();
  }

  formatNumber(value: number | null | undefined): string {
    if (value === null || value === undefined) return '0';
    return Math.round(value).toLocaleString();
  }

  formatDecimal1(value: number | null | undefined): string {
    if (value === null || value === undefined) return '0.0';
    return (Math.round(value * 10) / 10).toFixed(1);
  }

  formatDistanceKm(value: number | null | undefined): string {
    if (value === null || value === undefined || value <= 0) return '0';
    if (value < 0.1) return '<0.1';
    return value.toLocaleString(undefined, {
      minimumFractionDigits: value < 10 ? 1 : 0,
      maximumFractionDigits: value < 10 ? 1 : 0,
    });
  }

  formatSmallPercent(value: number | null | undefined): string {
    if (value === null || value === undefined || value <= 0) return '0';
    if (value < 0.1) return '<0.1';
    return (Math.round(value * 10) / 10).toFixed(1);
  }

  formatYear(value: number | null): string {
    return value ? value.toString() : 'No data';
  }

  formatPercent(value: number | null): string {
    return value === null || value === undefined ? 'No data' : `${Math.round(value)}%`;
  }

  percentageWidth(value: number | null): number {
    return Math.max(0, Math.min(value ?? 0, 100));
  }

  hasHousingTypeData(data: NeighbourhoodOverview): boolean {
    return data.housing.singleDetachedPercentage !== null ||
      data.housing.rowHousePercentage !== null ||
      data.housing.apartmentPercentage !== null;
  }

  sourceByDataset(data: NeighbourhoodOverview, datasetId: string) {
    return data.freshness.sources.find((source) => source.datasetId === datasetId);
  }

  hasImportedSource(data: NeighbourhoodOverview, datasetIds: string[]): boolean {
    return data.freshness.sources.some((source) =>
      datasetIds.includes(source.datasetId) && !source.importedUtc.startsWith('0001-'));
  }

  hasSummary(data: NeighbourhoodOverview): boolean {
    return Boolean(
      data.summary.overview ||
      data.summary.strengths.length ||
      data.summary.tradeoffs.length ||
      data.summary.recentChanges.length ||
      data.summary.verificationItems.length ||
      data.summary.dataLimitations
    );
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
