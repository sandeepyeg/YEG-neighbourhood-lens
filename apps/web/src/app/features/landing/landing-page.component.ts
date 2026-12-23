import { Component, signal, computed, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { getAllNeighbourhoodOverviews, getFeaturedComparisons } from '../../core/state/fixtures';
import type { NeighbourhoodOverview } from '../../models/neighbourhood.model';

@Component({
  selector: 'app-landing-page',
  imports: [RouterLink, FormsModule],
  template: `
    <main class="landing">
      <!-- Hero -->
      <section class="hero">
        <div class="hero-bg">
          <div class="hero-map-shape"></div>
          <div class="hero-gradient"></div>
        </div>
        <div class="hero-content container">
          <div class="hero-text-block">
            <h1 class="hero-heading">Know the neighbourhood before<br>you make the move.</h1>
            <p class="hero-subtitle">
              Explore Edmonton neighbourhoods using public data on parks, transit, property assessments, development, construction and community services.
            </p>
            <div class="hero-actions">
              <a routerLink="/explore" class="btn btn-primary btn-lg hover-rise">Explore the Map</a>
              <a routerLink="/compare" class="btn btn-secondary btn-lg hover-rise">Compare Side-by-Side</a>
            </div>
          </div>

          <!-- Hero Search Card -->
          <div class="hero-search-card glass-card animate-slide-up">
            <h3 class="search-card-title">🔍 Quick Find</h3>
            <p class="search-card-desc">Type a neighbourhood to jump to its spotlight below.</p>
            <div class="search-container">
              <div class="search-input-wrapper">
                <input
                  type="text"
                  placeholder="e.g., Summerside, Garneau..."
                  [ngModel]="searchQuery()"
                  (ngModelChange)="onSearchChange($event)"
                  (keydown.enter)="searchOnMap()"
                  (focus)="showSuggestions.set(true)"
                  (blur)="onSearchBlur()"
                  class="search-input focus-ring"
                  aria-label="Quick search neighbourhoods"
                />
                @if (searchQuery()) {
                  <button class="clear-btn" (click)="clearSearch()" aria-label="Clear search">×</button>
                }
              </div>
              
              @if (showSuggestions() && searchQuery().trim().length > 0) {
                <div class="suggestions-dropdown glass-card animate-fade-in">
                  @for (n of filteredSuggestions(); track n.neighbourhood.slug) {
                    <button class="suggestion-item" (mousedown)="selectSuggestion(n.neighbourhood.slug)">
                      <div class="suggestion-info">
                        <span class="suggestion-name">{{ n.neighbourhood.name }}</span>
                        <span class="suggestion-ward">Ward {{ n.neighbourhood.ward }}</span>
                      </div>
                      <span class="suggestion-arrow">→</span>
                    </button>
                  }
                  
                  <button class="suggestion-item map-search-option" (mousedown)="searchOnMap()">
                    <div class="suggestion-info">
                      <span class="suggestion-name">🗺️ View "{{ searchQuery() }}" on Interactive Map</span>
                      <span class="suggestion-ward">Explore in YEG Map view</span>
                    </div>
                    <span class="suggestion-arrow">→</span>
                  </button>
                </div>
              }
            </div>
          </div>
        </div>
      </section>

      <!-- How It Works -->
      <section class="how container">
        <div class="section-header">
          <span class="section-tag">Methodology</span>
          <h2 class="section-heading">How YEG Lens Works</h2>
          <p class="section-subheading">We translate complex city datasets into simple, transparent, and actionable neighbourhood profiles.</p>
        </div>
        <div class="steps">
          <div class="step hover-rise">
            <div class="step-icon-wrapper">
              <svg class="step-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z" />
                <circle cx="12" cy="10" r="3" />
              </svg>
              <div class="step-number">1</div>
            </div>
            <h3>Pick Neighbourhoods</h3>
            <p>Browse the map view or search by name to select communities you want to investigate.</p>
          </div>
          <div class="step hover-rise">
            <div class="step-icon-wrapper">
              <svg class="step-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                <line x1="4" y1="9" x2="20" y2="9" />
                <line x1="4" y1="15" x2="20" y2="15" />
                <circle cx="8" cy="9" r="2" />
                <circle cx="16" cy="15" r="2" />
              </svg>
              <div class="step-number">2</div>
            </div>
            <h3>Set Your Weights</h3>
            <p>Tell us what matters to you — whether it's transit connectivity, parks, or newer builds. We'll score each area.</p>
          </div>
          <div class="step hover-rise">
            <div class="step-icon-wrapper">
              <svg class="step-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
                <polyline points="14 2 14 8 20 8" />
                <line x1="16" y1="13" x2="8" y2="13" />
                <line x1="16" y1="17" x2="8" y2="17" />
                <polyline points="10 9 9 9 8 9" />
              </svg>
              <div class="step-number">3</div>
            </div>
            <h3>Review Trade-offs</h3>
            <p>Compare side-by-side data and read our advanced, AI-generated profiles and trade-offs with zero sponsored placements.</p>
          </div>
        </div>
      </section>

      <!-- Live Quick Fit Finder -->
      <section id="fit-finder" class="fit-finder-section">
        <div class="container">
          <div class="section-header">
            <span class="section-tag">Interactive Matcher</span>
            <h2 class="section-heading">Find Your Perfect YEG Fit</h2>
            <p class="section-subheading">Adjust the sliders below to see which of our spotlighted neighbourhoods aligns best with your life.</p>
          </div>

          <div class="fit-grid">
            <!-- Left: Sliders -->
            <div class="fit-sliders glass-card">
              <h3 class="fit-card-title">⚙️ Adjust Priorities</h3>
              
              <div class="slider-group">
                <div class="slider-header">
                  <span class="slider-label">🌲 Parks & Playgrounds</span>
                  <span class="slider-val">{{ parksWeight() }}</span>
                </div>
                <input
                  type="range"
                  min="0"
                  max="5"
                  step="1"
                  [ngModel]="parksWeight()"
                  (ngModelChange)="parksWeight.set($event)"
                  class="range-slider"
                  aria-label="Parks priority"
                />
                <span class="slider-desc">More parks, play areas, and access to green spaces</span>
              </div>

              <div class="slider-group">
                <div class="slider-header">
                  <span class="slider-label">🚌 Transit Access</span>
                  <span class="slider-val">{{ transitWeight() }}</span>
                </div>
                <input
                  type="range"
                  min="0"
                  max="5"
                  step="1"
                  [ngModel]="transitWeight()"
                  (ngModelChange)="transitWeight.set($event)"
                  class="range-slider"
                  aria-label="Transit priority"
                />
                <span class="slider-desc">Higher density of ETS bus stops and LRT access</span>
              </div>

              <div class="slider-group">
                <div class="slider-header">
                  <span class="slider-label">🏠 Newer Housing</span>
                  <span class="slider-val">{{ housingWeight() }}</span>
                </div>
                <input
                  type="range"
                  min="0"
                  max="5"
                  step="1"
                  [ngModel]="housingWeight()"
                  (ngModelChange)="housingWeight.set($event)"
                  class="range-slider"
                  aria-label="Newer housing priority"
                />
                <span class="slider-desc">Greater proportion of recently constructed properties</span>
              </div>

              <div class="slider-group">
                <div class="slider-header">
                  <span class="slider-label">💰 Affordability</span>
                  <span class="slider-val">{{ affordabilityWeight() }}</span>
                </div>
                <input
                  type="range"
                  min="0"
                  max="5"
                  step="1"
                  [ngModel]="affordabilityWeight()"
                  (ngModelChange)="affordabilityWeight.set($event)"
                  class="range-slider"
                  aria-label="Affordability priority"
                />
                <span class="slider-desc">Lower median assessed property values</span>
              </div>

              <div class="slider-group">
                <div class="slider-header">
                  <span class="slider-label">🤫 Construction Quietness</span>
                  <span class="slider-val">{{ quietWeight() }}</span>
                </div>
                <input
                  type="range"
                  min="0"
                  max="5"
                  step="1"
                  [ngModel]="quietWeight()"
                  (ngModelChange)="quietWeight.set($event)"
                  class="range-slider"
                  aria-label="Quietness priority"
                />
                <span class="slider-desc">Fewer active road closures and traffic disruptions</span>
              </div>
            </div>

            <!-- Right: Ranked Results -->
            <div class="fit-results glass-card">
              @if (hasActiveWeights()) {
                <div class="ranked-header">
                  <h3>🎯 Matching Results</h3>
                  <span>Ordered by personal score</span>
                </div>
                <div class="ranked-list">
                  @for (res of rankedFitResults(); track res.slug; let idx = $index) {
                    <div class="ranked-item animate-slide-up" [style.animation-delay.ms]="idx * 50">
                      <div class="rank-badge" [class.rank-first]="idx === 0">#{{ idx + 1 }}</div>
                      
                      <div class="ranked-details">
                        <div class="ranked-title-row">
                          <span class="ranked-name">{{ res.name }}</span>
                          <span class="ranked-score" [style.color]="getScoreColor(res.score)">{{ res.score }}% Match</span>
                        </div>
                        
                        <div class="progress-bar-container">
                          <div class="progress-bar-fill" [style.width.%]="res.score" [style.background]="getScoreColor(res.score)"></div>
                        </div>

                        <p class="ranked-explanation">{{ res.explanation }}</p>
                        
                        <div class="ranked-actions">
                          <a [routerLink]="['/neighbourhood', res.slug]" class="btn btn-ghost btn-sm">
                            View Report
                          </a>
                          <a [routerLink]="['/compare']" [queryParams]="{a: res.slug}" class="btn btn-secondary btn-sm">
                            Add to Compare
                          </a>
                        </div>
                      </div>
                    </div>
                  }
                </div>
              } @else {
                <div class="empty-fit">
                  <span class="empty-icon">🎛️</span>
                  <h3>Calculate Your Fit</h3>
                  <p>Move the sliders on the left to prioritize what you care about. We'll score and rank the neighbourhoods instantly!</p>
                </div>
              }
            </div>
          </div>
        </div>
      </section>

      <!-- Neighbourhood Spotlight -->
      <section id="spotlight" class="spotlight-section container">
        <div class="section-header">
          <span class="section-tag">Spotlight</span>
          <h2 class="section-heading">Neighbourhood Showcase</h2>
          <p class="section-subheading">Select a community below to preview its core stats, strengths, and local tradeoffs.</p>
        </div>

        <!-- Tabs -->
        <div class="tab-list-wrapper">
          <div class="tab-list glass-card">
            @for (item of overviews; track item.neighbourhood.slug) {
              <button
                class="tab-btn"
                [class.active]="selectedSpotlightSlug() === item.neighbourhood.slug"
                (click)="selectedSpotlightSlug.set(item.neighbourhood.slug)"
              >
                {{ getNeighbourhoodEmoji(item.neighbourhood.slug) }} {{ item.neighbourhood.name }}
              </button>
            }
          </div>
        </div>

        <!-- Spotlight Card -->
        @if (selectedOverview(); as ov) {
          <div class="spotlight-display glass-card animate-fade-in">
            <div class="spotlight-header">
              <div>
                <div class="ai-badge-row">
                  <h3 class="spotlight-title">{{ ov.neighbourhood.name }}</h3>
                  <span class="ai-badge">🤖 AI Analysis</span>
                </div>
                <span class="spotlight-ward">Ward {{ ov.neighbourhood.ward }} · {{ ov.neighbourhood.neighbourhoodType }}</span>
              </div>
              <div class="spotlight-nav-actions">
                <a [routerLink]="['/neighbourhood', ov.neighbourhood.slug]" class="btn btn-primary">
                  See Full Report
                </a>
              </div>
            </div>

            <p class="spotlight-desc">{{ ov.neighbourhood.description }}</p>

            <div class="spotlight-grid">
              <!-- Column 1: Percentile Gauges -->
              <div class="spotlight-metrics-panel">
                <h4 class="column-title">📈 How it Ranks in Edmonton</h4>
                <div class="metric-progress-list">
                  
                  <div class="metric-progress-item">
                    <div class="metric-label-row">
                      <span class="metric-name">💰 Affordability</span>
                      <span class="metric-val">
                        {{ formatCurrency(ov.housing.medianAssessedValue) }} 
                        <span class="metric-sub">({{ ( (1 - ov.percentiles['medianAssessedValue']) * 100).toFixed(0) }}% cheaper)</span>
                      </span>
                    </div>
                    <div class="metric-bar">
                      <div class="metric-bar-fill val-affordability" [style.width.%]="(1 - ov.percentiles['medianAssessedValue']) * 100"></div>
                    </div>
                  </div>

                  <div class="metric-progress-item">
                    <div class="metric-label-row">
                      <span class="metric-name">🌲 Parks & Playgrounds</span>
                      <span class="metric-val">
                        {{ ov.amenities.parks }} Parks · {{ ov.amenities.playgrounds }} Playgrounds 
                        <span class="metric-sub">(Top {{ (ov.percentiles['playgrounds'] * 100).toFixed(0) }}%)</span>
                      </span>
                    </div>
                    <div class="metric-bar">
                      <div class="metric-bar-fill val-parks" [style.width.%]="ov.percentiles['playgrounds'] * 100"></div>
                    </div>
                  </div>

                  <div class="metric-progress-item">
                    <div class="metric-label-row">
                      <span class="metric-name">🚌 Transit Density</span>
                      <span class="metric-val">
                        {{ ov.amenities.transitStopsPerSqKm.toFixed(1) }} stops/km² 
                        <span class="metric-sub">(Top {{ (ov.percentiles['transitStopsPerSqKm'] * 100).toFixed(0) }}%)</span>
                      </span>
                    </div>
                    <div class="metric-bar">
                      <div class="metric-bar-fill val-transit" [style.width.%]="ov.percentiles['transitStopsPerSqKm'] * 100"></div>
                    </div>
                  </div>

                  <div class="metric-progress-item">
                    <div class="metric-label-row">
                      <span class="metric-name">🤫 Disruption Quietness</span>
                      <span class="metric-val">
                        {{ ov.disruptions.length }} Active closure(s)
                        <span class="metric-sub">({{ ((1 - ov.percentiles['activeDisruptions']) * 100).toFixed(0) }}% quieter)</span>
                      </span>
                    </div>
                    <div class="metric-bar">
                      <div class="metric-bar-fill val-disruptions" [style.width.%]="(1 - ov.percentiles['activeDisruptions']) * 100"></div>
                    </div>
                  </div>

                  <div class="metric-progress-item">
                    <div class="metric-label-row">
                      <span class="metric-name">🏠 Newer Housing</span>
                      <span class="metric-val">
                        Median built {{ ov.housing.medianYearBuilt || 'N/A' }} 
                        <span class="metric-sub">({{ (ov.percentiles['medianYearBuilt'] * 100).toFixed(0) }}% newer)</span>
                      </span>
                    </div>
                    <div class="metric-bar">
                      <div class="metric-bar-fill val-year" [style.width.%]="ov.percentiles['medianYearBuilt'] * 100"></div>
                    </div>
                  </div>

                </div>
              </div>

              <!-- Column 2: Strengths & Trade-offs -->
              <div class="spotlight-details-panel">
                <div class="details-section">
                  <h4 class="details-section-title text-emerald">✅ AI-Generated Strengths</h4>
                  <ul class="details-list">
                    @for (str of ov.summary.strengths; track str) {
                      <li class="details-item">
                        <span class="bullet-icon check-bullet">✓</span>
                        <span>{{ str }}</span>
                      </li>
                    }
                  </ul>
                </div>

                <div class="details-section">
                  <h4 class="details-section-title text-coral">⚠️ AI-Generated Trade-offs</h4>
                  <ul class="details-list">
                    @for (trd of ov.summary.tradeoffs; track trd) {
                      <li class="details-item">
                        <span class="bullet-icon warn-bullet">!</span>
                        <span>{{ trd }}</span>
                      </li>
                    }
                  </ul>
                </div>
              </div>
            </div>
            <p class="spotlight-ai-footer">🤖 Note: Key strengths and tradeoffs are compiled by our AI model based on municipal datasets.</p>
          </div>
        }
      </section>

      <!-- Featured Comparisons -->
      <section class="featured container">
        <div class="section-header">
          <span class="section-tag">Explore Comparisons</span>
          <h2 class="section-heading">Popular Comparisons</h2>
          <p class="section-subheading">See how different Edmonton communities stack up side-by-side on parks, transit, and housing.</p>
        </div>
        <div class="comparison-grid">
          @for (pair of featuredComparisons; track pair.slug1) {
            <a
              [routerLink]="['/compare']"
              [queryParams]="{a: pair.slug1, b: pair.slug2}"
              class="comparison-card glass-card hover-glow"
            >
              <div class="comparison-content">
                <span class="comparison-label">{{ pair.label }}</span>
                <span class="comparison-hint">Compare transit, parks, & assessments</span>
              </div>
              <span class="comparison-arrow">→</span>
            </a>
          }
        </div>
      </section>

      <!-- Trust -->
      <section class="trust container">
        <div class="trust-box glass-card">
          <div class="trust-logo">
            <svg width="40" height="40" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
              <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
            </svg>
          </div>
          <h2 class="trust-heading">Built from City of Edmonton Open Data</h2>
          <p class="trust-subtitle">Our platform runs on raw, verified public records directly from the city's open data catalog.</p>
          <div class="trust-grid">
            <div class="trust-item">
              <div class="trust-item-icon">📋</div>
              <div>
                <h4>Transparent Tracking</h4>
                <p>Every single number displays its source API dataset ID and the date it was last refreshed.</p>
              </div>
            </div>
            <div class="trust-item">
              <div class="trust-item-icon">⚖️</div>
              <div>
                <h4>Unbiased Rankings</h4>
                <p>Zero sponsored listings or paid placements. We calculate scores mathematically based only on your weights.</p>
              </div>
            </div>
            <div class="trust-item">
              <div class="trust-item-icon">🔍</div>
              <div>
                <h4>Clear Calculations</h4>
                <p>No hidden ranking magic. Access our transparent methodology breakdown anytime to verify how scores are computed.</p>
              </div>
            </div>
          </div>
        </div>
      </section>

      <!-- CTA -->
      <section class="cta container">
        <div class="cta-inner glass-card">
          <h2 class="cta-heading">Ready to find your next home?</h2>
          <p class="cta-desc">Launch our full map explorer to browse all neighbourhoods or start comparing side-by-side.</p>
          <div class="cta-buttons">
            <a routerLink="/explore" class="btn btn-primary btn-lg hover-rise">Explore the Map</a>
            <a routerLink="/compare" class="btn btn-secondary btn-lg hover-rise">Compare Areas</a>
          </div>
        </div>
      </section>
    </main>
  `,
  styles: [`
    .landing {
      overflow-x: hidden;
      background: linear-gradient(180deg, rgba(247, 248, 244, 0.5) 0%, var(--color-bg) 100%);
      padding-bottom: var(--space-16);
    }

    //—— Hero
    .hero {
      position: relative;
      min-height: 500px;
      display: flex;
      align-items: center;
      overflow: hidden;
      padding-top: var(--space-10);
      padding-bottom: var(--space-10);
    }
    .hero-bg {
      position: absolute;
      inset: 0;
      z-index: 0;
    }
    .hero-map-shape {
      position: absolute;
      inset: -50px;
      background:
        radial-gradient(ellipse 80% 60% at 75% 50%, var(--river-100) 0%, transparent 70%),
        radial-gradient(ellipse 40% 50% at 25% 70%, var(--prairie-100) 0%, transparent 60%),
        radial-gradient(ellipse 30% 40% at 60% 30%, var(--spruce-200) 0%, transparent 60%);
      background-size: 200% 200%;
      opacity: 0.8;
      animation: fluidGradient 15s ease-in-out infinite alternate;
    }
    .hero-gradient {
      position: absolute;
      inset: 0;
      background: linear-gradient(135deg, var(--snow-50) 10%, rgba(247, 248, 244, 0.3) 50%, var(--snow-50) 90%);
    }
    .hero-content {
      position: relative;
      z-index: 1;
      display: grid;
      grid-template-columns: 1.2fr 0.8fr;
      gap: var(--space-12);
      align-items: center;
      width: 100%;
    }
    .hero-text-block {
      max-width: 620px;
    }
    .hero-heading {
      font-size: clamp(2.5rem, 5.5vw, 3.8rem);
      line-height: 1.1;
      letter-spacing: -0.03em;
      margin-bottom: var(--space-6);
      color: var(--ink-950);
      font-weight: var(--weight-bold);
    }
    .hero-subtitle {
      font-size: var(--text-lg);
      color: var(--stone-700);
      line-height: var(--leading-relaxed);
      margin-bottom: var(--space-10);
    }
    .hero-actions {
      display: flex;
      gap: var(--space-4);
      flex-wrap: wrap;
    }

    //—— Hero Search Card
    .hero-search-card {
      padding: var(--space-6) var(--space-8);
      border-radius: var(--radius-xl);
      border: 1px solid rgba(255, 255, 255, 0.4);
      background: rgba(255, 255, 255, 0.7);
      box-shadow: var(--shadow-xl);
    }
    .search-card-title {
      font-size: var(--text-lg);
      color: var(--ink-950);
      margin-bottom: var(--space-1);
    }
    .search-card-desc {
      font-size: var(--text-xs);
      color: var(--stone-700);
      margin-bottom: var(--space-4);
    }
    .search-container {
      position: relative;
    }
    .search-input-wrapper {
      position: relative;
      display: flex;
      align-items: center;
    }
    .search-input {
      width: 100%;
      padding: var(--space-3) var(--space-8) var(--space-3) var(--space-4);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
      font-family: var(--font-body);
      font-size: var(--text-sm);
      background: var(--white);
      transition: all var(--duration-fast) var(--ease-out);
      box-sizing: border-box;
      &:focus {
        border-color: var(--color-primary);
        box-shadow: 0 0 0 3px var(--color-primary-light);
      }
    }
    .clear-btn {
      position: absolute;
      right: var(--space-3);
      background: none;
      border: none;
      color: var(--stone-500);
      font-size: 1.25rem;
      cursor: pointer;
      line-height: 1;
      padding: 0;
      &:hover {
        color: var(--ink-950);
      }
    }
    .suggestions-dropdown {
      position: absolute;
      top: 100%;
      left: 0;
      right: 0;
      margin-top: var(--space-2);
      z-index: 50;
      border-radius: var(--radius-md);
      overflow: hidden;
      background: rgba(255, 255, 255, 0.95);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-lg);
      padding: var(--space-1) 0;
    }
    .suggestion-item {
      width: 100%;
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: var(--space-3) var(--space-4);
      background: transparent;
      border: none;
      text-align: left;
      cursor: pointer;
      transition: background var(--duration-fast);
      &:hover {
        background: var(--stone-100);
      }
    }
    .suggestion-info {
      display: flex;
      flex-direction: column;
    }
    .suggestion-name {
      font-size: var(--text-sm);
      font-weight: var(--weight-semibold);
      color: var(--ink-950);
    }
    .suggestion-ward {
      font-size: var(--text-xs);
      color: var(--stone-500);
    }
    .suggestion-arrow {
      color: var(--color-primary);
      font-weight: var(--weight-bold);
    }
    .map-search-option {
      background: var(--snow-50);
      border-top: 1px dashed var(--color-border);
      &:hover {
        background: var(--color-primary-light);
        .suggestion-name {
          color: var(--color-primary-hover);
        }
      }
      .suggestion-name {
        color: var(--color-primary);
        font-weight: var(--weight-bold);
      }
      .suggestion-ward {
        color: var(--stone-500);
      }
    }

    //—— Section Headers
    .section-header {
      text-align: center;
      max-width: 650px;
      margin: 0 auto var(--space-12);
    }
    .section-tag {
      display: inline-block;
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      color: var(--color-primary);
      text-transform: uppercase;
      letter-spacing: 0.1em;
      margin-bottom: var(--space-2);
      padding: var(--space-1) var(--space-3);
      background: var(--color-primary-light);
      border-radius: var(--radius-full);
    }
    .section-heading {
      font-size: var(--text-3xl);
      color: var(--ink-950);
      margin-bottom: var(--space-3);
      font-weight: var(--weight-bold);
      letter-spacing: -0.02em;
    }
    .section-subheading {
      font-size: var(--text-base);
      color: var(--stone-700);
    }

    //—— How it works
    .how {
      padding: var(--space-12) var(--container-padding);
    }
    .steps {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-8);
    }
    .step {
      text-align: center;
      padding: var(--space-10) var(--space-6);
      background: var(--color-bg-surface);
      border-radius: var(--radius-xl);
      border: 1px solid var(--color-border);
      display: flex;
      flex-direction: column;
      align-items: center;
    }
    .step-icon-wrapper {
      position: relative;
      margin-bottom: var(--space-6);
      color: var(--color-primary);
      background: var(--color-primary-light);
      width: 72px;
      height: 72px;
      border-radius: var(--radius-full);
      display: flex;
      align-items: center;
      justify-content: center;
    }
    .step-icon {
      width: 32px;
      height: 32px;
    }
    .step-number {
      position: absolute;
      bottom: -4px;
      right: -4px;
      width: 24px;
      height: 24px;
      border-radius: var(--radius-full);
      background: var(--ink-900);
      color: var(--white);
      font-size: var(--text-xs);
      font-weight: var(--weight-bold);
      display: flex;
      align-items: center;
      justify-content: center;
      border: 2px solid var(--white);
    }
    .step h3 {
      font-size: var(--text-xl);
      margin-bottom: var(--space-3);
      color: var(--ink-950);
      font-weight: var(--weight-semibold);
    }
    .step p {
      font-size: var(--text-sm);
      color: var(--stone-700);
      line-height: var(--leading-relaxed);
    }

    //—— Interactive Matcher Section
    .fit-finder-section {
      background: var(--ink-950);
      color: var(--white);
      padding: var(--space-16) var(--container-padding);
      .section-heading {
        color: var(--white);
      }
      .section-subheading {
        color: var(--stone-200);
      }
      .section-tag {
        background: rgba(26, 158, 170, 0.2);
        color: var(--river-300);
      }
    }
    .fit-grid {
      display: grid;
      grid-template-columns: 0.95fr 1.05fr;
      gap: var(--space-10);
      align-items: stretch;
    }
    .fit-sliders {
      background: rgba(26, 35, 42, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.1);
      padding: var(--space-8);
      border-radius: var(--radius-xl);
      display: flex;
      flex-direction: column;
      height: 100%;
      box-sizing: border-box;
    }
    .fit-card-title {
      font-size: var(--text-xl);
      margin-bottom: var(--space-6);
      font-weight: var(--weight-semibold);
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
      padding-bottom: var(--space-3);
    }
    .slider-group {
      margin-bottom: var(--space-6);
      display: flex;
      flex-direction: column;
      &:last-child {
        margin-bottom: 0;
      }
    }
    .slider-header {
      display: flex;
      justify-content: space-between;
      font-weight: var(--weight-semibold);
      font-size: var(--text-sm);
      margin-bottom: var(--space-2);
    }
    .slider-val {
      font-family: var(--font-mono);
      color: var(--river-300);
    }
    .slider-desc {
      font-size: var(--text-xs);
      color: var(--stone-200);
      margin-top: var(--space-1);
    }
    .range-slider {
      -webkit-appearance: none;
      width: 100%;
      height: 6px;
      border-radius: var(--radius-full);
      background: rgba(255, 255, 255, 0.15);
      outline: none;
      &::-webkit-slider-thumb {
        -webkit-appearance: none;
        appearance: none;
        width: 18px;
        height: 18px;
        border-radius: 50%;
        background: var(--color-primary);
        cursor: pointer;
        border: 2px solid var(--white);
        transition: transform 0.1s ease;
        &:hover {
          transform: scale(1.2);
        }
      }
      &::-moz-range-thumb {
        width: 18px;
        height: 18px;
        border-radius: 50%;
        background: var(--color-primary);
        cursor: pointer;
        border: 2px solid var(--white);
        transition: transform 0.1s ease;
        &:hover {
          transform: scale(1.2);
        }
      }
    }

    .fit-results {
      background: rgba(26, 35, 42, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.1);
      padding: var(--space-8);
      border-radius: var(--radius-xl);
      box-sizing: border-box;
      height: 100%;
      display: flex;
      flex-direction: column;
    }
    .ranked-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: var(--space-6);
      h3 {
        font-size: var(--text-xl);
        font-weight: var(--weight-semibold);
      }
      span {
        font-size: var(--text-xs);
        color: var(--stone-200);
      }
    }
    .ranked-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      flex-grow: 1;
      max-height: 480px;
      overflow-y: auto;
      padding-right: var(--space-2);
      
      &::-webkit-scrollbar {
        width: 6px;
      }
      &::-webkit-scrollbar-track {
        background: rgba(255, 255, 255, 0.05);
        border-radius: var(--radius-full);
      }
      &::-webkit-scrollbar-thumb {
        background: rgba(255, 255, 255, 0.2);
        border-radius: var(--radius-full);
        &:hover {
          background: rgba(255, 255, 255, 0.3);
        }
      }
    }
    .ranked-item {
      display: flex;
      gap: var(--space-4);
      background: rgba(255, 255, 255, 0.05);
      border: 1px solid rgba(255, 255, 255, 0.08);
      padding: var(--space-5);
      border-radius: var(--radius-lg);
      transition: all var(--duration-normal) var(--ease-out);
      &:hover {
        background: rgba(255, 255, 255, 0.08);
        border-color: rgba(255, 255, 255, 0.15);
        transform: translateX(4px);
      }
    }
    .rank-badge {
      width: 36px;
      height: 36px;
      border-radius: var(--radius-md);
      background: rgba(255, 255, 255, 0.1);
      display: flex;
      align-items: center;
      justify-content: center;
      font-weight: var(--weight-bold);
      font-size: var(--text-sm);
      color: var(--stone-100);
      flex-shrink: 0;
      &.rank-first {
        background: var(--prairie-500);
        color: var(--ink-950);
        box-shadow: 0 4px 12px rgba(229, 169, 61, 0.3);
      }
    }
    .ranked-details {
      flex: 1;
    }
    .ranked-title-row {
      display: flex;
      justify-content: space-between;
      align-items: baseline;
      margin-bottom: var(--space-2);
    }
    .ranked-name {
      font-size: var(--text-lg);
      font-weight: var(--weight-semibold);
      color: var(--white);
    }
    .ranked-score {
      font-family: var(--font-mono);
      font-weight: var(--weight-bold);
      font-size: var(--text-sm);
    }
    .progress-bar-container {
      height: 6px;
      background: rgba(255, 255, 255, 0.1);
      border-radius: var(--radius-full);
      overflow: hidden;
      margin-bottom: var(--space-3);
    }
    .progress-bar-fill {
      height: 100%;
      border-radius: var(--radius-full);
      transition: width var(--duration-normal) var(--ease-out);
    }
    .ranked-explanation {
      font-size: var(--text-xs);
      color: var(--stone-200);
      margin-bottom: var(--space-4);
    }
    .ranked-actions {
      display: flex;
      gap: var(--space-3);
      .btn {
        padding: var(--space-1-5) var(--space-3);
        font-size: var(--text-xs);
        border-radius: var(--radius-md);
      }
      .btn-ghost {
        color: var(--white);
        &:hover {
          background: rgba(255, 255, 255, 0.1);
        }
      }
      .btn-secondary {
        background: rgba(255, 255, 255, 0.08);
        border: 1px solid rgba(255, 255, 255, 0.2);
        color: var(--white);
        &:hover {
          background: var(--white);
          color: var(--ink-950);
          border-color: var(--white);
        }
      }
    }

    .empty-fit {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      text-align: center;
      flex-grow: 1;
      padding: var(--space-8);
    }
    .empty-icon {
      font-size: 3rem;
      margin-bottom: var(--space-4);
      opacity: 0.6;
    }
    .empty-fit h3 {
      font-size: var(--text-lg);
      margin-bottom: var(--space-2);
      color: var(--white);
    }
    .empty-fit p {
      font-size: var(--text-sm);
      color: var(--stone-200);
      max-width: 320px;
    }

    .spotlight-section {
      padding: var(--space-12) var(--container-padding);
    }
    .tab-list-wrapper {
      max-width: 800px;
      margin: 0 auto var(--space-8);
    }
    .tab-list {
      display: flex;
      gap: var(--space-2);
      padding: var(--space-2);
      border-radius: var(--radius-full);
      background: rgba(255, 255, 255, 0.8);
      border: 1px solid var(--color-border);
      overflow-x: auto;
      &::-webkit-scrollbar {
        display: none; // hide scrollbar for clean tab look
      }
      scrollbar-width: none;
    }
    .tab-btn {
      flex: 1;
      padding: var(--space-3) var(--space-5);
      border: none;
      border-radius: var(--radius-full);
      background: transparent;
      font-family: var(--font-body);
      font-weight: var(--weight-medium);
      font-size: var(--text-sm);
      color: var(--stone-700);
      cursor: pointer;
      transition: all var(--duration-fast) var(--ease-out);
      white-space: nowrap;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: var(--space-2);
      &:hover {
        background: rgba(255, 255, 255, 0.6);
        color: var(--ink-950);
      }
      &.active {
        background: var(--color-primary);
        color: var(--white);
        box-shadow: 0 4px 10px rgba(26, 158, 170, 0.2);
        font-weight: var(--weight-semibold);
      }
    }

    .spotlight-display {
      background: var(--white);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      padding: var(--space-10);
      box-shadow: var(--shadow-lg);
    }
    .spotlight-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      border-bottom: 1px solid var(--color-border);
      padding-bottom: var(--space-6);
      margin-bottom: var(--space-6);
      flex-wrap: wrap;
      gap: var(--space-4);
    }
    .spotlight-title {
      font-size: var(--text-3xl);
      color: var(--ink-950);
      margin-bottom: 0;
    }
    .ai-badge-row {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      margin-bottom: var(--space-1);
    }
    .ai-badge {
      font-size: 10px;
      font-weight: var(--weight-bold);
      background: rgba(26, 158, 170, 0.1);
      color: var(--color-primary-hover);
      padding: 2px var(--space-2-5);
      border-radius: var(--radius-full);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      border: 1px solid rgba(26, 158, 170, 0.2);
    }
    .spotlight-ai-footer {
      font-size: 11px;
      color: var(--stone-500);
      margin-top: var(--space-6);
      padding-top: var(--space-4);
      border-top: 1px solid var(--color-border);
      font-style: italic;
    }
    .spotlight-ward {
      font-size: var(--text-sm);
      color: var(--stone-500);
      font-weight: var(--weight-medium);
    }
    .spotlight-desc {
      font-size: var(--text-base);
      color: var(--stone-700);
      line-height: var(--leading-relaxed);
      margin-bottom: var(--space-8);
      max-width: 800px;
    }
    .spotlight-grid {
      display: grid;
      grid-template-columns: 1.15fr 0.85fr;
      gap: var(--space-10);
      align-items: flex-start;
    }
    .column-title {
      font-size: var(--text-base);
      color: var(--ink-950);
      margin-bottom: var(--space-6);
      font-weight: var(--weight-bold);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }
    .metric-progress-list {
      display: flex;
      flex-direction: column;
      gap: var(--space-5);
    }
    .metric-progress-item {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }
    .metric-label-row {
      display: flex;
      justify-content: space-between;
      font-size: var(--text-sm);
      align-items: baseline;
    }
    .metric-name {
      font-weight: var(--weight-semibold);
      color: var(--ink-950);
    }
    .metric-val {
      font-family: var(--font-mono);
      font-weight: var(--weight-bold);
      color: var(--color-primary);
    }
    .metric-sub {
      font-size: var(--text-xs);
      color: var(--stone-500);
      font-weight: var(--weight-normal);
      font-family: var(--font-body);
      margin-left: var(--space-1);
    }
    .metric-bar {
      height: 8px;
      background: var(--stone-100);
      border-radius: var(--radius-full);
      overflow: hidden;
    }
    .metric-bar-fill {
      height: 100%;
      border-radius: var(--radius-full);
      transition: width var(--duration-slow) var(--ease-out);
      
      &.val-affordability { background: var(--prairie-500); }
      &.val-parks { background: var(--spruce-600); }
      &.val-transit { background: var(--river-500); }
      &.val-disruptions { background: var(--coral-500); }
      &.val-year { background: var(--sky-300); }
    }

    .spotlight-details-panel {
      display: flex;
      flex-direction: column;
      gap: var(--space-8);
    }
    .details-section {
      background: var(--snow-50);
      border-radius: var(--radius-lg);
      padding: var(--space-6);
      border: 1px solid var(--color-border);
    }
    .details-section-title {
      font-size: var(--text-sm);
      font-weight: var(--weight-bold);
      margin-bottom: var(--space-4);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }
    .text-emerald { color: var(--spruce-600); }
    .text-coral { color: var(--coral-500); }
    
    .details-list {
      list-style: none;
      padding: 0;
      margin: 0;
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
    }
    .details-item {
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

    //—— Featured comparisons
    .featured {
      padding: var(--space-12) var(--container-padding);
    }
    .comparison-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-6);
      max-width: 1000px;
      margin: 0 auto;
    }
    .comparison-card {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: var(--space-6) var(--space-8);
      background: rgba(255, 255, 255, 0.75);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-xl);
      text-decoration: none;
      color: var(--color-text);
      box-shadow: var(--shadow-sm);
      &:hover {
        border-color: var(--color-primary);
        background: var(--white);
        text-decoration: none;
        .comparison-arrow {
          transform: translateX(6px);
        }
      }
    }
    .comparison-content {
      display: flex;
      flex-direction: column;
      gap: var(--space-1);
    }
    .comparison-label {
      font-weight: var(--weight-bold);
      font-size: var(--text-base);
      color: var(--ink-950);
    }
    .comparison-hint {
      font-size: var(--text-xs);
      color: var(--stone-500);
    }
    .comparison-arrow {
      color: var(--color-primary);
      font-size: var(--text-2xl);
      transition: transform var(--duration-normal) var(--ease-out);
      font-weight: var(--weight-bold);
    }

    //—— Trust
    .trust {
      padding: var(--space-12) var(--container-padding);
    }
    .trust-box {
      border-radius: var(--radius-xl);
      padding: var(--space-12) var(--space-10);
      text-align: center;
      background: var(--white);
      border: 1px solid var(--color-border);
      box-shadow: var(--shadow-md);
    }
    .trust-logo {
      color: var(--color-primary);
      margin-bottom: var(--space-4);
      display: inline-flex;
      background: var(--color-primary-light);
      padding: var(--space-3);
      border-radius: var(--radius-lg);
    }
    .trust-heading {
      margin-bottom: var(--space-2);
      font-size: var(--text-3xl);
      color: var(--ink-950);
      font-weight: var(--weight-bold);
    }
    .trust-subtitle {
      font-size: var(--text-base);
      color: var(--stone-500);
      max-width: 550px;
      margin: 0 auto var(--space-12);
    }
    .trust-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-8);
      text-align: left;
    }
    .trust-item {
      display: flex;
      gap: var(--space-4);
      h4 {
        font-size: var(--text-base);
        color: var(--ink-950);
        margin-bottom: var(--space-2);
        font-weight: var(--weight-semibold);
      }
      p {
        font-size: var(--text-sm);
        color: var(--stone-700);
        line-height: var(--leading-relaxed);
      }
    }
    .trust-item-icon {
      font-size: 1.75rem;
      background: var(--snow-50);
      width: 48px;
      height: 48px;
      display: flex;
      align-items: center;
      justify-content: center;
      border-radius: var(--radius-md);
      flex-shrink: 0;
      border: 1px solid var(--color-border);
    }

    //—— CTA
    .cta {
      padding: var(--space-10) var(--container-padding) var(--space-12);
    }
    .cta-inner {
      background: linear-gradient(135deg, var(--ink-900) 0%, var(--ink-950) 100%);
      color: var(--white);
      border-radius: var(--radius-xl);
      padding: var(--space-10) var(--space-8);
      text-align: center;
      border: 1px solid rgba(255, 255, 255, 0.08);
      box-shadow: var(--shadow-xl);
    }
    .cta-heading {
      margin-bottom: var(--space-4);
      font-size: var(--text-4xl);
      font-weight: var(--weight-bold);
    }
    .cta-desc {
      font-size: var(--text-base);
      color: var(--stone-200);
      max-width: 500px;
      margin: 0 auto var(--space-8);
    }
    .cta-buttons {
      display: flex;
      gap: var(--space-4);
      justify-content: center;
      flex-wrap: wrap;
      .btn-secondary {
        background: transparent;
        color: var(--white);
        border: 1px solid rgba(255, 255, 255, 0.3);
        &:hover {
          background: var(--white);
          color: var(--ink-950);
          border-color: var(--white);
        }
      }
    }

    //—— Custom animations
    @keyframes fluidGradient {
      0% { background-position: 0% 50%; }
      50% { background-position: 100% 50%; }
      100% { background-position: 0% 50%; }
    }

    //—— Responsive
    @media (max-width: 992px) {
      .hero-content {
        grid-template-columns: 1fr;
        gap: var(--space-8);
      }
      .fit-grid {
        grid-template-columns: 1fr;
      }
      .spotlight-grid {
        grid-template-columns: 1fr;
        gap: var(--space-8);
      }
      .comparison-grid {
        grid-template-columns: 1fr;
      }
      .trust-grid {
        grid-template-columns: 1fr;
        gap: var(--space-6);
      }
    }

    @media (max-width: 768px) {
      .hero {
        min-height: auto;
        padding-top: var(--space-8);
        padding-bottom: var(--space-12);
      }
      .steps {
        grid-template-columns: 1fr;
        gap: var(--space-6);
      }
      .spotlight-display {
        padding: var(--space-6);
      }
      .spotlight-header {
        flex-direction: column;
        align-items: flex-start;
        gap: var(--space-4);
        .btn {
          width: 100%;
        }
      }
      .spotlight-nav-actions {
        width: 100%;
      }
    }
  `]
})
export class LandingPageComponent {
  private router = inject(Router);

  // Static comparisons
  featuredComparisons = getFeaturedComparisons();

  // Load all seeded overviews for interactive widgets
  overviews: NeighbourhoodOverview[] = getAllNeighbourhoodOverviews();

  // Autocomplete Search State
  searchQuery = signal('');
  showSuggestions = signal(false);

  // Spotlight State
  selectedSpotlightSlug = signal('summerside');

  // Sliders State (Quick Fit Finder)
  parksWeight = signal(0);
  transitWeight = signal(0);
  housingWeight = signal(0);
  affordabilityWeight = signal(0);
  quietWeight = signal(0);

  // Auto-close search suggestions with a minor delay so click resolves
  onSearchBlur(): void {
    setTimeout(() => {
      this.showSuggestions.set(false);
    }, 200);
  }

  onSearchChange(value: string): void {
    this.searchQuery.set(value);
    this.showSuggestions.set(true);
  }

  clearSearch(): void {
    this.searchQuery.set('');
    this.showSuggestions.set(false);
  }

  // Find matches for search suggestions
  filteredSuggestions = computed(() => {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return [];
    return this.overviews.filter(o =>
      o.neighbourhood.name.toLowerCase().includes(q) ||
      o.neighbourhood.ward.toLowerCase().includes(q)
    );
  });

  // Action: Click a search suggestion
  selectSuggestion(slug: string): void {
    const matched = this.overviews.find(o => o.neighbourhood.slug === slug);
    if (matched) {
      this.selectedSpotlightSlug.set(slug);
      this.searchQuery.set(matched.neighbourhood.name);
      this.showSuggestions.set(false);

      // Scroll smoothly to spotlight section
      const el = document.getElementById('spotlight');
      if (el) {
        el.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
    }
  }

  // Action: Search map directly with the query
  searchOnMap(): void {
    const query = this.searchQuery().trim();
    if (query) {
      this.router.navigate(['/explore'], { queryParams: { q: query } });
      this.showSuggestions.set(false);
    }
  }

  // Active Spotlight Object
  selectedOverview = computed(() => {
    const slug = this.selectedSpotlightSlug();
    return this.overviews.find(o => o.neighbourhood.slug === slug) ?? null;
  });

  // Helper for Spotlight Icons
  getNeighbourhoodEmoji(slug: string): string {
    const emojis: Record<string, string> = {
      summerside: '🌊',
      windermere: '🌳',
      garneau: '🎓',
      wihkwentowin: '🏙️',
      laurel: '🏡'
    };
    return emojis[slug] ?? '📍';
  }

  // Check if any sliders are adjusted
  hasActiveWeights = computed(() => {
    return (
      this.parksWeight() > 0 ||
      this.transitWeight() > 0 ||
      this.housingWeight() > 0 ||
      this.affordabilityWeight() > 0 ||
      this.quietWeight() > 0
    );
  });

  // Real-time matching logic ranked by score
  rankedFitResults = computed(() => {
    if (!this.hasActiveWeights()) return [];

    const results = this.overviews.map(ov => {
      const p = ov.percentiles;
      
      const weightsList = [
        { label: 'Parks & Playgrounds', weight: this.parksWeight(), val: ((p['parks'] ?? 0.5) + (p['playgrounds'] ?? 0.5)) / 2 },
        { label: 'Transit Access', weight: this.transitWeight(), val: p['transitStopsPerSqKm'] ?? 0.5 },
        { label: 'Newer Housing', weight: this.housingWeight(), val: p['medianYearBuilt'] ?? 0.5 },
        { label: 'Affordability', weight: this.affordabilityWeight(), val: 1 - (p['medianAssessedValue'] ?? 0.5) },
        { label: 'Quiet Streets', weight: this.quietWeight(), val: 1 - (p['activeDisruptions'] ?? 0.5) }
      ];

      let weightedSum = 0;
      let totalWeight = 0;

      for (const w of weightsList) {
        if (w.weight > 0) {
          weightedSum += w.val * w.weight;
          totalWeight += w.weight;
        }
      }

      const score = totalWeight > 0 ? Math.round((weightedSum / totalWeight) * 100) : 0;

      // Generate a smart, dynamic summary sentence
      const active = weightsList.filter(w => w.weight > 0).sort((a, b) => b.val - a.val);
      let explanation = '';
      if (active.length > 0) {
        const best = active[0];
        if (best.val >= 0.75) {
          explanation = `Top-tier fit: matches your preference for ${best.label.toLowerCase()} exceptionally well.`;
        } else if (best.val >= 0.5) {
          explanation = `Good fit: aligns with your priorities, especially for ${best.label.toLowerCase()}.`;
        } else {
          explanation = `Moderate fit: matches your selection for ${best.label.toLowerCase()} compared to city averages.`;
        }
      }

      return {
        slug: ov.neighbourhood.slug,
        name: ov.neighbourhood.name,
        score,
        explanation
      };
    });

    // Sort descending by score
    return results.sort((a, b) => b.score - a.score);
  });

  // Score colors for progress indicators
  getScoreColor(score: number): string {
    if (score >= 85) return 'var(--spruce-400)'; // Emerald
    if (score >= 70) return 'var(--color-primary)'; // Teal
    if (score >= 50) return 'var(--prairie-500)'; // Gold
    return 'var(--coral-500)'; // Coral
  }

  formatCurrency(value: number | undefined): string {
    return value ? '$' + value.toLocaleString() : '—';
  }
}
