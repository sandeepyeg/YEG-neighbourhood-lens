# System Architecture & Context

This document provides a comprehensive overview of the **YEG Neighbourhood Lens** system architecture, following the C4 Model approach for system visualization, along with detailed data flow pipelines.

---

## C4 Level 1: System Context

The System Context diagram shows how YEG Neighbourhood Lens interacts with users and external services (Edmonton Open Data and Gemini API).

```mermaid
C4Context
    title System Context — YEG Neighbourhood Lens

    Person(user, "Resident / Homebuyer / Renter", "Someone researching Edmonton neighbourhoods to find the best place to live.")

    System(yeglens, "YEG Neighbourhood Lens", "Aggregates, processes, and visualizes open data into neighbourhood profiles, comparisons, and custom preference matching.")

    System_Ext(socrata, "Edmonton Open Data (Socrata)", "External API providing geospatial and catalogued datasets (parks, transit, assessments, 311, schools, etc.).")
    System_Ext(gemini, "Gemini API", "Optional AI platform used to generate plain-language neighborhood summaries from aggregated facts.")

    Rel(user, yeglens, "Searches neighbourhoods, builds custom lenses, and compares profiles", "HTTPS")
    Rel(yeglens, socrata, "Fetches raw datasets (scheduled tasks / initial seed)", "HTTPS")
    Rel(yeglens, gemini, "Sends aggregated facts for summary generation", "HTTPS")

    UpdateLayoutConfig($c4ShapeInRow="2", $c4BoundaryInRow="1")
```

---

## C4 Level 2: Container Diagram

The Container diagram illustrates the high-level services (containers) that compose YEG Neighbourhood Lens, their responsibilities, and how they communicate with each other.

```mermaid
C4Container
    title Container Diagram — YEG Neighbourhood Lens

    Person(user, "User", "Resident, Homebuyer, or Renter seeking neighbourhood insights.")

    System_Boundary(yeglens_boundary, "YEG Neighbourhood Lens") {
        Container(proxy, "Reverse Proxy", "Caddy", "SSL termination, serves Angular static files, and routes /api/* requests to the backend API.")
        
        Container(web_app, "Angular SPA", "Angular 22, TypeScript", "Modern single-page application providing search, maps (MapLibre GL), chart data visualizations (ECharts), and personal fit inputs.")
        
        Container(api, "API Service", "ASP.NET Core 10 Web API", "Exposes REST endpoints for neighbourhood metadata, comparison computations, active notifications, and metrics.")
        
        Container(worker, "Background Import Worker", ".NET 10 BackgroundService", "Performs scheduled data imports, spatial geometry mappings, and computes metrics and percentiles.")
        
        ContainerDb(db, "Database", "PostgreSQL 16 + PostGIS", "Stores neighbourhood boundaries (MultiPolygons), amenity records, property assessments, and spatial indexes.")
        
        ContainerDb(cache, "Cache Store", "Redis 7", "Caches database-intensive queries (e.g. detailed statistics, map boundaries) and tracks import session lock tokens.")
        
        ContainerQueue(message_bus, "Message Bus", "RabbitMQ 3", "Orchestrates background tasks (e.g. triggering aggregation updates after new imports finish).")
    }

    System_Ext(socrata, "Edmonton Socrata Portal", "City of Edmonton API serving 12+ public datasets.")
    System_Ext(gemini, "Gemini API (Google)", "Large Language Model used to compile rich summaries from aggregated metrics.")

    Rel(user, proxy, "Interacts with", "HTTPS")
    Rel(proxy, web_app, "Serves static files", "HTTP")
    Rel(proxy, api, "Proxies /api/* requests", "HTTP (port 8080)")

    Rel(web_app, api, "Fetches profiles and comparisons", "HTTP/JSON")

    Rel(api, db, "Reads metrics and aggregates", "EF Core / Npgsql")
    Rel(api, cache, "Reads/writes cached pages", "Redis Protocol")
    Rel(api, message_bus, "Triggers manual import runs", "AMQP")
    Rel(api, gemini, "Requests plain-language summaries", "HTTPS (optional)")

    Rel(worker, socrata, "Polls data packages on cron schedules", "HTTPS")
    Rel(worker, db, "Persists raw data, executes spatial joins & percentiles", "EF Core / Npgsql")
    Rel(worker, cache, "Invalidates cache after new aggregation runs", "Redis Protocol")
    Rel(worker, message_bus, "Listens for import commands & publishes task status", "AMQP")
```

---

## Data Pipeline Architecture

The import, spatial processing, and aggregation pipeline processes millions of public records into localized neighborhood metrics.

```mermaid
graph TD
    %% Dataset Extraction
    subgraph Socrata API ["City of Edmonton (Socrata API)"]
        RawData["Raw Datasets (JSON/GeoJSON)"]
    end

    %% Ingestion
    subgraph Ingestion ["Ingestion & Normalization (Background Worker)"]
        BaseImporter["BaseImporter (Paging & Rate Limiting)"]
        Validate["Validate & Parse Fields"]
        RawDB["Save to PostgreSQL Staging Tables"]
    end

    RawData -->|HTTPS GetRowsAsync| BaseImporter
    BaseImporter --> Validate
    Validate --> RawDB

    %% Spatial & Aggregation
    subgraph Processing ["Spatial Assignment & Metric Aggregation"]
        SpatialQuery["PostGIS Spatial Match<br>(ST_Contains / ST_DWithin)"]
        GeomDB["Associate with Neighbourhood Geometry"]
        AggService["AggregationService<br>(Sum / Average / Density per Sq Km)"]
        PercentileCalc["Calculate Global Percentiles (0-100)"]
    end

    RawDB --> SpatialQuery
    SpatialQuery --> GeomDB
    GeomDB --> AggService
    AggService --> PercentileCalc

    %% Serving Layer
    subgraph Serving ["Serving Layer"]
        DBStore[("PostgreSQL Production Tables")]
        CacheInvalidation["Invalidate Cache Keys"]
        RedisCache[("Redis Cache Store")]
        WebApi["ASP.NET Core API Service"]
        GeminiSummarizer["Gemini / Deterministic Summary"]
        AngularUI["Angular SPA (Map & Charts)"]
    end

    PercentileCalc --> DBStore
    DBStore -->|Success Event| CacheInvalidation
    CacheInvalidation -->|Flush| RedisCache
    WebApi -->|Query Check| RedisCache
    WebApi -->|Fallback| DBStore
    WebApi --> GeminiSummarizer
    WebApi -->|JSON API| AngularUI
```

### 1. Ingestion Pipeline
* **Rate-limiting & Paging:** The `BaseImporter` handles Socrata API rate limits and fetches data in chunks of 5,000 to 10,000 records.
* **Development Limit Checks:** In Development mode, imports are throttled to a few pages to guarantee fast database seeding.

### 2. Spatial Mapping (PostGIS)
* Amenities, schools, transit stops, and trees have point geometries.
* The system matches points to neighborhoods using PostGIS spatial functions:
  ```sql
  SELECT n."Id" 
  FROM "Neighbourhoods" n 
  WHERE ST_Contains(n."Geometry", ST_SetSRID(ST_Point(longitude, latitude), 4326))
  ```
* Street networks, trails, and closures are mapped via distance thresholds (`ST_DWithin`).

### 3. Aggregation & Percentiles
* Raw figures (e.g. tree count: 1,420) are normalized into readable metrics (e.g. 350 trees/km²).
* `AggregationService` calculates percentiles across all Edmonton neighbourhoods. This lets the user see if a metric is "High" (90th percentile) or "Low" relative to the rest of the city.

### 4. Cache & AI Summary
* Aggregated metrics are cached in Redis. The cache is automatically invalidated when a new import batch completes successfully.
* The API passes these aggregated values to the AI summarizer.
* If `GEMINI_API_KEY` is not provided, the API falls back to the `DeterministicNeighbourhoodSummaryGenerator` to construct structured summaries using code rules.

---

## Architectural Principles & Constraints

1. **Privacy-First Data Protection:**
   * **No personal assessment info:** Home valuations are aggregated into neighbourhood-level medians. Individual addresses and valuations are never stored or exposed.
   * **No exact 311 markers:** 311 requests are aggregated by category and neighbourhood to prevent tracking individual reports to exact addresses.
2. **Rank-Free Design:**
   * The application does not score safety or label areas as "bad" or "good".
   * Focuses on objective metrics (transit density, tree canopy, playground access) and lets users decide what parameters fit their lifestyle.
3. **Resilient AI Usage:**
   * The application must remain fully functional if the Gemini API is offline or quotas are exhausted.
   * Prompts are generated from structured metric aggregates only—no raw or user-provided parameters are sent to external LLMs.

