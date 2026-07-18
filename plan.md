# PROJECT IMPLEMENTATION TASK

# YEG Neighbourhood Lens

Build a visually impressive, production-quality web application that helps people understand Edmonton neighbourhoods before renting, buying a home or moving.

This must be a real, useful public application—not a dashboard filled with random charts and not a generic portfolio demo.

---

# 1. PRODUCT VISION

## Product name

**YEG Neighbourhood Lens**

## Tagline

**Understand an Edmonton neighbourhood before you rent, buy or move.**

## Core problem

People researching Edmonton neighbourhoods currently need to check many separate sources:

- City open-data pages
- Transit information
- Maps
- Construction notices
- Property information
- Parks and recreation information
- School websites
- Community discussions

YEG Neighbourhood Lens should combine reliable public data into one clear, attractive and easy-to-understand experience.

## Primary users

- People moving to Edmonton
- Newcomers to Canada
- Homebuyers
- Renters
- Families comparing neighbourhoods
- Existing residents researching another area
- Real-estate professionals sharing neutral neighbourhood information

## Product promise

The application does not declare a neighbourhood universally “good” or “bad.”

It helps users understand:

- Nearby amenities
- Housing characteristics
- Property-assessment trends
- Development activity
- Current construction disruption
- Transit availability
- Parks and playground access
- Community service-request patterns
- How different neighbourhoods compare based on the user’s own priorities

---

# 2. IMPORTANT ETHICAL AND PRODUCT RULES

Do not create:

- A universal “best neighbourhood” ranking
- A “safe versus unsafe” score
- Crime-based neighbourhood rankings
- School-quality rankings
- Demographic-based recommendations
- Predictions that a property will increase in value
- Financial or real-estate investment advice
- Statements that a neighbourhood is “bad”
- Claims unsupported by the source data

Do not use protected demographic characteristics when calculating neighbourhood fit.

Do not expose:

- Individual property-account numbers
- Raw property-assessment records
- Personal information
- Exact 311 requester information
- Confidential or proprietary information

Property-assessment data must be aggregated by neighbourhood before being returned to the public frontend.

311 data must be aggregated by category and neighbourhood. Do not expose individual request locations.

The application must prominently state:

> YEG Neighbourhood Lens is an independent project and is not affiliated with or endorsed by the City of Edmonton. Information is provided for general research purposes and should be verified with official sources before making housing decisions.

---

# 3. PRODUCT DIFFERENTIATOR

The application should not merely show data.

It should transform Edmonton open data into three understandable layers:

## Layer 1: Facts

Examples:

- Number of parks
- Number of playgrounds
- Accessible playground count
- Nearby libraries
- Number of transit stops
- Median assessed residential property value
- Median year built
- Recent building permits
- Active traffic disruptions
- Most common 311 service categories

## Layer 2: Context

Examples:

- How the neighbourhood compares with other residential neighbourhoods
- Whether development activity is increasing or decreasing
- Whether the area has newer or older housing
- Whether recreation amenities are concentrated or spread out
- Data freshness and limitations

## Layer 3: Explanation

A concise AI-generated or deterministic summary explaining:

- Notable strengths
- Potential trade-offs
- Recent changes
- What the user should independently verify

AI must explain the underlying data. AI must not invent facts or make the ranking decisions.

---

# 4. REQUIRED TECHNOLOGY STACK

Use:

## Frontend

- Angular 22
- TypeScript strict mode
- Standalone components
- Angular Router
- Angular signals
- SCSS
- MapLibre GL JS
- OpenFreeMap map style
- Apache ECharts with modular imports
- Lucide Angular icons
- GSAP only for focused page and panel transitions
- Playwright

MapLibre is a TypeScript library for interactive vector-tile maps, and OpenFreeMap provides an open map service that does not require registration or an API key. Both must still be abstracted through configuration so the tile provider can be replaced later.

## Backend

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL 16
- PostGIS
- Redis
- RabbitMQ
- .NET BackgroundService workers
- FluentValidation
- OpenTelemetry
- Serilog
- Health checks
- xUnit
- Moq or NSubstitute
- Testcontainers

## External integrations

- Edmonton Socrata Open Data API
- Gemini Developer API for optional summaries
- OpenFreeMap map tiles and styles

## Deployment

All application compute must run on Oracle Cloud:

- Angular static files
- .NET API
- .NET workers
- PostgreSQL/PostGIS
- Redis
- RabbitMQ
- Caddy
- Monitoring where resources allow

Use:

- Oracle Cloud Always Free Ampere A1 VM
- Ubuntu ARM64
- Docker
- Docker Compose
- Caddy reverse proxy
- GitHub Actions
- OCI Object Storage for backups where available

Oracle currently documents an Always Free Ampere allowance of up to two OCPUs and 12 GB of memory across eligible A1 instances. Build every container for `linux/arm64`.

Do not involve Azure in the live deployment.

---

# 5. REPOSITORY APPROACH

Use a monorepo:

```text
yeg-neighbourhood-lens/
  apps/
    web/
    api/
    worker/
  src/
    YegLens.Domain/
    YegLens.Application/
    YegLens.Infrastructure/
    YegLens.Contracts/
  tests/
    YegLens.UnitTests/
    YegLens.IntegrationTests/
    YegLens.ArchitectureTests/
    YegLens.DataQualityTests/
    e2e/
  deployment/
    docker/
    oracle/
    caddy/
    scripts/
  docs/
    architecture/
    data/
    design/
    operations/
  .github/
    workflows/
  docker-compose.yml
  docker-compose.production.yml
  README.md
```

Use one solution file:

```text
YegNeighbourhoodLens.sln
```

Do not create unnecessary microservices.

The API and background worker should be separate deployable processes, but they may share Application, Domain, Infrastructure and Contracts libraries.

---

# 6. SOLUTION ARCHITECTURE

Use this runtime flow:

```text
Angular Web Application
          ↓
       Caddy
          ↓
 ASP.NET Core Web API
          ↓
 PostgreSQL + PostGIS
          ↓
        Redis

Scheduled Import Worker
          ↓
Edmonton Socrata APIs
          ↓
Staging Tables
          ↓
Validation and Normalization
          ↓
PostgreSQL/PostGIS
          ↓
RabbitMQ Domain Events
          ↓
Aggregation and AI Summary Workers
```

## Responsibilities

### Angular

- User experience
- Interactive maps
- Filters
- Comparison
- Charts
- Preference lens
- Accessible responsive presentation

### API

- Public read endpoints
- Comparison calculations
- Personal-fit calculations
- Map-data endpoints
- Source and freshness metadata
- Rate limiting
- Admin-protected sync endpoints

### Import worker

- Download City data
- Validate schemas
- Import into staging tables
- Normalize records
- Assign records to neighbourhood polygons
- Record import status
- Publish update events

### Aggregation worker

- Recalculate neighbourhood metrics
- Rebuild percentiles
- Refresh materialized views
- Invalidate cache

### AI summary worker

- Generate summaries only from stored aggregate metrics
- Validate structured output
- Cache results
- Use deterministic fallback when AI is unavailable

---

# 7. VERIFIED INITIAL DATASETS

Create a dataset registry in configuration and in the database.

Do not scatter dataset IDs throughout the code.

Use these initial dataset identifiers, but validate every identifier and schema against Socrata metadata before building the importer.

## Required MVP datasets

### Neighbourhood list

```text
Name: City of Edmonton - Neighbourhoods
Dataset ID: 65fr-66s6
Purpose: Current neighbourhood names and identifiers
```

The dataset includes residential and industrial neighbourhoods and was updated in July 2026.

### Neighbourhood geometry

```text
Preferred dataset/view: Current neighbourhood map view
Candidate ID: wps4-8auk
Fallback candidate: xu6q-xcmj
```

Rules:

- Validate that the preferred view returns usable GeoJSON.
- Never silently use older geometry.
- If fallback geometry is used, display its effective year.
- Store source dataset ID and import date with each geometry version.

### Parks

```text
Name: Parks
Dataset ID: gdd9-eqv9
```

The Parks dataset is intended for mapping and analysis and reports weekly automated updates.

### Playgrounds

```text
Name: Playgrounds
Dataset ID: 9nqb-w48x
```

The dataset includes surface and accessibility-related attributes for City-maintained playground information.

### 311 requests

```text
Name: 311 Requests
Dataset ID: q7ua-agfg
Alternative analysis view: ukww-xkmj
```

Use current records and aggregate by:

- Neighbourhood
- Service category
- Month
- Status where meaningful

The City describes 311 data as anonymized trend/reporting information.

### General building permits

```text
Name: General Building Permits
Dataset ID: 24uj-dj8v
```

The dataset includes permit type, location, zoning, units added and work descriptions, with records starting in 2009.

### Development permits

```text
Name: Development Permits
Dataset ID: 2ccn-pwtu
```

Development permits represent development-application outcomes and must not be confused with building permits.

### Traffic disruptions

```text
Name: Traffic Disruptions
Dataset ID: k4tx-5k8p
```

The dataset includes road closures, detours, construction, delays and special-event impacts.

### Public libraries

```text
Name: Public Libraries
Dataset ID: jn25-zspi
```

Use library points as nearby community amenities.

### Transit stops

```text
Name: ETS Bus Stops
Dataset ID: bubb-yjc9
Alternative GTFS stop dataset: 4vt2-8zrq
```

Use stop locations for proximity and stop-density metrics. Do not claim commute times during MVP. The current ETS stop dataset links to the City’s GTFS data.

### Edmonton Public School locations

```text
Name: EPSB School Locations
Dataset ID: 996c-239n
```

Display schools as nearby amenities only.

Do not:

- Rank schools
- Guarantee attendance boundaries
- Claim a child is eligible to attend
- Mix old catchment boundaries with current school locations

The dataset was updated in April 2026 and directs users to the school board’s official school finder.

### Property assessments

```text
Current dataset: q7d6-ambg
Historical dataset: qi6a-xuwt
```

Use only aggregated residential statistics:

- Median assessed value
- 25th and 75th percentile
- Residential-property count
- Median year built
- Garage percentage
- Property-type distribution where available
- Assessment change by year

The City states that assessment data is for property-assessment interpretation, provides no completeness or accuracy guarantee, and does not accept liability for other uses. Preserve this limitation wherever assessment information is displayed.

---

# 8. DATASET REGISTRY

Create a table:

```text
DataSources
```

Fields:

```text
Id
Key
DisplayName
SocrataDatasetId
Category
SourceUrl
ExpectedGeometryType
ExpectedUpdateFrequency
Enabled
LastMetadataCheckUtc
LastSuccessfulImportUtc
LastAttemptUtc
LastSourceModifiedUtc
ImportedRecordCount
Status
FailureMessage
SchemaFingerprint
CreatedUtc
UpdatedUtc
```

Create a typed registry model in code.

Each importer must read from the registry rather than hardcoded URLs.

Use Socrata endpoints in this form:

```text
https://data.edmonton.ca/resource/{datasetId}.json
https://data.edmonton.ca/resource/{datasetId}.geojson
https://data.edmonton.ca/api/views/{datasetId}
```

Use a server-side Socrata application token when available.

Never expose the token in Angular.

---

# 9. IMPORT PIPELINE

Every dataset import follows:

```text
Discover metadata
      ↓
Validate expected columns
      ↓
Fetch incrementally
      ↓
Store import batch
      ↓
Write staging records
      ↓
Validate data quality
      ↓
Normalize
      ↓
Assign neighbourhood
      ↓
Commit
      ↓
Publish DatasetUpdated event
      ↓
Recalculate affected metrics
```

## Import requirements

- Use pagination.
- Use retries with exponential backoff and jitter.
- Respect cancellation tokens.
- Set reasonable HTTP timeouts.
- Persist checkpoints.
- Do not delete successful current data before a replacement import succeeds.
- Imports must be idempotent.
- Use source IDs or deterministic hashes for deduplication.
- Record rejected records with reasons.
- Detect schema changes.
- Fail clearly when required columns disappear.
- Do not silently map unexpected fields.
- Keep raw JSON only temporarily where necessary.
- Do not retain unnecessary personal or address-level information.

## Import scheduling

Suggested schedules:

```text
Neighbourhood metadata: weekly
Neighbourhood geometry: weekly
Parks: weekly
Playgrounds: weekly
Libraries: weekly
Transit stops: weekly
Schools: weekly
311: nightly
Building permits: nightly
Development permits: nightly
Traffic disruptions: every 30 minutes
Current assessments: monthly
Historical assessments: annually or manually
```

Make schedules configurable.

Do not run all imports at the same minute.

---

# 10. DATABASE DESIGN

Use PostgreSQL with PostGIS.

## Core tables

```text
Neighbourhoods
NeighbourhoodGeometryVersions
Parks
Playgrounds
Libraries
TransitStops
Schools
TrafficDisruptions
BuildingPermitAggregates
DevelopmentPermitAggregates
ServiceRequestAggregates
PropertyAssessmentAggregates
NeighbourhoodMonthlyMetrics
NeighbourhoodCurrentMetrics
NeighbourhoodPercentiles
NeighbourhoodSummaries
DataSources
ImportBatches
ImportCheckpoints
ImportRejectedRecords
OutboxMessages
AiUsage
```

## Neighbourhoods

```text
Id UUID
CityNeighbourhoodId string
Slug string
Name string
NeighbourhoodType string
IsResidential bool
Geometry geometry(MultiPolygon, 4326)
Centroid geometry(Point, 4326)
AreaSquareKm decimal
GeometrySourceId string
GeometryEffectiveDate date?
CreatedUtc
UpdatedUtc
```

Create indexes:

```text
Unique CityNeighbourhoodId
Unique Slug
GIST Geometry
GIST Centroid
IsResidential
```

## Amenity tables

Each point-based amenity should include:

```text
Id
SourceRecordId
Name
NeighbourhoodId
Location geometry(Point, 4326)
SourceUpdatedUtc
ImportedUtc
Attributes jsonb
```

## Aggregated assessment table

```text
NeighbourhoodId
AssessmentYear
ResidentialPropertyCount
MedianAssessedValue
LowerQuartileAssessedValue
UpperQuartileAssessedValue
MedianYearBuilt
GaragePercentage
SingleDetachedPercentage
RowHousePercentage
ApartmentPercentage
SourceRecordCount
CalculatedUtc
```

Do not return raw property records publicly.

## 311 aggregation

```text
NeighbourhoodId
Year
Month
ServiceCategory
RequestCount
ResidentialPropertyCount
RequestsPerThousandProperties
CalculatedUtc
```

Never compare raw request counts without a denominator where a reasonable denominator exists.

## Import batches

Track:

```text
Id
DataSourceId
StartedUtc
CompletedUtc
Status
FetchedCount
InsertedCount
UpdatedCount
RejectedCount
Checkpoint
SchemaFingerprint
ErrorMessage
```

---

# 11. GEOSPATIAL PROCESSING

Use PostGIS for spatial operations.

Examples:

```text
ST_Contains
ST_Intersects
ST_DWithin
ST_Distance
ST_Centroid
ST_Area
ST_Transform
```

Use geography calculations where metre-based distance is needed.

## Neighbourhood assignment

For point records with coordinates:

1. Use `ST_Contains(neighbourhood.geometry, point)`.
2. If no containing polygon is found, inspect source-provided neighbourhood name.
3. Do not automatically assign a distant nearest neighbourhood.
4. Record unresolved records for review.

## Amenity calculations

Calculate:

- Parks inside the neighbourhood
- Playgrounds inside the neighbourhood
- Accessible playgrounds
- Libraries within the neighbourhood and within a configurable radius
- Schools within the neighbourhood and within a configurable radius
- Transit stops per square kilometre
- Distance from neighbourhood centroid to nearest library
- Distance from neighbourhood centroid to nearest major transit point later

Do not treat the centroid as the user’s home.

Clearly label centroid-based calculations.

---

# 12. PRODUCT SCREENS

Implement these routes:

```text
/
 /explore
 /neighbourhood/:slug
 /compare
 /methodology
 /data-sources
 /about
 /privacy
 /404
```

---

# 13. LANDING PAGE

The landing page must immediately explain the product to non-technical users.

## Hero

Headline:

```text
Know the neighbourhood before you make the move.
```

Supporting text:

```text
Explore Edmonton neighbourhoods using public data on parks, transit, property assessments, development, construction and community services.
```

Primary actions:

```text
Explore the Map
Compare Neighbourhoods
```

Add an animated Edmonton map composition behind or beside the hero.

Do not use a stock house image.

## Hero map behaviour

Show a stylized Edmonton map with:

- River represented prominently
- Neighbourhood polygon outlines
- Three softly highlighted neighbourhoods
- Animated park, transit and development markers
- A small floating neighbourhood-preview panel

The hero map may use real neighbourhood geometry but should not load the complete application map until needed.

## “How it works”

Three visually clear steps:

```text
1. Choose neighbourhoods
2. Select what matters to you
3. Explore facts, comparisons and trade-offs
```

## Featured comparisons

Show example pairs:

```text
Summerside vs Windermere
Oliver/Wîhkwêntôwin vs Garneau
Laurel vs The Orchards
Terwillegar Towne vs Rutherford
```

Validate current official neighbourhood names before publishing.

## Data-trust section

Display:

```text
Built from City of Edmonton open data
Every metric includes its source and update date
No paid listings or sponsored rankings
```

## Final CTA

```text
Start exploring Edmonton
```

---

# 14. EXPLORE PAGE

Use a responsive map-first layout.

## Desktop

```text
┌────────────────────────────────────────────────────────────┐
│ Header and search                                           │
├─────────────────────────────┬──────────────────────────────┤
│ Interactive map             │ Neighbourhood results panel  │
│ approximately 65% width     │ approximately 35% width      │
└─────────────────────────────┴──────────────────────────────┘
```

## Mobile

- Full-width map
- Collapsible bottom sheet
- Search and filter controls above the map
- Selected-neighbourhood preview in bottom sheet
- Do not force desktop split-screen layout

## Search

Support:

- Neighbourhood name
- Prefix matching
- Typo-tolerant search
- Recent selections stored locally
- Keyboard selection
- Clear button

Do not implement arbitrary address lookup during MVP.

## Map layers

Layer controls:

```text
Neighbourhood boundaries
Parks
Playgrounds
Accessible playgrounds
Libraries
Schools
Transit stops
Development activity
Traffic disruptions
```

Do not display all point layers simultaneously by default.

Default:

```text
Neighbourhood boundaries
Parks
Transit
Active traffic disruptions
```

## Map interactions

- Hover polygon to show name.
- Click polygon to select.
- Fit selected geometry with safe padding.
- Highlight the active polygon.
- Do not zoom excessively.
- Preserve map position when the side panel opens.
- Cluster dense point layers.
- Provide keyboard-accessible equivalent results outside the map.
- Map must not be the only method of selecting a neighbourhood.

## Neighbourhood preview panel

Show:

```text
Neighbourhood name
Housing era
Median assessed value
Parks
Playgrounds
Transit-stop density
Recent development activity
Current disruption status
Last updated
View details
Add to comparison
```

Do not show a universal score.

---

# 15. NEIGHBOURHOOD DETAIL PAGE

This is the main visual storytelling page.

## Section 1: Neighbourhood hero

Show:

- Neighbourhood name
- Large cropped map
- Compact factual description generated from data
- Data freshness
- Add-to-compare action
- Save/share URL action

Hero facts:

```text
Median residential assessment
Typical construction era
Park count
Transit-stop density
Recent permits
```

## Section 2: “At a glance”

Use six attractive metric blocks.

Every metric block must include:

- Value
- Unit
- Explanation
- Comparison percentile
- Source
- Update date
- Information tooltip

Example:

```text
12 playgrounds
More than 72% of residential Edmonton neighbourhoods
Source updated July 13, 2026
```

Avoid using percentile language when the sample is too small or data is incomplete.

## Section 3: Personal fit lens

Prompt:

```text
What matters most to you?
```

Preference controls:

```text
Parks and playgrounds
Transit access
Newer housing
Lower assessed-value range
Lower active construction disruption
Nearby schools and libraries
Active development
```

Use a 0–5 importance selector.

Calculate a **Personal Fit** result.

Label it:

```text
Your fit: 82/100
Based only on the priorities you selected
```

Always show:

> This is a personal preference match, not a neighbourhood-quality rating.

Allow users to see exactly how the result was calculated.

## Section 4: Housing snapshot

Display:

- Median assessed residential value
- Middle 50% range
- Assessment trend by year
- Median year built
- Housing-type distribution where reliable
- Garage percentage where reliable

Always state:

- Assessment value is not the same as sale price.
- Data is for general interpretation.
- Users should verify information through official sources and qualified professionals.

## Section 5: Everyday access

Show a visually rich amenity map and counts for:

- Parks
- Playgrounds
- Accessible playgrounds
- Libraries
- Schools
- Transit stops

Show nearest examples but do not claim exact travel time.

## Section 6: What is changing

Show:

- Building permits over the last 12 and 24 months
- Development permits
- Added residential units where reliable
- Monthly development trend
- Short list of generalized development categories
- No applicant names
- Avoid unnecessary exact addresses

Suggested visual:

- Twelve-month timeline
- Stacked permit-category bars
- Small map clusters

## Section 7: Current disruptions

Show:

- Active traffic disruptions touching or close to the neighbourhood
- Disruption type
- Start and expected end where provided
- Source update time
- Link to official source

Do not imply that temporary disruption is a permanent neighbourhood trait.

## Section 8: Community service trends

Show:

- Top 311 service categories
- Requests per thousand residential properties
- Twelve-month pattern
- Comparison with city median

Use neutral labels.

Do not title the section “Problems” or “Complaints.”

Use:

```text
Community service requests
```

Explain that request volume may reflect population, reporting behaviour and temporary events.

## Section 9: Plain-language neighbourhood brief

Display:

```text
What stands out
Potential trade-offs
What has changed recently
What to verify before moving
```

Use AI only when available and validated.

Always show the exact data date used.

## Section 10: Sources and methodology

Every detail page must have an expandable source list containing:

- Dataset name
- Dataset ID
- Source link
- Last source update
- Last successful import
- Metric calculation description

---

# 16. COMPARISON PAGE

Allow two or three neighbourhoods.

## Comparison header

Show:

- Selected neighbourhood names
- Remove/replace controls
- Shareable URL
- User-priority controls

## Visual comparison

Do not create one giant table as the primary view.

Use visually separated categories:

```text
Housing
Parks and recreation
Transit
Schools and libraries
Development
Construction disruption
Community service trends
```

Each metric must show:

- Absolute value
- Comparable percentile where appropriate
- Freshness
- Clear winner only when higher/lower is objectively tied to the user’s selected preference

Example:

If the user says “newer housing matters,” then newer median construction year can contribute positively.

If the user gives no preference, do not mark a winner.

## Comparison language

Use:

```text
Better aligned with your selected priorities
```

Do not use:

```text
Better neighbourhood
Best place to live
Safest neighbourhood
Best investment
```

## Mobile

Use horizontally swipeable neighbourhood columns only when needed.

Keep category labels pinned or repeated so the comparison remains understandable.

---

# 17. PERSONAL-FIT CALCULATION

Use transparent calculations.

For each metric:

```text
normalizedMetric = percentile from 0 to 1
```

For metrics where lower is preferred:

```text
adjustedMetric = 1 - normalizedMetric
```

For each user-selected preference:

```text
weightedValue = adjustedMetric × selectedWeight
```

Final result:

```text
personalFit =
sum(weightedValues) / sum(selectedWeights) × 100
```

Rules:

- Require at least two selected priorities.
- Show “insufficient data” instead of substituting zero.
- Rebalance only across available metrics and disclose missing inputs.
- Do not use hidden weights.
- Display the calculation explanation.
- Store preferences locally unless the user explicitly creates an account in a future phase.
- Do not require login in MVP.

---

# 18. AI SUMMARY IMPLEMENTATION

AI is an enhancement, not the product’s foundation.

Use Gemini through a backend abstraction:

```csharp
public interface INeighbourhoodSummaryGenerator
{
    Task<NeighbourhoodSummaryResult> GenerateAsync(
        NeighbourhoodSummaryInput input,
        CancellationToken cancellationToken);
}
```

Implement:

```text
GeminiNeighbourhoodSummaryGenerator
DeterministicNeighbourhoodSummaryGenerator
```

Gemini model name must come from configuration. Do not hardcode a model that may later be retired.

Google currently offers free usage for some Gemini models, but availability and limits vary by model and may change. The application must remain fully functional without Gemini.

## AI input

Send only aggregated facts:

```json
{
  "neighbourhood": "Summerside",
  "dataAsOf": "2026-07-15",
  "housing": {
    "medianAssessment": 520000,
    "medianYearBuilt": 2011
  },
  "amenities": {
    "parks": 8,
    "playgrounds": 11,
    "accessiblePlaygrounds": 3,
    "transitStopsPerSquareKm": 14.2
  },
  "development": {
    "buildingPermits12Months": 84,
    "trend": "stable"
  },
  "disruptions": {
    "active": 2
  },
  "serviceRequests": [
    {
      "category": "Road Maintenance",
      "requestsPerThousandProperties": 18.4
    }
  ]
}
```

Do not send:

- Raw property records
- Account numbers
- Exact private addresses
- User personal information
- Raw 311 location records
- Arbitrary public prompts

## Required output schema

```json
{
  "overview": "string",
  "strengths": ["string"],
  "tradeoffs": ["string"],
  "recentChanges": ["string"],
  "verificationItems": ["string"],
  "dataLimitations": ["string"]
}
```

## System prompt requirements

The AI must:

- Use only the supplied data.
- Never infer crime or safety.
- Never infer resident demographics.
- Never make financial predictions.
- Never recommend buying or avoiding a neighbourhood.
- Never call a neighbourhood good or bad.
- Mention missing data.
- Use simple Canadian English.
- Keep the overview under 80 words.
- Return valid JSON only.

## Caching

Cache by:

```text
NeighbourhoodId
MetricsVersion
PromptVersion
ModelName
Language
```

Do not regenerate on every page load.

## Quota protection

- Maximum summary regeneration once per metrics version
- Global daily AI call limit
- Timeout
- Circuit breaker
- Retry only transient failures
- Log token usage
- Disable-AI configuration switch
- Deterministic fallback

---

# 19. VISUAL DESIGN SYSTEM

The application must feel like a premium civic-data product—not an admin panel.

## Visual concept

Use an **Edmonton seasons and river-valley** visual language.

Design inspiration:

- North Saskatchewan River curves
- Prairie horizon
- Winter light
- Long summer sunsets
- Modern civic wayfinding
- Map contour lines
- Neighbourhood boundary geometry

Do not copy official City branding or imply City endorsement.

## Colour palette

Use accessible variations of:

```scss
--ink-950: #08151c;
--ink-900: #10232c;
--river-700: #006d77;
--river-500: #1a9eaa;
--sky-300: #9dd9e5;
--prairie-500: #e5a93d;
--prairie-300: #f4cf7a;
--spruce-600: #34745c;
--coral-500: #e56b5d;
--snow-50: #f7f8f4;
--stone-100: #e9ece7;
--stone-500: #737b79;
--white: #ffffff;
```

Use colour semantically:

```text
River teal: primary actions and transit
Spruce: parks and recreation
Prairie gold: development activity
Coral: current disruptions
Blue: libraries and community services
Neutral grey: unavailable data
```

Do not use red for ordinary low scores.

## Typography

Use self-hosted variable fonts:

```text
Headings: Space Grotesk
Body: Inter
Data values: IBM Plex Mono
```

Use large but controlled typography.

## Shape language

- Rounded map panels
- Soft 16–24px radii
- Thin map-contour patterns
- Crisp borders
- Minimal shadows
- Slightly elevated bottom sheets
- No excessive glassmorphism
- No neon effects
- No fake 3D house illustrations

---

# 20. MAP DESIGN

Create a custom MapLibre style configuration.

## Base map

Use:

- Muted land colours
- Clear river emphasis
- Reduced visual noise
- Legible road labels
- Minimal business-point labels
- Strong neighbourhood polygons

## Neighbourhood polygons

Default:

- Transparent fill
- Soft white or dark outline depending on theme

Hover:

- Increased fill opacity
- Strong outline

Selected:

- Primary river colour
- Distinct outline
- Visible selected label

Comparison:

- Use pattern, outline style and label in addition to colour
- Do not rely only on colour

## Markers

Use custom SVG markers:

```text
Park: tree
Playground: play structure
Accessible playground: accessibility icon plus play indicator
Transit: bus
Library: book
School: school building
Development: crane
Disruption: road cone
```

## Clusters

Clusters must show count and category.

Animate cluster expansion subtly.

## Map performance

- Request only visible bounding-box records.
- Cluster dense layers.
- Simplify neighbourhood geometry for lower zoom levels.
- Do not render thousands of DOM markers.
- Use MapLibre symbol and circle layers.
- Cancel obsolete requests during map movement.
- Debounce viewport changes.

## Attribution

Always display:

- OpenStreetMap contributor attribution
- OpenFreeMap attribution
- City of Edmonton data attribution

---

# 21. MOTION AND INTERACTION

Use motion to clarify hierarchy, not to show off.

## Landing page

- Hero map gently draws neighbourhood boundaries.
- Metric labels fade in.
- River line animates once.
- CTA elements reveal with a short stagger.

## Explore page

- Side panel slides smoothly.
- Selected polygon transitions rather than flashing.
- Metric values animate only on first appearance.
- Map fly-to respects reduced-motion settings.

## Details page

- Section headings reveal subtly.
- Chart transitions are under 500ms.
- Source panel expands smoothly.
- Personal-fit result updates without full-page movement.

## Comparison page

- Cards rearrange smoothly.
- Changed priority weights visibly update the affected metrics.
- Avoid large page jumps.

## Reduced motion

When `prefers-reduced-motion` is enabled:

- Disable fly animations.
- Disable drawing animations.
- Disable parallax.
- Use immediate state changes.
- Preserve all functionality.

---

# 22. COMPONENT STRUCTURE

Suggested Angular structure:

```text
src/app/
  core/
    api/
    auth/
    config/
    map/
    metadata/
    state/
  shared/
    components/
      app-header/
      app-footer/
      data-freshness/
      empty-state/
      error-state/
      loading-skeleton/
      metric-card/
      source-link/
      status-badge/
      tooltip/
    directives/
    pipes/
  features/
    landing/
    explore/
    neighbourhood/
    compare/
    methodology/
    data-sources/
    about/
  models/
```

Key components:

```text
NeighbourhoodMapComponent
NeighbourhoodSearchComponent
MapLayerControlComponent
NeighbourhoodPreviewComponent
NeighbourhoodHeroComponent
MetricCardComponent
MetricExplanationComponent
HousingSnapshotComponent
AmenityExplorerComponent
DevelopmentTimelineComponent
TrafficDisruptionListComponent
ServiceRequestTrendsComponent
PersonalFitBuilderComponent
PersonalFitExplanationComponent
NeighbourhoodBriefComponent
NeighbourhoodComparisonComponent
DataSourceDrawerComponent
FreshnessIndicatorComponent
```

Use `ChangeDetectionStrategy.OnPush`.

Use signals for feature state where appropriate.

Do not introduce NgRx unless the actual implementation proves signals and services insufficient.

---

# 23. PUBLIC API DESIGN

Use versioned endpoints:

```text
/api/v1/
```

## Neighbourhoods

```http
GET /api/v1/neighbourhoods
GET /api/v1/neighbourhoods/search?q=
GET /api/v1/neighbourhoods/{slug}
GET /api/v1/neighbourhoods/{slug}/overview
GET /api/v1/neighbourhoods/{slug}/housing
GET /api/v1/neighbourhoods/{slug}/amenities
GET /api/v1/neighbourhoods/{slug}/development
GET /api/v1/neighbourhoods/{slug}/disruptions
GET /api/v1/neighbourhoods/{slug}/service-requests
GET /api/v1/neighbourhoods/{slug}/summary
```

## Map

```http
GET /api/v1/map/neighbourhoods
GET /api/v1/map/amenities?bbox=&layers=
GET /api/v1/map/disruptions?bbox=
```

Use GeoJSON responses for geometry endpoints.

## Comparison

```http
POST /api/v1/comparisons
```

Request:

```json
{
  "neighbourhoodSlugs": ["summerside", "windermere"],
  "priorities": {
    "parks": 5,
    "transit": 3,
    "newerHousing": 4,
    "assessmentRange": 2,
    "lowDisruption": 3,
    "communityAmenities": 5,
    "developmentActivity": 1
  }
}
```

## Data sources

```http
GET /api/v1/data-sources
GET /api/v1/data-sources/freshness
```

## System

```http
GET /health/live
GET /health/ready
```

## Administration

Protect administration endpoints.

```http
POST /api/internal/imports/{sourceKey}
GET /api/internal/imports
GET /api/internal/imports/{id}
POST /api/internal/aggregations/rebuild
POST /api/internal/summaries/regenerate/{neighbourhoodId}
```

Do not expose internal routes through public documentation.

---

# 24. API RESPONSE RULES

Every data response must include freshness:

```json
{
  "data": {},
  "metadata": {
    "generatedAtUtc": "2026-07-18T04:00:00Z",
    "sources": [
      {
        "name": "Playgrounds",
        "datasetId": "9nqb-w48x",
        "sourceUpdatedUtc": "2026-07-13T00:00:00Z",
        "importedUtc": "2026-07-14T02:00:00Z"
      }
    ]
  }
}
```

Use RFC 7807 Problem Details for errors.

Use ETags or cache headers for stable public responses.

---

# 25. CACHING

Use Redis for:

```text
Neighbourhood overview
Search results
Current metrics
Comparison responses
GeoJSON map responses
AI summaries
Data freshness responses
```

Use cache keys containing a data version.

Example:

```text
neighbourhood:{id}:overview:v{metricsVersion}
```

Do not rely on fixed TTL alone.

Invalidate affected keys after successful imports and aggregation.

---

# 26. EVENT-DRIVEN DESIGN

Use RabbitMQ for meaningful asynchronous workflows.

Events:

```text
DatasetImportCompleted
DatasetImportFailed
NeighbourhoodMetricsChanged
NeighbourhoodSummaryRequested
NeighbourhoodSummaryCompleted
NeighbourhoodSummaryFailed
CacheInvalidationRequested
```

Use a transactional outbox.

Consumers must be idempotent.

Create a provider abstraction:

```csharp
public interface IMessageBus
{
    Task PublishAsync<T>(
        T message,
        CancellationToken cancellationToken);
}
```

Implement:

```text
RabbitMqMessageBus
InMemoryMessageBus for tests
```

Optionally add an `AwsSqsMessageBus` project later for portfolio demonstration, but do not deploy AWS infrastructure.

Do not claim the deployed system runs on AWS.

---

# 27. RELIABILITY REQUIREMENTS

Implement:

- Retry with exponential backoff and jitter
- Circuit breaker for Socrata and Gemini
- Idempotent imports
- Idempotent message consumers
- Transactional outbox
- Dead-letter queues
- Import checkpoints
- Schema-change detection
- Health checks
- Graceful shutdown
- Cancellation support
- Rate limiting
- Request timeouts
- Structured logs
- Correlation IDs
- Data-quality validation
- Database backups
- Restore documentation

Failure in Gemini must not affect core neighbourhood pages.

Failure in one dataset importer must not remove previously valid data.

---

# 28. DATA-QUALITY TESTS

Create automated checks:

```text
Every active neighbourhood has a name and ID
Every residential neighbourhood has valid geometry
No duplicate City neighbourhood IDs
Geometry is valid
Latitude is between -90 and 90
Longitude is between -180 and 180
Edmonton points are within a reasonable Edmonton bounding region
Assessment values are non-negative
Assessment year is reasonable
Permit dates are reasonable
Traffic end date is not before start date
Counts are non-negative
Percentiles are between 0 and 1
Personal fit is between 0 and 100
Source record counts are recorded
```

Use `ST_IsValid` for geometry.

Do not promote an import if critical quality checks fail.

---

# 29. ACCESSIBILITY

Implement:

- Skip-to-content link
- Proper landmarks
- Logical headings
- Keyboard navigation
- Accessible search combobox
- Accessible mobile bottom sheet
- Focus management
- Visible focus states
- Accessible chart summaries
- Text alternatives for map information
- Non-map neighbourhood list
- Colour-independent comparison indicators
- Reduced-motion support
- Minimum touch target sizes
- Correct button/link semantics
- Status announcements with `aria-live`

Maps and charts must never be the sole way to access essential information.

---

# 30. EMPTY, LOADING AND FAILURE STATES

Create polished states for:

- Loading neighbourhoods
- Loading map layers
- No search results
- Missing metric
- Stale data
- Import failure
- AI summary unavailable
- Offline API
- No active disruptions
- Insufficient comparison data
- Unsupported browser/WebGL

Example AI fallback:

```text
The plain-language brief is temporarily unavailable. All verified neighbourhood facts and source information remain available below.
```

Never show an empty white panel.

---

# 31. DEMO DATA MODE

Before live imports are complete, support realistic fixture mode.

Configuration:

```text
UseFixtureData=true
```

Include five initial neighbourhood fixtures:

```text
Summerside
Windermere
Garneau
Wîhkwêntôwin
Laurel
```

Verify all official names before finalizing fixtures.

Fixture data must be clearly marked as demo data in non-production environments.

Do not publish fabricated fixture values as real City data.

---

# 32. TESTING

## Unit tests

Test:

- Metric calculations
- Percentile calculations
- Personal-fit calculations
- Missing-data handling
- Slug generation
- Source metadata
- Import mapping
- AI response validation
- Deterministic summaries
- Cache-key generation
- State transitions

## Integration tests

Use Testcontainers for:

- PostgreSQL/PostGIS
- Redis
- RabbitMQ

Test:

- Import idempotency
- Spatial neighbourhood assignment
- Outbox publishing
- Consumer idempotency
- Materialized-view refresh
- Cache invalidation
- API responses
- Problem Details
- Health endpoints

## Contract tests

Store small sanitized Socrata response fixtures.

Test importer compatibility without depending on the live City API during every CI run.

Create an optional scheduled contract workflow that checks live metadata schemas.

## Angular tests

Test:

- Search
- Layer controls
- Preview panel
- Personal-fit controls
- Comparison selection
- Missing data
- Source drawer
- Reduced motion
- Mobile menu

## Playwright

Test at:

```text
390 × 844
430 × 932
768 × 1024
1440 × 900
1920 × 1080
```

Verify:

- Landing page
- Explore map
- Non-map selection
- Neighbourhood detail
- Comparison
- Personal-fit update
- Source links
- Keyboard access
- Mobile bottom sheet
- No horizontal overflow
- Reduced motion
- Serious accessibility violations
- Nested-route refresh

---

# 33. PERFORMANCE

Targets:

```text
First meaningful content under 2.5 seconds on a normal Canadian broadband connection
Public API p95 under 500ms for cached responses
Map interaction remains responsive
Initial JavaScript bundle kept reasonable
No full assessment dataset delivered to browser
```

Implement:

- Route lazy loading
- Tree-shaken ECharts
- MapLibre lazy loading on map routes
- Response compression
- Redis caching
- Database indexes
- Materialized aggregate views
- Simplified low-zoom geometry
- Bounding-box map queries
- Brotli or gzip through Caddy
- Static asset caching
- Image optimization
- Self-hosted fonts
- Font subsetting where practical

---

# 34. SECURITY

Implement:

- HTTPS
- Restricted CORS
- ASP.NET rate limiting
- Security headers
- Request-size limits
- Input validation
- Parameterized queries through EF Core
- Secret environment variables
- Separate public and internal endpoints
- Protected administration routes
- Container non-root users
- Read-only root filesystems where practical
- Database not publicly exposed
- Redis not publicly exposed
- RabbitMQ management UI not publicly exposed
- Gemini key never sent to Angular
- Socrata token never sent to Angular
- Regular dependency scanning
- Dependabot

Expose only ports 80 and 443 publicly.

SSH must use keys and should be restricted by source IP where practical.

---

# 35. OBSERVABILITY

Use OpenTelemetry and structured logging.

Capture:

- Request duration
- API error rate
- Import duration
- Import record counts
- Rejected records
- Socrata API failures
- Queue depth
- Consumer failures
- Cache hit rate
- AI calls
- AI failures
- AI tokens
- Data freshness
- Database health
- Disk usage

Start with:

- Serilog JSON logs
- Docker logs
- OpenTelemetry metrics
- Health checks

Add lightweight Grafana/Prometheus only if Oracle resources remain comfortable.

Do not let monitoring consume more resources than the application.

---

# 36. ORACLE DEPLOYMENT

Use one Oracle Ampere A1 VM:

```text
2 OCPUs
12 GB RAM
Ubuntu ARM64
```

Suggested container limits:

```text
Caddy: 128 MB
Angular static files: served by Caddy
.NET API: 768 MB
Import/Aggregation Worker: 1 GB
PostgreSQL/PostGIS: 3 GB
RabbitMQ: 768 MB
Redis: 256 MB
Optional monitoring: maximum 1.5 GB
```

Leave memory for the operating system and filesystem cache.

## Production services

```text
caddy
api
worker
postgres
rabbitmq
redis
```

## Public domain

Use:

```text
yeglens.sandeepbuilds.com
```

Possible API path:

```text
https://yeglens.sandeepbuilds.com/api
```

Prefer one domain and path-based API routing to simplify CORS.

## Caddy responsibilities

- Automatic HTTPS
- Serve Angular
- Reverse proxy `/api/*`
- Compression
- Static caching
- SPA fallback
- Security headers
- Health routing

## Docker requirements

- Multi-stage builds
- ARM64-compatible images
- Health checks
- Named persistent volumes
- Restart policies
- Resource limits
- Non-root execution
- `.env` excluded from Git
- Production override file

---

# 37. BACKUP AND RECOVERY

Implement nightly:

```text
pg_dump
compression
encryption where practical
upload to OCI Object Storage
retention cleanup
```

Retain:

```text
7 daily backups
4 weekly backups
3 monthly backups
```

Document:

- Backup verification
- Restore command
- Fresh-server recovery
- Database migration recovery
- Secret recovery
- DNS recovery

Run at least one verified restore test before calling deployment production-ready.

---

# 38. CI/CD

Create workflows:

## `ci.yml`

On pull request and push:

```text
Restore/install
Format check
Lint
.NET build
Angular build
Unit tests
Architecture tests
Integration tests
Angular tests
Playwright tests
Docker image build
ARM64 build validation
```

## `live-data-contract.yml`

Scheduled weekly:

```text
Check Socrata metadata
Compare schema fingerprints
Report breaking changes
Do not automatically deploy changed mappings
```

## `deploy-oracle.yml`

On approved push/tag:

```text
Build ARM64 images
Push to GitHub Container Registry
SSH to Oracle
Pull images
Run database migrations
Restart services safely
Run readiness check
Rollback if readiness fails
```

Do not store SSH private keys in the repository.

Use GitHub secrets.

---

# 39. IMPLEMENTATION PHASES

## Phase 0: Discovery and validation

Before building:

1. Inspect repository.
2. Confirm Node, npm, .NET and Docker versions.
3. Validate every selected Socrata dataset.
4. Retrieve metadata for each dataset.
5. Document actual column names.
6. Test sample JSON and GeoJSON queries.
7. Confirm current neighbourhood geometry.
8. Confirm ARM64 image compatibility.
9. Create architectural decision records.

Deliver:

```text
docs/data/dataset-inventory.md
docs/architecture/system-context.md
docs/architecture/decisions/
```

Do not begin full importer work until dataset columns are verified.

## Phase 1: Visual prototype using fixtures

Build:

- Design tokens
- Header/footer
- Landing page
- Explore page layout
- Interactive map
- Neighbourhood preview
- Detail page
- Comparison page
- Personal-fit controls
- Mobile layouts
- Loading and error states

Use fixture data.

The purpose is to prove visual quality before backend complexity.

Phase 1 is complete only when desktop and mobile screenshots look production-worthy.

## Phase 2: Backend foundation

Build:

- Domain model
- EF Core
- PostgreSQL/PostGIS
- API foundation
- Health checks
- Problem Details
- Redis
- RabbitMQ
- Outbox
- Import framework
- Dataset registry

## Phase 3: Core City data

Implement:

- Neighbourhood geometry
- Parks
- Playgrounds
- Libraries
- Transit stops
- Schools
- Public map endpoints

Connect Angular to live data.

## Phase 4: Housing and change data

Implement:

- Property-assessment aggregation
- Building permits
- Development permits
- Traffic disruptions
- Historical trends
- Source freshness

## Phase 5: Community trends and comparison

Implement:

- 311 aggregation
- Normalization
- Percentiles
- Comparison
- Personal fit
- Methodology explanations

## Phase 6: AI summary

Implement:

- Deterministic generator first
- Gemini provider
- Structured validation
- Cache
- Quotas
- Circuit breaker
- Fallback
- Data limitations

## Phase 7: Reliability and quality

Implement:

- Data-quality gates
- Contract tests
- E2E tests
- Accessibility
- Performance
- Security
- Observability
- Backup
- Restore test

## Phase 8: Oracle deployment

Implement:

- Production Compose
- Caddy
- GHCR
- GitHub deployment workflow
- Domain
- TLS
- Monitoring
- Operational documentation

---

# 40. VISUAL ACCEPTANCE CRITERIA

The visual design is not complete unless:

- The landing page communicates the product within five seconds.
- The Edmonton map is the strongest visual element.
- Desktop does not resemble an admin dashboard.
- Mobile feels intentionally designed.
- Maps, charts and text have consistent styling.
- Colours have clear meanings.
- Metric cards do not dominate every section.
- Details pages tell a visual story.
- Comparison remains understandable without colour.
- Loading states look intentional.
- Empty states look intentional.
- Map controls are compact and attractive.
- Data-source information is visible but not overwhelming.
- The product appears credible enough for a real homebuyer to use.
- It remains clear that the project is independent from the City.

---

# 41. FUNCTIONAL DEFINITION OF DONE

The MVP is complete only when:

- Users can browse all residential Edmonton neighbourhoods.
- Users can search without using the map.
- Users can select a neighbourhood on the map.
- Detail pages show real imported data.
- Users can compare two or three neighbourhoods.
- Users can create a personal preference lens.
- The calculation is fully transparent.
- Property values are aggregated.
- 311 information is aggregated.
- Source dates appear.
- Data limitations appear.
- AI failure does not break the app.
- Mobile is complete.
- Keyboard navigation works.
- Reduced motion works.
- Production build passes.
- Tests pass.
- Oracle deployment works.
- HTTPS works.
- Backup and restore are documented.
- No secrets are committed.
- No fake data is shown as real.
- The README explains how everything works.

---

# 42. README REQUIREMENTS

Document:

- Product purpose
- Screenshots
- Live demo URL
- Architecture
- Technology stack
- Why the project exists
- Data sources
- Data limitations
- Ethical design decisions
- Local setup
- Environment variables
- Docker setup
- Database migrations
- Running imports
- Tests
- Oracle deployment
- Backup and restore
- AI fallback
- Project roadmap

Include a clear architecture diagram.

---

# 43. PORTFOLIO CASE-STUDY MATERIAL

During implementation, collect:

- Landing-page screenshot
- Explore-map screenshot
- Neighbourhood-detail screenshot
- Comparison screenshot
- Mobile screenshot
- Architecture diagram
- Import pipeline diagram
- Oracle deployment diagram
- CI/CD screenshot
- Test-results screenshot
- Data-quality report
- Lighthouse results

The portfolio case study should explain:

```text
The problem
Why open data was suitable
Architecture
Geospatial processing
Background imports
Data-quality challenges
Transparent comparison methodology
Responsible AI use
Performance
Deployment
Lessons learned
```

---

# 44. FINAL AGENT REPORT

At the end of every phase, report:

1. What was implemented
2. Files created or changed
3. Decisions made
4. Commands run
5. Tests run
6. Test results
7. Screenshots captured
8. Data sources validated
9. Known data limitations
10. Security concerns
11. Performance concerns
12. Remaining work
13. Git commits
14. Whether the deployed application was actually verified

Never claim deployment, dataset validation or test success without evidence.
