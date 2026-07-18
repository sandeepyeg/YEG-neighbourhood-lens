# System Context

YEG Neighbourhood Lens is a web application that helps people understand Edmonton neighbourhoods before renting, buying, or moving. It aggregates City of Edmonton open data into a single, visually clear experience.

## C4 Level 1: System Context

```mermaid
C4Context
    title System Context — YEG Neighbourhood Lens

    Person(user, "Resident / Homebuyer / Renter", "Someone researching Edmonton neighbourhoods")

    System(yeglens, "YEG Neighbourhood Lens", "Aggregates public data into neighbourhood profiles, comparisons, and personal-fit matching")

    System_Ext(socrata, "Edmonton Open Data (Socrata)", "14 datasets: neighbourhoods, parks, playgrounds, transit, assessments, permits, 311, schools, libraries, disruptions")
    System_Ext(gemini, "Gemini API", "Optional AI summarization from aggregated facts")

    Rel(user, yeglens, "Views neighbourhoods, compares, applies preferences", "HTTPS")
    Rel(yeglens, socrata, "Fetches and imports data", "HTTPS (scheduled worker)")
    Rel(yeglens, gemini, "Generates optional summaries", "HTTPS (with fallback)")

    UpdateLayoutConfig($c4ShapeInRow="2", $c4BoundaryInRow="1")
```

## System Boundaries

| Boundary | Technology | Hosting |
|----------|-----------|---------|
| Web App | Angular 22 (SPA) | Caddy static files on Oracle Ampere |
| API | ASP.NET Core 10 Web API | Docker on Oracle Ampere |
| Worker | .NET 10 BackgroundService | Docker on Oracle Ampere |
| Database | PostgreSQL 16 + PostGIS | Docker on Oracle Ampere |
| Cache | Redis 7 | Docker on Oracle Ampere |
| Message Bus | RabbitMQ 3 | Docker on Oracle Ampere |
| Reverse Proxy | Caddy | Docker on Oracle Ampere |

## Data Flow

1. **Import Worker** polls Edmonton Socrata APIs on configurable schedules
2. Raw data is validated, normalized, and stored in PostgreSQL/PostGIS staging tables
3. Spatial operations (ST_Contains, ST_DWithin) assign records to neighbourhoods
4. **Aggregation Worker** recalculates metrics, percentiles, and materialized views
5. Cache is invalidated; fresh data is available immediately
6. **API** serves public read endpoints with source freshness metadata
7. **Angular SPA** renders interactive maps, charts, and comparisons
8. **AI Summary Worker** (optional) generates plain-language summaries from aggregates only

## Design Decisions

See [decisions/](./decisions/) for Architecture Decision Records.

## Key Architectural Rules

- **No raw property records** leave the API. Assessments are always aggregated.
- **No exact 311 request locations** are exposed. Aggregated by neighbourhood and category.
- **No rankings.** The app never declares a neighbourhood "best," "worst," "safe," or "unsafe."
- **AI is optional.** The app works fully without Gemini. Deterministic fallback.
- **Every data point** carries source attribution and freshness timestamp.
- **Maps are an enhancement, not a replacement.** All data is accessible without the map.
