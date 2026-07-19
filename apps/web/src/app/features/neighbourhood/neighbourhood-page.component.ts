import { Component, computed, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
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

        <!-- Dashboard Body -->
        <section class="section-dashboard container">
          <!-- Sidebar Navigation -->
          <aside class="dashboard-sidebar">
            <div class="sidebar-inner glass-card">
              <button class="sidebar-link" [class.active]="activeTab() === 'overview'" (click)="activeTab.set('overview')">
                <span class="link-icon">📋</span>
                <span class="link-text">Overview & Fit</span>
              </button>
              <button class="sidebar-link" [class.active]="activeTab() === 'housing'" (click)="activeTab.set('housing')">
                <span class="link-icon">🏠</span>
                <span class="link-text">Housing & Growth</span>
              </button>
              <button class="sidebar-link" [class.active]="activeTab() === 'amenities'" (click)="activeTab.set('amenities')">
                <span class="link-icon">🌲</span>
                <span class="link-text">Amenities & Parks</span>
              </button>
              <button class="sidebar-link" [class.active]="activeTab() === 'transit'" (click)="activeTab.set('transit')">
                <span class="link-icon">🚌</span>
                <span class="link-text">Transit & Access</span>
              </button>
              <button class="sidebar-link" [class.active]="activeTab() === 'lifestyle'" (click)="activeTab.set('lifestyle')">
                <span class="link-icon">🐾</span>
                <span class="link-text">Lifestyle & Services</span>
              </button>
            </div>
          </aside>

          <!-- Dashboard Content -->
          <div class="dashboard-content">
            <!-- TAB 1: OVERVIEW & FIT -->
            @if (activeTab() === 'overview') {
              <div class="tab-panel animate-fade-in">
                <!-- Summary Card -->
                @if (hasSummary(data)) {
                  <div class="brief-box glass-card">
                    <h2 class="panel-section-title">Plain-Language Brief</h2>
                    
                    @if (data.summary.overview) {
                      <p class="brief-overview">{{ data.summary.overview }}</p>
                    }

                    <div class="brief-grid">
                      @if (data.summary.strengths.length) {
                        <div class="brief-col">
                          <h3 class="brief-subheading text-emerald">✅ Key Strengths</h3>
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
                          <h3 class="brief-subheading text-coral">⚠️ Potential Trade-offs</h3>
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
                            <h3 class="brief-subheading">🔄 Recent Changes</h3>
                            <ul class="brief-list dotted">
                              @for (c of data.summary.recentChanges; track c) {
                                <li>{{ c }}</li>
                              }
                            </ul>
                          </div>
                        }

                        @if (data.summary.verificationItems.length) {
                          <div class="brief-col">
                            <h3 class="brief-subheading">🔍 What to Verify</h3>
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
                  </div>
                }

                <!-- Fit Builder -->
                <div class="fit-builder-wrapper glass-card">
                  <app-personal-fit-builder
                    [slug]="data.neighbourhood.slug"
                    [percentiles]="data.percentiles"
                  />
                </div>

                <!-- Active Disruptions -->
                <div class="disruptions-wrapper glass-card">
                  <h2 class="panel-section-title">Traffic & Construction Disruptions</h2>
                  <p class="panel-section-desc">Active road closures or utility works inside the community boundaries.</p>
                  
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
            }

            <!-- TAB 2: HOUSING & GROWTH -->
            @if (activeTab() === 'housing') {
              <div class="tab-panel animate-fade-in">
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

                <!-- Assessments & Mix Details -->
                <div class="panel-split glass-card">
                  <!-- Trend Chart -->
                  <div class="split-col">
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
                                [style.height]="(point.medianValue / maxAssessment(data) * 130) + 'px'"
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
                  <div class="split-col">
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

                <!-- Development Activity & Permits -->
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
              </div>
            }

            <!-- TAB 3: AMENITIES & PARKS -->
            @if (activeTab() === 'amenities') {
              <div class="tab-panel animate-fade-in">
                <!-- Metrics Grid -->
                <div class="panel-grid-3">
                  <app-metric-card
                    [value]="data.amenities.parks"
                    label="Parks"
                    [color]="'var(--spruce-600)'"
                    [percentile]="data.percentiles['parks'] * 100"
                  />
                  <app-metric-card
                    [value]="data.amenities.playgrounds"
                    label="Playgrounds"
                    [percentile]="data.percentiles['playgrounds'] * 100"
                    [color]="'var(--spruce-600)'"
                  />
                  <app-metric-card
                    [value]="data.amenities.accessiblePlaygrounds"
                    label="Accessible playgrounds"
                    [percentile]="data.percentiles['accessiblePlaygrounds'] * 100"
                    [color]="'var(--spruce-600)'"
                  />
                </div>

                <!-- Recreation Facilities & Leisure -->
                <div class="recreation-box glass-card">
                  <h2 class="panel-section-title">Recreation & Leisure Facilities</h2>
                  
                  @if (hasImportedSource(data, ['nz3t-vyg3', 'kaps-rk7z', 'jyra-si4k', 'my5s-s4eh', 'gngq-scch', 'h5ce-uubp'])) {
                    <div class="panel-grid-3">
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
                      <p class="access-note info-alert">ℹ️ {{ data.familyAmenities!.greenShackInfo }}</p>
                    }
                  } @else {
                    <app-empty-state
                      title="Recreation data pending"
                      description="Recreation facility data has not been imported yet."
                    />
                  }
                </div>

                <!-- Education & Knowledge Access -->
                <div class="schools-box glass-card">
                  <h2 class="panel-section-title">Schools & Library Distance</h2>
                  <div class="panel-grid-2">
                    <app-metric-card
                      [value]="data.amenities.schoolsNearby"
                      label="Schools nearby (within 3km)"
                      [subtitle]="data.amenities.schools + ' schools inside boundary'"
                      [color]="'var(--sky-300)'"
                    />
                    <app-metric-card
                      [value]="data.amenities.librariesNearby"
                      label="Libraries nearby (within 3km)"
                      [subtitle]="data.amenities.libraries + ' libraries inside boundary'"
                      [color]="'var(--sky-300)'"
                    />
                  </div>
                  @if (data.amenities.nearestLibraryKm !== null) {
                    <p class="access-note">
                      📍 Nearest library is approximately <strong>{{ data.amenities.nearestLibraryKm }} km</strong> from the neighbourhood center.
                    </p>
                  }
                </div>
              </div>
            }

            <!-- TAB 4: TRANSIT & ACCESS -->
            @if (activeTab() === 'transit') {
              <div class="tab-panel animate-fade-in">
                <!-- Transit Metrics Grid -->
                <div class="panel-grid-3">
                  <app-metric-card
                    [value]="data.amenities.transitStops"
                    label="Bus stops inside community"
                    [percentile]="(data.percentiles['transitStopsPerSqKm'] ?? 0) * 100"
                    [color]="'var(--river-500)'"
                  />
                  <app-metric-card
                    [value]="data.transit?.lrtStationCount ?? 0"
                    label="LRT stations inside community"
                    [percentile]="(data.transit?.lrtStationCount ?? 0) > 0 ? (data.percentiles['transitStopsPlusLrt'] ?? 0) * 100 : null"
                    [color]="'var(--river-500)'"
                  />
                  <app-metric-card
                    [value]="formatDistanceKm(data.cycling?.bikeRouteLengthKm)"
                    [unit]="'km'"
                    label="Bike route paths length"
                    [percentile]="(data.percentiles['bikeRoute'] ?? 0) * 100"
                    [color]="'var(--spruce-600)'"
                  />
                </div>

                <!-- Centroid Distances -->
                @if (data.transit?.nearestLrtMetres != null || data.cycling?.nearestRouteMetres != null) {
                  <div class="distances-card glass-card">
                    <h3 class="panel-card-title">Access Benchmarks</h3>
                    <ul class="brief-list dotted">
                      @if (data.transit?.nearestLrtMetres != null) {
                        <li>Nearest LRT station is roughly <strong>{{ (data.transit!.nearestLrtMetres! / 1000) | number:'1.1-1' }} km</strong> away.</li>
                      }
                      @if (data.cycling?.nearestRouteMetres != null) {
                        <li>Nearest municipal cycling route path is roughly <strong>{{ (data.cycling!.nearestRouteMetres! / 1000) | number:'1.1-1' }} km</strong> away.</li>
                      }
                    </ul>
                    <p class="access-note">Distances measured straight-line from neighbourhood center, not a specific address.</p>
                  </div>
                }

                <!-- Accessibility Grid -->
                <div class="accessibility-box glass-card">
                  <h2 class="panel-section-title">Barrier-Free Accessibility</h2>
                  @if (hasImportedSource(data, ['9nqb-w48x', 'fw8s-c5qn'])) {
                    <div class="panel-grid-3">
                      <app-metric-card
                        [value]="data.amenities.accessiblePlaygrounds"
                        label="Accessible playgrounds"
                        [color]="'var(--river-500)'"
                      />
                      <app-metric-card
                        [value]="data.accessibility?.accessibleAmenities ?? 0"
                        label="Accessible public washrooms"
                        [color]="'var(--river-500)'"
                      />
                      <app-metric-card
                        [value]="data.accessibility?.washroomCount ?? 0"
                        label="Total public washrooms"
                        [color]="'var(--river-500)'"
                      />
                    </div>
                    @if (data.accessibility?.hoursInfo) {
                      <p class="access-note info-alert">ℹ️ {{ data.accessibility!.hoursInfo }}</p>
                    }
                  } @else {
                    <app-empty-state
                      title="Accessibility data pending"
                      description="Accessibility information has not been imported yet."
                    />
                  }
                </div>
              </div>
            }

            <!-- TAB 5: LIFESTYLE & SERVICES -->
            @if (activeTab() === 'lifestyle') {
              <div class="tab-panel animate-fade-in">
                <!-- Winter Information Alerts -->
                @if (data.winter?.activeSnowRoutes) {
                  <div class="winter-box glass-card">
                    <h2 class="panel-section-title text-sky">❄️ Winter Active Snow Routes</h2>
                    <div class="winter-alert">
                      <p class="winter-status"><strong>{{ data.winter!.activeSnowRoutes }}</strong> active snow-clearing routes in progress.</p>
                      <p class="winter-disclaimer">Parking restrictions may apply. This status represents city schedules and changes dynamically.</p>
                    </div>
                  </div>
                }

                <!-- Green Canopy / Trees -->
                <div class="greenspace-box glass-card">
                  <h2 class="panel-section-title">Green Space & Urban Canopy</h2>
                  @if (hasImportedSource(data, ['eecg-fc54', 'ct88-r8tk'])) {
                    <div class="panel-grid-3">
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
                      <p class="green-limitation">⚠️ {{ data.greenSpace!.limitations }}</p>
                    }
                  } @else {
                    <app-empty-state
                      title="Green space data pending"
                      description="Tree and naturalized area data has not been imported yet."
                    />
                  }
                </div>

                <!-- Pet Licensing -->
                <div class="pets-box glass-card">
                  <h2 class="panel-section-title">🐾 Pet-Friendly Indicator</h2>
                  <p class="panel-section-desc">Active pet registrations currently licensed in the community.</p>
                  @if (hasImportedSource(data, ['5squ-mg4w'])) {
                    <div class="panel-grid-4">
                      <div class="pet-card">
                        <span class="pet-icon-lbl">🐕 Licensed Dogs</span>
                        <span class="pet-stat-val">{{ data.pets?.licensedDogs ?? 0 }}</span>
                      </div>
                      <div class="pet-card">
                        <span class="pet-icon-lbl">🐈 Licensed Cats</span>
                        <span class="pet-stat-val">{{ data.pets?.licensedCats ?? 0 }}</span>
                      </div>
                      <div class="pet-card">
                        <span class="pet-icon-lbl">🐶 Dogs per 1,000</span>
                        <span class="pet-stat-val">{{ formatNumber(data.pets?.dogsPerThousand) }}</span>
                      </div>
                      <div class="pet-card">
                        <span class="pet-icon-lbl">🐱 Cats per 1,000</span>
                        <span class="pet-stat-val">{{ formatNumber(data.pets?.catsPerThousand) }}</span>
                      </div>
                    </div>
                  } @else {
                    <app-empty-state
                      title="Pet data pending"
                      description="Pet licence data has not been imported yet."
                    />
                  }
                </div>

                <!-- 311 Service Requests -->
                <div class="service-box glass-card">
                  <h2 class="panel-section-title">311 Service Requests</h2>
                  <p class="panel-section-desc">Average requests submitted by residents compared directly with city-wide averages.</p>
                  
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
                </div>

                <!-- Sources & Refresh Registry -->
                <div class="sources-box glass-card">
                  <h2 class="panel-section-title">Sources & Data Refresh Registry</h2>
                  <div class="sources-list">
                    @for (source of data.freshness.sources; track source.datasetId) {
                      <div class="source-row">
                        <app-source-link [source]="source"/>
                        <span class="source-imported">Imported {{ source.importedUtc | date:'dd MMM yyyy' }}</span>
                      </div>
                    }
                  </div>
                </div>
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
      padding-bottom: var(--space-20);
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
      margin-bottom: var(--space-8);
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

    //—— Dashboard grid layout
    .section-dashboard {
      display: grid;
      grid-template-columns: 260px 1fr;
      gap: var(--space-8);
      align-items: flex-start;
    }

    //—— Sidebar Navigation
    .dashboard-sidebar {
      position: sticky;
      top: calc(var(--header-height) + var(--space-4));
      z-index: 10;
    }
    .sidebar-inner {
      display: flex;
      flex-direction: column;
      padding: var(--space-3);
      border-radius: var(--radius-xl);
      background: rgba(255, 255, 255, 0.7);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-sm);
      gap: var(--space-1);
    }
    .sidebar-link {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      padding: var(--space-3) var(--space-4);
      background: transparent;
      border: none;
      border-radius: var(--radius-md);
      cursor: pointer;
      text-align: left;
      font-family: var(--font-body);
      font-weight: var(--weight-medium);
      font-size: var(--text-sm);
      color: var(--stone-700);
      transition: all var(--duration-fast) var(--ease-out);
      width: 100%;
      &:hover {
        background: rgba(255, 255, 255, 0.6);
        color: var(--ink-950);
        padding-left: var(--space-5);
      }
      &.active {
        background: var(--color-primary);
        color: var(--white);
        box-shadow: 0 4px 10px rgba(26, 158, 170, 0.2);
        font-weight: var(--weight-semibold);
        &:hover {
          padding-left: var(--space-4);
          background: var(--color-primary);
        }
      }
    }

    //—— Content panels
    .dashboard-content {
      min-height: 500px;
    }
    .tab-panel {
      display: flex;
      flex-direction: column;
      gap: var(--space-8);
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
      gap: var(--space-5);
    }
    .panel-grid-4 {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: var(--space-4);
    }
    .panel-split {
      display: grid;
      grid-template-columns: 1fr 1.1fr;
      gap: var(--space-8);
      padding: var(--space-8);
      border-radius: var(--radius-xl);
      background: var(--white);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-sm);
    }
    .split-col {
      display: flex;
      flex-direction: column;
    }
    .panel-card-title {
      font-size: var(--text-lg);
      font-weight: var(--weight-bold);
      margin-bottom: var(--space-1);
      color: var(--ink-950);
    }
    .panel-card-desc {
      font-size: var(--text-xs);
      color: var(--stone-500);
      margin-bottom: var(--space-6);
    }

    //—— TAB 1: Overview & Fit Styles
    .brief-box {
      background: var(--white);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-8);
      box-shadow: var(--shadow-sm);
    }
    .brief-overview {
      font-size: var(--text-md);
      line-height: var(--leading-relaxed);
      color: var(--color-text);
      font-weight: var(--weight-medium);
      border-left: 4px solid var(--color-primary);
      padding-left: var(--space-4);
      margin-bottom: var(--space-6);
    }
    .brief-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: var(--space-6);
      margin-bottom: var(--space-6);
      &.border-top {
        border-top: 1px solid var(--color-border);
        padding-top: var(--space-6);
        margin-bottom: 0;
      }
    }
    .brief-subheading {
      font-size: var(--text-sm);
      font-weight: var(--weight-bold);
      margin-bottom: var(--space-4);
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
      gap: var(--space-3);
      &.dotted {
        list-style-type: disc;
        padding-left: var(--space-4);
        li {
          font-size: var(--text-sm);
          color: var(--stone-700);
          line-height: var(--leading-relaxed);
        }
      }
    }
    .brief-item {
      display: flex;
      align-items: flex-start;
      gap: var(--space-3);
      font-size: var(--text-sm);
      color: var(--stone-700);
      line-height: 1.4;
    }
    .bullet-icon {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 18px;
      height: 18px;
      border-radius: var(--radius-full);
      font-size: var(--text-xs);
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
      margin-top: var(--space-6);
      padding: var(--space-4) var(--space-5);
      background: var(--stone-100);
      border-radius: var(--radius-lg);
      font-size: var(--text-xs);
      color: var(--stone-700);
      line-height: var(--leading-normal);
      border-left: 3px solid var(--stone-400);
    }

    .fit-builder-wrapper, .disruptions-wrapper {
      padding: var(--space-8);
      border-radius: var(--radius-xl);
      background: var(--white);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-sm);
    }

    .disruption-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
    }
    .disruption-card {
      display: flex;
      gap: var(--space-4);
      padding: var(--space-4) var(--space-5);
      background: var(--snow-50);
      border: 1px solid var(--color-border);
      border-left: 4px solid var(--color-accent-disruption);
      border-radius: var(--radius-md);
      transition: all var(--duration-normal);
      &:hover {
        transform: translateX(4px);
        background: var(--white);
        box-shadow: var(--shadow-sm);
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

    //—— TAB 2: Housing Details Styles
    .trend-bars-container {
      margin-top: auto;
    }
    .trend-bars {
      display: flex;
      align-items: flex-end;
      justify-content: space-around;
      gap: var(--space-4);
      height: 190px;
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
      font-size: 10px;
      font-weight: var(--weight-bold);
      color: var(--ink-900);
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
      color: var(--stone-500);
      font-weight: var(--weight-semibold);
    }

    .type-bars {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      margin-bottom: var(--space-4);
    }
    .type-row {
      display: flex;
      align-items: center;
      gap: var(--space-3);
    }
    .type-label {
      font-size: var(--text-xs);
      font-weight: var(--weight-semibold);
      color: var(--ink-950);
      width: 170px;
      flex-shrink: 0;
    }
    .type-track {
      flex: 1;
      height: 10px;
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
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      width: 40px;
      text-align: right;
      color: var(--color-primary);
    }
    .housing-extra {
      display: flex;
      gap: var(--space-6);
      margin-top: var(--space-6);
      font-size: var(--text-xs);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
      border-top: 1px solid var(--color-border);
      padding-top: var(--space-4);
    }
    .access-note {
      font-size: 11px;
      color: var(--stone-500);
      line-height: 1.4;
      &.info-alert {
        background: var(--sky-100);
        padding: var(--space-3) var(--space-4);
        border-radius: var(--radius-md);
        color: var(--color-primary-hover);
        font-weight: var(--weight-medium);
        margin-top: var(--space-4);
        border: 1px solid var(--sky-300);
      }
    }

    .development-box, .recreation-box, .schools-box, .accessibility-box, .distances-card, .greenspace-box, .pets-box, .service-box, .sources-box, .winter-box {
      padding: var(--space-8);
      border-radius: var(--radius-xl);
      background: var(--white);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-sm);
    }

    .dev-stat-card {
      background: var(--snow-50);
      border: 1px solid var(--color-border);
      padding: var(--space-4);
      border-radius: var(--radius-lg);
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
    }
    .dev-stat-lbl {
      font-size: 11px;
      font-weight: var(--weight-bold);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--stone-500);
      margin-bottom: var(--space-1);
    }
    .dev-stat-val {
      font-family: var(--font-mono);
      font-size: var(--text-2xl);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      margin-bottom: var(--space-1);
      &.trend-val-indicator {
        font-family: var(--font-body);
        font-size: var(--text-sm);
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
      font-size: 10px;
      color: var(--stone-500);
    }

    .dev-categories {
      margin-top: var(--space-6);
      h3 {
        font-size: var(--text-sm);
        font-weight: var(--weight-bold);
        color: var(--ink-950);
        margin-bottom: var(--space-3);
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
          padding: 6px var(--space-3);
          border-radius: var(--radius-full);
          font-weight: var(--weight-semibold);
          border: 1px solid rgba(229, 169, 61, 0.3);
        }
      }
    }

    //—— TAB 5: Lifestyle details
    .pet-card {
      display: flex;
      flex-direction: column;
      align-items: center;
      padding: var(--space-4);
      background: var(--snow-50);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-lg);
      text-align: center;
    }
    .pet-icon-lbl {
      font-size: var(--text-xs);
      font-weight: var(--weight-semibold);
      color: var(--stone-700);
      margin-bottom: var(--space-2);
    }
    .pet-stat-val {
      font-family: var(--font-mono);
      font-size: var(--text-xl);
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
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      width: 170px;
      flex-shrink: 0;
    }
    .service-bar-wrapper {
      flex: 1;
      height: 10px;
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
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      color: var(--ink-950);
      width: 180px;
      flex-shrink: 0;
      text-align: right;
    }
    .service-vs {
      font-size: 10px;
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
      padding: var(--space-3) 0;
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
      padding: var(--space-4) var(--space-5);
      background: var(--sky-100);
      border: 1px solid var(--sky-300);
      border-radius: var(--radius-lg);
      margin-top: var(--space-3);
    }
    .winter-status {
      font-size: var(--text-sm);
      color: var(--color-primary-hover);
      margin-bottom: var(--space-1);
    }
    .winter-disclaimer {
      font-size: var(--text-xs);
      color: var(--stone-600);
    }

    .green-limitation {
      font-size: var(--text-xs);
      color: var(--coral-500);
      background: rgba(229, 107, 93, 0.05);
      border: 1px solid var(--coral-100);
      padding: var(--space-3) var(--space-4);
      border-radius: var(--radius-md);
      margin-top: var(--space-4);
    }

    //—— Animations
    @keyframes fluidGradient {
      0% { background-position: 0% 50%; }
      50% { background-position: 100% 50%; }
      100% { background-position: 0% 50%; }
    }

    //—— Responsive Dashboard Styles
    @media (max-width: 992px) {
      .section-dashboard {
        grid-template-columns: 1fr;
        gap: var(--space-6);
      }
      .dashboard-sidebar {
        position: static;
        width: 100%;
        overflow-x: auto;
        &::-webkit-scrollbar {
          display: none;
        }
        scrollbar-width: none;
      }
      .sidebar-inner {
        flex-direction: row;
        gap: var(--space-2);
        padding: var(--space-2);
        border-radius: var(--radius-full);
      }
      .sidebar-link {
        flex: 1;
        justify-content: center;
        white-space: nowrap;
        padding: var(--space-2-5) var(--space-4);
        border-radius: var(--radius-full);
        &:hover {
          padding-left: var(--space-4);
        }
      }
      .panel-split {
        grid-template-columns: 1fr;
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
export class NeighbourhoodPageComponent {
  overview = signal<NeighbourhoodOverview | null>(null);
  loadError = signal(false);

  // Tab State
  activeTab = signal<'overview' | 'housing' | 'amenities' | 'transit' | 'lifestyle'>('overview');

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
