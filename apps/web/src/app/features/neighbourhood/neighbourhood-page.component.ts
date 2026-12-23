import { Component, computed, signal, OnInit } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { MetricCardComponent } from '../../shared/components/metric-card/metric-card.component';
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
    SourceLinkComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    PersonalFitBuilderComponent,
  ],
  template: `
    @if (overview(); as data) {
      <main class="detail-page">
        <!-- Hero Section -->
        <section class="section-hero">
          <div class="hero-bg">
            <div class="hero-mesh"></div>
          </div>
          <div class="hero-content container">
            <div class="hero-breadcrumb">
              <a routerLink="/explore">
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                  <line x1="19" y1="12" x2="5" y2="12"></line>
                  <polyline points="12 19 5 12 12 5"></polyline>
                </svg>
                Back to Explore
              </a>
            </div>
            <div class="hero-title-row">
              <div>
                <h1 class="hero-name">{{ data.neighbourhood.name }}</h1>
                <p class="hero-meta">Ward {{ data.neighbourhood.ward }} · {{ data.neighbourhood.neighbourhoodType }}</p>
              </div>
              <div class="hero-actions">
                <a [routerLink]="['/compare']" [queryParams]="{a: data.neighbourhood.slug}" class="btn btn-primary hover-rise">
                  ⚖️ Compare Area
                </a>
                <button class="btn btn-secondary hover-rise" (click)="copyUrl()">
                  🔗 Copy Link
                </button>
              </div>
            </div>
            <p class="hero-description">{{ data.neighbourhood.description }}</p>
          </div>
        </section>

        <!-- Hubs Wrapper -->
        <div class="hubs-wrapper container">
          
          <!-- HUB 1: SUMMARY & FIT -->
          <section id="summary" class="hub-section">
            <div class="hub-header">
              <span class="hub-tag">Hub 1</span>
              <h2 class="hub-title">Summary & Personal Fit</h2>
              <p class="hub-desc">Get an overview of this community, match it to your personal preferences, and view active construction disruptions.</p>
            </div>

            <!-- Side-by-side Brief and Disruptions -->
            <div class="panel-split">
              <!-- Brief Card -->
              @if (hasSummary(data)) {
                <div class="brief-box glass-card">
                  <div class="ai-brief-header">
                    <h3 class="panel-card-title">🤖 AI Executive Brief</h3>
                    <span class="ai-brief-badge">⚡ AI-Powered Analysis</span>
                  </div>
                  
                  @if (data.summary.overview) {
                    <p class="brief-overview">{{ data.summary.overview }}</p>
                  }

                  <div class="brief-grid">
                    @if (data.summary.strengths.length) {
                      <div class="brief-col">
                        <h4 class="brief-subheading text-emerald">✅ AI-Generated Strengths</h4>
                        <ul class="brief-list">
                          @for (s of data.summary.strengths; track s) {
                            <li class="brief-item">
                              <span class="bullet-icon check-bullet">✓</span>
                              <span>{{ s }}</span>
                            </li>
                          }
                        </ul>
                      </div>
                    }

                    @if (data.summary.tradeoffs.length) {
                      <div class="brief-col">
                        <h4 class="brief-subheading text-coral">⚠️ AI-Generated Trade-offs</h4>
                        <ul class="brief-list">
                          @for (t of data.summary.tradeoffs; track t) {
                            <li class="brief-item">
                              <span class="bullet-icon warn-bullet">!</span>
                              <span>{{ t }}</span>
                            </li>
                          }
                        </ul>
                      </div>
                    }
                  </div>

                  @if (data.summary.recentChanges.length || data.summary.verificationItems.length) {
                    <div class="brief-grid border-top">
                      @if (data.summary.recentChanges.length) {
                        <div class="brief-col">
                          <h4 class="brief-subheading">🔄 Recent Changes</h4>
                          <ul class="brief-list dotted">
                            @for (c of data.summary.recentChanges; track c) {
                              <li>{{ c }}</li>
                            }
                          </ul>
                        </div>
                      }

                      @if (data.summary.verificationItems.length) {
                        <div class="brief-col">
                          <h4 class="brief-subheading">🔍 What to Verify</h4>
                          <ul class="brief-list dotted">
                            @for (v of data.summary.verificationItems; track v) {
                              <li>{{ v }}</li>
                            }
                          </ul>
                        </div>
                      }
                    </div>
                  }

                  @if (data.summary.dataLimitations) {
                    <p class="brief-limitations">
                      <strong>Data Limitations:</strong> {{ data.summary.dataLimitations }}
                    </p>
                  }
                  <p class="brief-ai-footer">🤖 Note: This summary brief is compiled by our AI model using city open datasets to extract local strengths and trends.</p>
                </div>
              }

              <!-- Disruptions Wrapper -->
              <div class="disruptions-wrapper glass-card">
                <h3 class="panel-card-title">Construction & Road Closures</h3>
                <p class="panel-card-desc">Active road closures or utility works inside the community boundaries.</p>
                
                @if (data.disruptions.length) {
                  <div class="disruption-list">
                    @for (d of data.disruptions; track d.id) {
                      <div class="disruption-card">
                        <div class="disruption-status" [class.active]="d.status === 'Active'">{{ d.status }}</div>
                        <div class="disruption-body">
                          <div class="disruption-type">{{ d.type }}</div>
                          <div class="disruption-desc">{{ d.description }}</div>
                          <div class="disruption-dates">
                            📅 {{ d.startDate | date:'dd MMM yyyy' }} —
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
              </div>
            </div>

            <!-- Fit Builder (Full Width) -->
            <div class="fit-builder-wrapper glass-card">
              <app-personal-fit-builder
                [slug]="data.neighbourhood.slug"
                [percentiles]="data.percentiles"
              />
            </div>
          </section>

          <!-- HUB 2: HOUSING & GROWTH -->
          <section id="housing" class="hub-section">
            <div class="hub-header">
              <span class="hub-tag">Hub 2</span>
              <h2 class="hub-title">Housing & Growth</h2>
              <p class="hub-desc">Review municipal property assessment records, estimated residential account distributions, and building permits.</p>
            </div>

            <!-- Housing Cards Grid -->
            <div class="panel-grid-3">
              <app-metric-card
                [value]="housingMetricValue(data, formatCurrency(data.housing.medianAssessedValue))"
                label="Median assessed value"
                [percentile]="hasLowHousingSample(data) ? null : (1 - data.percentiles['medianAssessedValue']) * 100"
                [subtitle]="hasLowHousingSample(data) ? housingSampleNote(data) : 'Middle 50%: ' + formatCurrency(data.housing.lowerQuartileValue) + ' – ' + formatCurrency(data.housing.upperQuartileValue)"
                [color]="'var(--prairie-500)'"
              />
              <app-metric-card
                [value]="housingMetricValue(data, formatYear(data.housing.medianYearBuilt))"
                label="Typical year built"
                [percentile]="hasLowHousingSample(data) ? null : data.percentiles['medianYearBuilt'] * 100"
                [color]="'var(--prairie-500)'"
              />
              <app-metric-card
                [value]="data.development.buildingPermits12Months"
                label="Building permits (12 months)"
                [percentile]="data.percentiles['buildingPermits12Months'] * 100"
                [color]="'var(--prairie-500)'"
              />
            </div>

            <!-- Trend and Mix side-by-side -->
            <div class="panel-split">
              <!-- Trend Chart -->
              <div class="split-col glass-card">
                <h3 class="panel-card-title">Assessment Value Trend</h3>
                <p class="panel-card-desc">Median property values mapped over calendar years.</p>
                
                @if (!hasLowHousingSample(data) && data.housing.assessmentTrend.length) {
                  <div class="trend-bars-container">
                    <div class="trend-bars">
                      @for (point of data.housing.assessmentTrend; track point.year) {
                        <div class="trend-bar-wrapper">
                          <div class="trend-value">{{ formatCurrency(point.medianValue) }}</div>
                          <div
                            class="trend-bar"
                            [style.height]="(point.medianValue / maxAssessment(data) * 135) + 'px'"
                          ></div>
                          <div class="trend-year">{{ point.year }}</div>
                        </div>
                      }
                    </div>
                  </div>
                } @else {
                  <app-empty-state
                    title="Limited housing sample"
                    [description]="housingSampleNote(data)"
                  />
                }
              </div>

              <!-- Account Mix -->
              <div class="split-col glass-card">
                <h3 class="panel-card-title">Estimated Account Mix</h3>
                <p class="panel-card-desc">Categorization of residential accounts on the property register.</p>
                
                @if (hasHousingTypeData(data) && !hasLowHousingSample(data)) {
                  <div class="type-bars">
                    <div class="type-row">
                      <span class="type-label">One account per address (Detached)</span>
                      <div class="type-track">
                        <div class="type-fill" [style.width.%]="percentageWidth(data.housing.singleDetachedPercentage)"></div>
                      </div>
                      <span class="type-pct">{{ formatPercent(data.housing.singleDetachedPercentage) }}</span>
                    </div>
                    <div class="type-row">
                      <span class="type-label">Small multi-unit address (Row/Duplex)</span>
                      <div class="type-track">
                        <div class="type-fill type-rowhouse" [style.width.%]="percentageWidth(data.housing.rowHousePercentage)"></div>
                      </div>
                      <span class="type-pct">{{ formatPercent(data.housing.rowHousePercentage) }}</span>
                    </div>
                    <div class="type-row">
                      <span class="type-label">Suite or large multi-unit (Apartment)</span>
                      <div class="type-track">
                        <div class="type-fill type-apartment" [style.width.%]="percentageWidth(data.housing.apartmentPercentage)"></div>
                      </div>
                      <span class="type-pct">{{ formatPercent(data.housing.apartmentPercentage) }}</span>
                    </div>
                  </div>
                  <p class="access-note">
                    Estimated from residential assessment accounts grouped by civic address. This is not an official structure-type field.
                  </p>
                } @else {
                  <app-empty-state
                    title="Account mix unavailable"
                    [description]="hasLowHousingSample(data) ? housingSampleNote(data) : 'The current assessment source does not provide enough residential account detail to estimate this mix.'"
                  />
                }
                <div class="housing-extra">
                  <span>🏛️ <strong>{{ data.housing.residentialPropertyCount.toLocaleString() }}</strong> properties</span>
                  <span>🚗 <strong>{{ formatPercent(data.housing.garagePercentage) }}</strong> with garage</span>
                </div>
              </div>
            </div>

            <!-- Development Activity -->
            <div class="development-box glass-card">
              <h3 class="panel-section-title">Development Activity</h3>
              <div class="panel-grid-4">
                <div class="dev-stat-card">
                  <span class="dev-stat-lbl">Development Permits</span>
                  <span class="dev-stat-val">{{ data.development.developmentPermits12Months }}</span>
                  <span class="dev-stat-sub">Past 12 months</span>
                </div>
                <div class="dev-stat-card">
                  <span class="dev-stat-lbl">Units Added</span>
                  <span class="dev-stat-val">{{ data.development.unitsAdded12Months }}</span>
                  <span class="dev-stat-sub">New residences built</span>
                </div>
                <div class="dev-stat-card">
                  <span class="dev-stat-lbl">Building Permits</span>
                  <span class="dev-stat-val">{{ data.development.buildingPermits24Months }}</span>
                  <span class="dev-stat-sub">Past 24 months</span>
                </div>
                <div class="dev-stat-card">
                  <span class="dev-stat-lbl">Activity Trend</span>
                  <span class="dev-stat-val trend-val-indicator" [class]="data.development.trend">{{ data.development.trend }}</span>
                  <span class="dev-stat-sub">Growth vector</span>
                </div>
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
            </div>
          </section>

          <!-- HUB 3: AMENITIES & CONNECTIVITY -->
          <section id="amenities" class="hub-section">
            <div class="hub-header">
              <span class="hub-tag">Hub 3</span>
              <h2 class="hub-title">Amenities & Connectivity</h2>
              <p class="hub-desc">Review local parks, playgrounds, recreation facilities, transit access density, cycling routes, and school proximity.</p>
            </div>

            <!-- Combined Grid of Sub-groups -->
            <div class="panel-split">
              <!-- Outdoor & Leisure Group -->
              <div class="split-col glass-card">
                <h3 class="panel-card-title">🌲 Outdoor Spaces & Leisure</h3>
                <p class="panel-card-desc">Municipal green spaces, recreational facilities, and sports setups.</p>
                
                <div class="panel-grid-2">
                  <app-metric-card [value]="data.amenities.parks" label="Parks" [color]="'var(--spruce-600)'" />
                  <app-metric-card [value]="data.amenities.playgrounds" label="Playgrounds" [color]="'var(--spruce-600)'" />
                  <app-metric-card [value]="data.familyAmenities?.sportsFields ?? 0" label="Sports fields" [color]="'var(--spruce-600)'" />
                  <app-metric-card [value]="data.familyAmenities?.tennisCourts ?? 0" label="Tennis courts" [color]="'var(--spruce-600)'" />
                </div>

                @if (hasImportedSource(data, ['nz3t-vyg3', 'kaps-rk7z', 'jyra-si4k', 'my5s-s4eh', 'gngq-scch', 'h5ce-uubp'])) {
                  <div class="sub-group-section border-top">
                    <h4 class="sub-group-title">Recreation Centres & Halls</h4>
                    <div class="panel-grid-2">
                      <app-metric-card [value]="data.recreation?.facilityCount ?? 0" label="Rec Facilities" [color]="'var(--river-500)'" />
                      <app-metric-card [value]="data.community?.hallCount ?? 0" label="Community Halls" [color]="'var(--prairie-500)'" />
                      <app-metric-card [value]="data.familyAmenities?.sprayParks ?? 0" label="Spray Parks" [color]="'var(--sky-300)'" />
                      <app-metric-card [value]="data.familyAmenities?.outdoorPools ?? 0" label="Outdoor Pools" [color]="'var(--sky-300)'" />
                    </div>
                    @if (data.familyAmenities?.greenShackInfo) {
                      <p class="access-note info-alert">ℹ️ {{ data.familyAmenities!.greenShackInfo }}</p>
                    }
                  </div>
                }
              </div>

              <!-- Transit & Distance Group -->
              <div class="split-col glass-card">
                <h3 class="panel-card-title">🚌 Transit & municipal Access</h3>
                <p class="panel-card-desc">Municipal bus networks, LRT station benchmarks, and bike lane routes.</p>
                
                <div class="panel-grid-2">
                  <app-metric-card [value]="data.amenities.transitStops" label="Bus stops" [color]="'var(--river-500)'" />
                  <app-metric-card [value]="data.transit?.lrtStationCount ?? 0" label="LRT stations" [color]="'var(--river-500)'" />
                  <app-metric-card [value]="formatDistanceKm(data.cycling?.bikeRouteLengthKm)" [unit]="'km'" label="Cycling paths" [color]="'var(--spruce-600)'" />
                  <app-metric-card [value]="data.accessibility?.accessibleAmenities ?? 0" label="Accessible washrooms" [color]="'var(--river-500)'" />
                </div>

                <!-- Distance indicators -->
                @if (data.transit?.nearestLrtMetres != null || data.cycling?.nearestRouteMetres != null) {
                  <div class="sub-group-section border-top">
                    <h4 class="sub-group-title">Nearest Transit Benchmarks</h4>
                    <ul class="brief-list dotted compact-list">
                      @if (data.transit?.nearestLrtMetres != null) {
                        <li>Nearest LRT: <strong>{{ (data.transit!.nearestLrtMetres! / 1000) | number:'1.1-1' }} km</strong> away</li>
                      }
                      @if (data.cycling?.nearestRouteMetres != null) {
                        <li>Nearest cycling track: <strong>{{ (data.cycling!.nearestRouteMetres! / 1000) | number:'1.1-1' }} km</strong> away</li>
                      }
                    </ul>
                  </div>
                }

                <!-- Schools & Libraries -->
                <div class="sub-group-section border-top">
                  <h4 class="sub-group-title">Schools & Libraries Proximity</h4>
                  <div class="panel-grid-2">
                    <app-metric-card [value]="data.amenities.schoolsNearby" label="Schools (within 3km)" [color]="'var(--sky-300)'" />
                    <app-metric-card [value]="data.amenities.librariesNearby" label="Libraries (within 3km)" [color]="'var(--sky-300)'" />
                  </div>
                  @if (data.amenities.nearestLibraryKm !== null) {
                    <p class="access-note">📍 Nearest library center is <strong>{{ data.amenities.nearestLibraryKm }} km</strong> away.</p>
                  }
                </div>
              </div>
            </div>
          </section>

          <!-- HUB 4: LIFESTYLE & SERVICES -->
          <section id="lifestyle" class="hub-section">
            <div class="hub-header">
              <span class="hub-tag">Hub 4</span>
              <h2 class="hub-title">Lifestyle & Municipal Services</h2>
              <p class="hub-desc">Review local pets licensing density, 311 request trends, winter route clearing, and registry source dates.</p>
            </div>

            <!-- Winter Route Banner -->
            @if (data.winter?.activeSnowRoutes) {
              <div class="winter-box glass-card">
                <h3 class="panel-card-title text-sky">❄️ Winter Snow route clearing</h3>
                <div class="winter-alert">
                  <p class="winter-status"><strong>{{ data.winter!.activeSnowRoutes }}</strong> active snow-clearing routes currently scheduled.</p>
                  <p class="winter-disclaimer">Parking rules apply. These parameters change according to city weather schedules.</p>
                </div>
              </div>
            }

            <!-- Grid of 311 and Pets -->
            <div class="panel-split">
              <!-- 311 service requests chart -->
              <div class="split-col glass-card">
                <h3 class="panel-card-title">311 Service Request Trends</h3>
                <p class="panel-card-desc">Average requests submitted by residents compared directly with city averages.</p>
                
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
                <p class="access-note" style="margin-top: var(--space-4);">
                  Request volume may reflect population density, reporting behaviors, or seasonal anomalies — not actual service quality.
                </p>
              </div>

              <!-- Pet licensing & Canopy density -->
              <div class="split-col glass-card">
                <h3 class="panel-card-title">🐾 Pets & Urban Canopy</h3>
                <p class="panel-card-desc">Local pet licensing registrations and tree count indicators.</p>

                @if (hasImportedSource(data, ['5squ-mg4w'])) {
                  <div class="panel-grid-2">
                    <div class="pet-card">
                      <span class="pet-icon-lbl">🐕 Licensed Dogs</span>
                      <span class="pet-stat-val">{{ data.pets?.licensedDogs ?? 0 }}</span>
                    </div>
                    <div class="pet-card">
                      <span class="pet-icon-lbl">🐈 Licensed Cats</span>
                      <span class="pet-stat-val">{{ data.pets?.licensedCats ?? 0 }}</span>
                    </div>
                  </div>
                }

                @if (hasImportedSource(data, ['eecg-fc54', 'ct88-r8tk'])) {
                  <div class="sub-group-section border-top">
                    <h4 class="sub-group-title">Municipal Tree Canopy</h4>
                    <div class="panel-grid-2">
                      <app-metric-card [value]="(data.greenSpace?.treeCount ?? 0).toLocaleString()" label="City Trees" [color]="'var(--spruce-600)'" />
                      <app-metric-card [value]="formatSmallPercent(data.greenSpace?.naturalizedAreaPct)" [unit]="'%'" label="Naturalized Area" [color]="'var(--prairie-500)'" />
                    </div>
                  </div>
                }
              </div>
            </div>

            <!-- Dataset Freshness Sources (Registry) -->
            <div class="sources-box glass-card">
              <h3 class="panel-card-title">Sources & Data Refresh Registry</h3>
              <p class="panel-card-desc">Municipal datasets sourced via the Edmonton Socrata catalog.</p>
              
              <div class="sources-list">
                @for (source of data.freshness.sources; track source.datasetId) {
                  <div class="source-row">
                    <app-source-link [source]="source"/>
                    <span class="source-imported">Imported {{ source.importedUtc | date:'dd MMM yyyy' }}</span>
                  </div>
                }
              </div>
            </div>
          </section>

        </div>
      </main>
    } @else if (loadError()) {
      <app-error-state
        title="Neighbourhood data could not load"
        message="Please try again in a moment. The app did not receive usable data for this page."
      />
    } @else {
      <div class="page-loading">
        <div class="spinner-container">
          <div class="spinner"></div>
          <p>Loading neighbourhood details...</p>
        </div>
      </div>
    }
  `,
  styles: [`
    .detail-page {
      overflow-x: hidden;
      background: linear-gradient(180deg, rgba(247, 248, 244, 0.5) 0%, var(--color-bg) 100%);
      padding-bottom: var(--space-24);
    }
    .page-loading {
      min-height: calc(100vh - var(--header-height));
      display: flex;
      align-items: center;
      justify-content: center;
      color: var(--color-text-secondary);
      font-weight: var(--weight-medium);
      text-align: center;
    }
    .spinner-container {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-4);
      p {
        font-size: var(--text-sm);
        color: var(--stone-500);
      }
    }
    .spinner {
      width: 40px;
      height: 40px;
      border: 3px solid var(--stone-200);
      border-top-color: var(--color-primary);
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }
    @keyframes spin {
      to { transform: rotate(360deg); }
    }

    //—— Common Headers
    .panel-section-title {
      font-size: var(--text-xl);
      color: var(--ink-950);
      margin-bottom: var(--space-2);
      font-weight: var(--weight-bold);
      letter-spacing: -0.01em;
      &.text-sky {
        color: var(--color-primary-hover);
      }
    }
    .panel-section-desc {
      font-size: var(--text-sm);
      color: var(--stone-700);
      margin-bottom: var(--space-6);
    }

    //———— Hero Section
    .section-hero {
      position: relative;
      padding: var(--space-12) 0 var(--space-10);
      overflow: hidden;
      border-bottom: 1px solid var(--color-border);
    }
    .hero-bg {
      position: absolute;
      inset: 0;
      z-index: 0;
    }
    .hero-mesh {
      position: absolute;
      inset: -50px;
      background:
        radial-gradient(ellipse 80% 50% at 80% 40%, var(--river-100) 0%, transparent 70%),
        radial-gradient(ellipse 40% 40% at 20% 70%, var(--prairie-100) 0%, transparent 60%);
      opacity: 0.8;
      animation: fluidGradient 16s ease-in-out infinite alternate;
    }
    .hero-content {
      position: relative;
      z-index: 1;
    }
    .hero-breadcrumb {
      margin-bottom: var(--space-4);
      a {
        display: inline-flex;
        align-items: center;
        gap: var(--space-2);
        font-size: var(--text-sm);
        color: var(--color-text-secondary);
        font-weight: var(--weight-medium);
        transition: all var(--duration-fast);
        &:hover {
          color: var(--color-primary);
          text-decoration: none;
          transform: translateX(-2px);
        }
      }
    }
    .hero-title-row {
      display: flex;
      justify-content: space-between;
      align-items: flex-end;
      flex-wrap: wrap;
      gap: var(--space-4);
      margin-bottom: var(--space-4);
    }
    .hero-name {
      font-size: clamp(2.25rem, 5vw, 3.25rem);
      letter-spacing: -0.03em;
      margin-bottom: var(--space-1);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      line-height: 1.1;
    }
    .hero-meta {
      font-size: var(--text-sm);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
    }
    .hero-actions {
      display: flex;
      gap: var(--space-3);
      .btn {
        padding: var(--space-2-5) var(--space-5);
        font-size: var(--text-sm);
      }
    }
    .hero-description {
      font-size: var(--text-base);
      color: var(--stone-700);
      max-width: 780px;
      line-height: var(--leading-relaxed);
    }
    //—— Hubs Wrapper & Sections
    .hubs-wrapper {
      margin-top: var(--space-8);
      display: flex;
      flex-direction: column;
      gap: var(--space-16);
    }
    .hub-section {
      scroll-margin-top: calc(var(--header-height) + 60px);
      display: flex;
      flex-direction: column;
      gap: var(--space-6);
    }
    .hub-header {
      border-bottom: 1px dashed var(--color-border);
      padding-bottom: var(--space-4);
    }
    .hub-tag {
      font-size: 10px;
      font-weight: var(--weight-bold);
      color: var(--color-primary);
      text-transform: uppercase;
      letter-spacing: 0.1em;
      display: inline-block;
      margin-bottom: var(--space-1);
    }
    .hub-title {
      font-size: var(--text-2xl);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      margin-bottom: var(--space-1);
    }
    .hub-desc {
      font-size: var(--text-sm);
      color: var(--stone-700);
    }

    //—— Reusable Layout Grids
    .panel-grid-3 {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-5);
    }
    .panel-grid-2 {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: var(--space-4);
    }
    .panel-grid-4 {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: var(--space-4);
    }
    .panel-split {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: var(--space-8);
      align-items: stretch;
    }
    .split-col {
      display: flex;
      flex-direction: column;
      height: 100%;
      padding: var(--space-6);
      box-sizing: border-box;
    }
    .panel-card-title {
      font-size: var(--text-base);
      font-weight: var(--weight-bold);
      margin-bottom: var(--space-1);
      color: var(--ink-950);
    }
    .panel-card-desc {
      font-size: var(--text-xs);
      color: var(--stone-500);
      margin-bottom: var(--space-4);
    }

    //—— TAB 1: Summary & Fit Styles
    .brief-box, .disruptions-wrapper {
      padding: var(--space-6);
      background: var(--white);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      box-shadow: var(--shadow-sm);
      height: 100%;
      box-sizing: border-box;
    }
    .ai-brief-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: var(--space-4);
      flex-wrap: wrap;
      gap: var(--space-2);
      .panel-card-title {
        margin-bottom: 0;
      }
    }
    .ai-brief-badge {
      font-size: 9px;
      font-weight: var(--weight-bold);
      background: rgba(26, 158, 170, 0.1);
      color: var(--color-primary-hover);
      padding: 2px var(--space-3);
      border-radius: var(--radius-full);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      border: 1px solid rgba(26, 158, 170, 0.2);
    }
    .brief-ai-footer {
      font-size: 10px;
      color: var(--stone-500);
      margin-top: var(--space-5);
      padding-top: var(--space-3);
      border-top: 1px solid var(--color-border);
      font-style: italic;
    }
    .brief-overview {
      font-size: var(--text-sm);
      line-height: var(--leading-relaxed);
      color: var(--color-text);
      font-weight: var(--weight-medium);
      border-left: 3px solid var(--color-primary);
      padding-left: var(--space-3);
      margin-bottom: var(--space-5);
    }
    .brief-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: var(--space-5);
      margin-bottom: var(--space-5);
      &.border-top {
        border-top: 1px solid var(--color-border);
        padding-top: var(--space-5);
        margin-bottom: 0;
      }
    }
    .brief-subheading {
      font-size: 11px;
      font-weight: var(--weight-bold);
      margin-bottom: var(--space-3);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }
    .text-emerald { color: var(--spruce-600); }
    .text-coral { color: var(--coral-500); }
    .brief-list {
      list-style: none;
      padding: 0;
      margin: 0;
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
      &.dotted {
        list-style-type: disc;
        padding-left: var(--space-4);
        li {
          font-size: var(--text-xs);
          color: var(--stone-700);
          line-height: var(--leading-relaxed);
        }
      }
    }
    .brief-item {
      display: flex;
      align-items: flex-start;
      gap: var(--space-2);
      font-size: var(--text-xs);
      color: var(--stone-700);
      line-height: 1.4;
    }
    .bullet-icon {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 16px;
      height: 16px;
      border-radius: var(--radius-full);
      font-size: 10px;
      font-weight: var(--weight-bold);
      flex-shrink: 0;
      margin-top: 1px;
    }
    .check-bullet {
      background: rgba(52, 116, 92, 0.1);
      color: var(--spruce-600);
    }
    .warn-bullet {
      background: rgba(229, 107, 93, 0.1);
      color: var(--coral-500);
    }
    .brief-limitations {
      margin-top: var(--space-5);
      padding: var(--space-3) var(--space-4);
      background: var(--stone-100);
      border-radius: var(--radius-lg);
      font-size: 11px;
      color: var(--stone-700);
      line-height: var(--leading-normal);
      border-left: 3px solid var(--stone-400);
    }

    .fit-builder-wrapper {
      padding: var(--space-6);
      border-radius: var(--radius-xl);
      background: var(--white);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-sm);
    }

    .disruption-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
      max-height: 380px;
      overflow-y: auto;
      padding-right: var(--space-1);
    }
    .disruption-card {
      display: flex;
      gap: var(--space-3);
      padding: var(--space-3) var(--space-4);
      background: var(--snow-50);
      border: 1px solid var(--color-border);
      border-left: 4px solid var(--color-accent-disruption);
      border-radius: var(--radius-md);
      transition: all var(--duration-normal);
      &:hover {
        transform: translateX(2px);
        background: var(--white);
        box-shadow: var(--shadow-sm);
      }
    }
    .disruption-status {
      font-size: 10px;
      padding: var(--space-1) var(--space-2);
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
      font-size: var(--text-sm);
      margin-bottom: var(--space-1);
      color: var(--ink-950);
    }
    .disruption-desc {
      font-size: var(--text-xs);
      color: var(--color-text-secondary);
      margin-bottom: var(--space-1);
      line-height: var(--leading-normal);
    }
    .disruption-dates {
      font-size: 10px;
      color: var(--stone-500);
      font-weight: var(--weight-medium);
    }

    //—— TAB 2: Housing Details Styles
    .trend-bars-container {
      margin-top: auto;
      padding-top: var(--space-4);
    }
    .trend-bars {
      display: flex;
      align-items: flex-end;
      justify-content: space-around;
      gap: var(--space-4);
      height: 140px;
      padding-bottom: var(--space-2);
      border-bottom: 2px solid var(--stone-200);
    }
    .trend-bar-wrapper {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-2);
    }
    .trend-value {
      font-family: var(--font-mono);
      font-size: 9px;
      font-weight: var(--weight-bold);
      color: var(--ink-900);
    }
    .trend-bar {
      width: 44px;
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
      font-size: 10px;
      color: var(--stone-500);
      font-weight: var(--weight-semibold);
    }

    .type-bars {
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
      margin-bottom: var(--space-2);
      margin-top: var(--space-4);
    }
    .type-row {
      display: flex;
      align-items: center;
      gap: var(--space-3);
    }
    .type-label {
      font-size: 10px;
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      width: 140px;
      flex-shrink: 0;
    }
    .type-track {
      flex: 1;
      height: 8px;
      background: var(--stone-100);
      border-radius: var(--radius-full);
      overflow: hidden;
      border: 1px solid var(--color-border);
    }
    .type-fill {
      height: 100%;
      background: linear-gradient(to right, var(--spruce-400), var(--spruce-600));
      border-radius: var(--radius-full);
      transition: width var(--duration-slow) var(--ease-out);
      
      &.type-rowhouse { background: linear-gradient(to right, var(--prairie-300), var(--prairie-500)); }
      &.type-apartment { background: linear-gradient(to right, var(--river-300), var(--river-500)); }
    }
    .type-pct {
      font-family: var(--font-mono);
      font-size: 11px;
      font-weight: var(--weight-bold);
      width: 35px;
      text-align: right;
      color: var(--color-primary);
    }
    .housing-extra {
      display: flex;
      gap: var(--space-6);
      margin-top: auto;
      font-size: 11px;
      color: var(--stone-500);
      font-weight: var(--weight-medium);
      border-top: 1px solid var(--color-border);
      padding-top: var(--space-4);
    }
    .access-note {
      font-size: 10px;
      color: var(--stone-500);
      line-height: 1.4;
      &.info-alert {
        background: var(--sky-100);
        padding: var(--space-2) var(--space-3);
        border-radius: var(--radius-md);
        color: var(--color-primary-hover);
        font-weight: var(--weight-semibold);
        margin-top: var(--space-3);
        border: 1px solid var(--sky-300);
      }
    }

    .development-box, .recreation-box, .schools-box, .accessibility-box, .distances-card, .greenspace-box, .pets-box, .service-box, .sources-box, .winter-box {
      padding: var(--space-6);
      border-radius: var(--radius-xl);
      background: var(--white);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-sm);
    }

    .dev-stat-card {
      background: var(--snow-50);
      border: 1px solid var(--color-border);
      padding: var(--space-3);
      border-radius: var(--radius-lg);
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
    }
    .dev-stat-lbl {
      font-size: 10px;
      font-weight: var(--weight-bold);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--stone-500);
      margin-bottom: var(--space-1);
    }
    .dev-stat-val {
      font-family: var(--font-mono);
      font-size: var(--text-xl);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      margin-bottom: var(--space-1);
      &.trend-val-indicator {
        font-family: var(--font-body);
        font-size: var(--text-xs);
        text-transform: capitalize;
        padding: var(--space-1) var(--space-3);
        border-radius: var(--radius-full);
        background: rgba(229, 169, 61, 0.1);
        color: var(--prairie-500);
        &.increasing {
          background: rgba(52, 116, 92, 0.1);
          color: var(--spruce-600);
        }
        &.decreasing {
          background: rgba(229, 107, 93, 0.1);
          color: var(--coral-500);
        }
      }
    }
    .dev-stat-sub {
      font-size: 9px;
      color: var(--stone-500);
    }

    .dev-categories {
      margin-top: var(--space-5);
      h3 {
        font-size: var(--text-xs);
        font-weight: var(--weight-bold);
        color: var(--ink-950);
        margin-bottom: var(--space-2);
      }
      ul {
        list-style: none;
        padding: 0;
        margin: 0;
        display: flex;
        flex-wrap: wrap;
        gap: var(--space-2);
        li {
          background: var(--prairie-100);
          color: var(--color-primary-hover);
          font-size: var(--text-xs);
          padding: 4px var(--space-3);
          border-radius: var(--radius-full);
          font-weight: var(--weight-semibold);
          border: 1px solid rgba(229, 169, 61, 0.2);
        }
      }
    }

    //—— TAB 3: Amenities & Connectivity Hub Styles
    .sub-group-section {
      margin-top: var(--space-6);
      &.border-top {
        border-top: 1px solid var(--color-border);
        padding-top: var(--space-5);
      }
    }
    .sub-group-title {
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--stone-500);
      margin-bottom: var(--space-4);
    }
    .compact-list {
      li {
        font-size: var(--text-xs);
        color: var(--stone-700);
      }
    }

    //—— TAB 5: Lifestyle details
    .pet-card {
      display: flex;
      flex-direction: column;
      align-items: center;
      padding: var(--space-3);
      background: var(--snow-50);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-lg);
      text-align: center;
    }
    .pet-icon-lbl {
      font-size: 10px;
      font-weight: var(--weight-bold);
      color: var(--stone-700);
      margin-bottom: var(--space-1);
    }
    .pet-stat-val {
      font-family: var(--font-mono);
      font-size: var(--text-lg);
      font-weight: var(--weight-bold);
      color: var(--color-primary);
    }

    .service-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      margin-top: var(--space-2);
    }
    .service-row {
      display: flex;
      align-items: center;
      gap: var(--space-4);
    }
    .service-name {
      font-size: 11px;
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      width: 140px;
      flex-shrink: 0;
    }
    .service-bar-wrapper {
      flex: 1;
      height: 8px;
      background: var(--stone-100);
      border-radius: var(--radius-full);
      overflow: hidden;
      border: 1px solid var(--color-border);
    }
    .service-bar {
      height: 100%;
      background: linear-gradient(to right, var(--river-300), var(--river-500));
      border-radius: var(--radius-full);
      transition: width var(--duration-slow) var(--ease-out);
    }
    .service-value {
      font-size: 11px;
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      width: 160px;
      flex-shrink: 0;
      text-align: right;
    }
    .service-vs {
      font-size: 9px;
      color: var(--stone-500);
      font-weight: var(--weight-normal);
      display: block;
    }

    .sources-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-1);
    }
    .source-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: var(--space-2-5) 0;
      border-bottom: 1px solid var(--stone-100);
      &:last-child {
        border-bottom: none;
      }
    }
    .source-imported {
      font-size: var(--text-xs);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
    }

    .winter-alert {
      padding: var(--space-3) var(--space-4);
      background: var(--sky-100);
      border: 1px solid var(--sky-300);
      border-radius: var(--radius-lg);
      margin-top: var(--space-2);
    }
    .winter-status {
      font-size: var(--text-xs);
      color: var(--color-primary-hover);
      margin-bottom: var(--space-1);
    }
    .winter-disclaimer {
      font-size: 10px;
      color: var(--stone-600);
    }

    .green-limitation {
      font-size: 10px;
      color: var(--coral-500);
      background: rgba(229, 107, 93, 0.05);
      border: 1px solid var(--coral-100);
      padding: var(--space-2) var(--space-3);
      border-radius: var(--radius-md);
      margin-top: var(--space-3);
    }

    //—— Animations
    @keyframes fluidGradient {
      0% { background-position: 0% 50%; }
      50% { background-position: 100% 50%; }
      100% { background-position: 0% 50%; }
    }

    //—— Responsive Styles
    @media (max-width: 992px) {
      .panel-split {
        grid-template-columns: 1fr;
        gap: var(--space-6);
      }
    }

    @media (max-width: 768px) {
      .hero-title-row {
        flex-direction: column;
        align-items: flex-start;
        gap: var(--space-3);
        .hero-actions {
          width: 100%;
          .btn {
            flex: 1;
            justify-content: center;
          }
        }
      }
      .panel-grid-3 {
        grid-template-columns: 1fr;
      }
      .panel-grid-2 {
        grid-template-columns: 1fr;
      }
      .panel-grid-4 {
        grid-template-columns: 1fr 1fr;
      }
      .brief-grid {
        grid-template-columns: 1fr;
        gap: var(--space-4);
      }
    }

    @media (max-width: 480px) {
      .panel-grid-4 {
        grid-template-columns: 1fr;
      }
      .type-row {
        flex-direction: column;
        align-items: flex-start;
        gap: var(--space-2);
      }
      .type-label {
        width: 100%;
      }
      .type-track {
        width: 100%;
      }
      .type-pct {
        align-self: flex-end;
      }
      .service-row {
        flex-direction: column;
        align-items: flex-start;
        gap: var(--space-2);
      }
      .service-name {
        width: 100%;
      }
      .service-bar-wrapper {
        width: 100%;
      }
      .service-value {
        width: 100%;
        text-align: left;
      }
    }
  `]
})
export class NeighbourhoodPageComponent implements OnInit {
  overview = signal<NeighbourhoodOverview | null>(null);
  loadError = signal(false);

  constructor(private route: ActivatedRoute, private api: ApiService, private router: Router) {}

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const slug = params.get('slug');
      if (slug) {
        this.overview.set(null);
        this.loadError.set(false);
        this.api.getNeighbourhoodDetail(slug).subscribe({
          next: (data) => {
            this.overview.set(data);
            this.loadError.set(false);
            if (data.neighbourhood.slug && data.neighbourhood.slug !== slug) {
              this.router.navigate(['/neighbourhood', data.neighbourhood.slug], { replaceUrl: true });
            }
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

  housingMetricValue(data: NeighbourhoodOverview, value: string): string {
    return this.hasLowHousingSample(data) ? 'Limited data' : value;
  }

  hasLowHousingSample(data: NeighbourhoodOverview): boolean {
    return data.housing.residentialPropertyCount > 0 && data.housing.residentialPropertyCount < 25;
  }

  housingSampleNote(data: NeighbourhoodOverview): string {
    return `Only ${data.housing.residentialPropertyCount.toLocaleString()} residential assessment accounts are available.`;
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
    return Math.max(...data.housing.assessmentTrend.map((p) => p.medianValue), 1);
  }

  maxRequests(data: NeighbourhoodOverview): number {
    return Math.max(...data.serviceRequests.map((s) => s.requestsPerThousand), 1);
  }

  copyUrl(): void {
    navigator.clipboard.writeText(window.location.href);
  }
}
