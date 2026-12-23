# 🗺️ YEG Neighbourhood Lens

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Node.js Version](https://img.shields.io/badge/Node.js-22.x%20%7C%2024.x%20%7C%2026.x-green)](https://nodejs.org/)
[![Angular](https://img.shields.io/badge/Angular-22-dd0031.svg)](https://angular.dev/)
[![.NET Core](https://img.shields.io/badge/.NET-10.0-512bd4.svg)](https://dotnet.microsoft.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16%2B-336791.svg)](https://www.postgresql.org/)
[![PostGIS](https://img.shields.io/badge/PostGIS-3.4-002f5c.svg)](https://postgis.net/)
[![Redis](https://img.shields.io/badge/Redis-7-dc382d.svg)](https://redis.io/)
[![RabbitMQ](https://img.shields.io/badge/RabbitMQ-3-ff6600.svg)](https://www.rabbitmq.com/)

> **Know the neighbourhood before you make the move.**
>
> YEG Neighbourhood Lens is a modern web application designed to help prospective renters, homebuyers, and residents explore and compare Edmonton neighbourhoods. By aggregating public data from the City of Edmonton Open Data Portal, it provides objective, metric-driven neighbourhood profiles, spatial analytics, and custom lifestyle fit matching.

*Note: YEG Neighbourhood Lens is an independent open-source project and is not affiliated with, sponsored by, or endorsed by the City of Edmonton.*

---

## 🚀 Key Features

* **Interactive Map Viewer (MapLibre GL):** Browse Edmonton neighbourhoods visually, color-coded by custom suitability scoring.
* **Personal Fit Builder:** Personalize metric priorities (e.g., proximity to transit, parks, off-leash areas, playgrounds) to calculate custom suitability percentiles.
* **Historical Housing Trends:** View aggregated property valuation histories and development permit metrics represented in interactive charts (powered by Apache ECharts).
* **AI-Generated Summaries:** Get structured plain-language neighbourhood overviews compiled by Gemini AI from aggregate statistics, with a robust fallback to rule-based deterministic summaries.
* **Background Data Harvesting:** Background workers continuously pull, validate, and page through City data, associating coordinate points with neighbourhood boundaries using PostGIS spatial indexes.
* **Local Orchestration:** Seamless developer experience powered by `.NET Aspire`, managing PostgreSQL, Redis, RabbitMQ, background workers, and frontends in one execution.

---

## 🏛️ System Architecture

The monorepo uses a decoupled architecture connecting C# services with an Angular single-page frontend.

```
                  ┌──────────────────────────────────────────────┐
                  │              Angular 22 SPA                  │
                  └──────────────────────┬───────────────────────┘
                                         │
                                       HTTPS
                                         │
                                         ▼
                  ┌──────────────────────────────────────────────┐
                  │                 Caddy Proxy                  │
                  └──────────────────────┬───────────────────────┘
                                         │
                                       /api/*
                                         │
                                         ▼
                  ┌──────────────────────────────────────────────┐
                  │            ASP.NET Core 10 API               │
                  └──────┬───────────────┬───────────────┬───────┘
                         │               │               │
                      EF Core          Redis           AMQP
                         │            (Caching)          │
                         ▼               │               ▼
  ┌──────────────────────────┐           │        ┌──────────────┐
  │ PostgreSQL 16 + PostGIS  │◄──────────┼───────►│  RabbitMQ 3  │
  └──────────────────────────┘           │        └──────┬───────┘
                         ▲               │               │
                      EF Core            │             AMQP
                         │               │               │
                         └───────────────┼───────────────┘
                                         │
                                         ▼
                  ┌──────────────────────────────────────────────┐
                  │        .NET 10 Background Worker             │
                  └──────────────────────┬───────────────────────┘
                                         │
                                     HTTPS Poll
                                         │
                                         ▼
                  ┌──────────────────────────────────────────────┐
                  │         Edmonton Socrata Open API            │
                  └──────────────────────────────────────────────┘
```

A detailed explanation of data ingestion pipelines and C4 Model diagrams is available in the [Architecture Specification Documentation](docs/architecture/system-context.md).

---

## 📁 Project Structure

```
yeg-neighbourhood-lens/
  ├── apps/
  │   ├── web/                    # Angular 22 SPA client application
  │   ├── api/                    # ASP.NET Core 10 Web API service
  │   ├── worker/                 # Background task runner & data importer
  │   └── apphost/                # .NET Aspire orchestration host
  ├── src/
  │   ├── YegLens.Domain/         # Core entities & aggregate boundaries
  │   ├── YegLens.Application/    # Use cases, interfaces, & business logic
  │   ├── YegLens.Infrastructure/ # Database context, caching, RabbitMQ, Socrata client
  │   └── YegLens.Contracts/      # Shared API request/response DTOs
  ├── tests/
  │   ├── YegLens.UnitTests/      # Logic, scoring, & parsing tests
  │   ├── YegLens.IntegrationTests/ # Endpoint contract & EF Core integration tests
  │   ├── YegLens.ArchitectureTests/# Placeholder project (no tests; not a validation gate)
  │   ├── YegLens.DataQualityTests/ # Raw data ingestion sanity tests
  │   └── e2e/                    # Playwright end-to-end integration tests
  └── deployment/
      ├── docker/                 # Container definition assets
      ├── caddy/                  # Caddy reverse proxy configuration
      └── scripts/                # Database backup & restore utilities
```

---

## 🛠️ Getting Started

### Prerequisites

To build and run the complete stack locally, you need:
* **Node.js:** `^22.22.3 || ^24.15.0 || >=26.0.0`
* **.NET SDK:** `10.0` or higher
* **Docker:** + Docker Compose

### 1. Clone & Install Dependencies

```bash
git clone https://github.com/your-username/yeg-neighbourhood-lens.git
cd yeg-neighbourhood-lens
npm --prefix apps/web install --include=dev
```

### 2. Configure Local Settings

The application runs out of the box using default developer profiles. If you wish to configure optional credentials, copy the example environment file:

```bash
cp .env.example .env
```

*Note: `.env` is gitignored and will never be committed to repository history.*

#### Configuration Options

| Key | Description | Default |
|-----|-------------|---------|
| `POSTGRES_PASSWORD` | PostgreSQL superuser password | `change_me_in_production` |
| `RABBITMQ_PASSWORD` | RabbitMQ administration password | `change_me_in_production` |
| `SOCRATA_APP_TOKEN` | Socrata API token (prevents client throttling) | `""` (Optional) |
| `GEMINI_API_KEY` | Google Gemini API credential for AI summaries | `""` (Optional) |
| `ENABLE_AI_SUMMARIES`| Toggles Gemini API summary generation | `false` |
| `LIMIT_DEV_IMPORTS` | Throttles background import page count to speed up dev seeding | `true` |

### 3. Run the Application

Start the local development stack via .NET Aspire orchestration:

```bash
dotnet run --project apps/apphost/YegLens.AppHost.csproj
```

* Aspire automatically spins up local Docker containers for **PostgreSQL/PostGIS**, **Redis**, and **RabbitMQ**.
* Database migrations apply automatically on startup.
* The Background Worker triggers initial dataset ingestion in the background.
* Open the **Aspire Dashboard** URL printed in your console to monitor container statuses, console logs, and endpoint metrics.
* Open [http://localhost:4200](http://localhost:4200) to view the client application in your browser.

---

## 🧪 Testing and Verification

### .NET Backend Tests
The integration suite includes relational dog-breed rollback tests that require a disposable PostGIS 16 PostgreSQL database named exactly `yeg_relational_test` (the tests refuse any other database name). Start one with Docker, set `YEG_RELATIONAL_TEST_DB`, then run unit, integration, and data quality tests:
```bash
docker run --rm -d --name yeg-relational-test \
  -e POSTGRES_USER=yeg_test -e POSTGRES_PASSWORD=yeg_test_password -e POSTGRES_DB=yeg_relational_test \
  -p 55432:5432 postgis/postgis:16-3.4
# PowerShell: $env:YEG_RELATIONAL_TEST_DB = "Host=127.0.0.1;Port=55432;Database=yeg_relational_test;Username=yeg_test;Password=yeg_test_password"
export YEG_RELATIONAL_TEST_DB="Host=127.0.0.1;Port=55432;Database=yeg_relational_test;Username=yeg_test;Password=yeg_test_password"
dotnet test
```

> The `tests/YegLens.ArchitectureTests` project currently contains no tests. Architecture validation is unavailable in this repository, and CI does not report an architecture check as passed.

### Front-End Compilation Check
```bash
npm --prefix apps/web run build
```

### End-to-End Tests
Ensure Playwright dependencies are installed, then run smoke tests:
```bash
npx playwright install
npx playwright test
```

### Database Backup & Restore Verification
Verify that automated cron backups are fully recoverable:
```bash
export POSTGRES_PASSWORD=your_password
./tests/verify_backup_restore.sh
```

### CI, live-data checks and deployment

- `.github/workflows/ci.yml` runs on pull requests and pushes to `main`. It runs the .NET unit, data-quality and integration tests (with a disposable PostGIS service for the relational rollback tests), the Angular production build, deterministic tests for the metadata and dog-breed contract checkers, and the three Docker image builds. Architecture validation is not included because the architecture test project has no tests.
- `.github/workflows/live-data-contract.yml` runs weekly and on manual dispatch. It calls `scripts/check_socrata_metadata.py`, which checks dataset metadata availability and reports the current schemas for 13 datasets; it exits non-zero for HTTP errors, timeouts, malformed JSON or missing metadata, but it does not compare columns or types against an importer contract. A separate focused step runs `scripts/check_dog_breed_contract.py`, which verifies the `breed`/`count_o_objectid` columns and types and that sample dog-breed counts parse as non-negative integers. Other importers do not yet have schema-drift contract checks.
- The current deployment is the home-server Docker Compose stack (`docker-compose.prod.yml`). The Oracle Cloud deployment workflow (`.github/workflows/deploy-oracle.yml`) keeps its existing tag/manual triggers and is independent of pull-request CI.
- Worker imports: by default `ImportWorker` runs all due enabled sources on startup and every five minutes, then rebuilds aggregates after successful imports (including AI summaries when `FeatureFlags:EnableAiSummaries` is configured). For a bounded narrow maintenance import, set `Worker:AutomaticImportsEnabled=false` (`Worker__AutomaticImportsEnabled=false` in Compose) to pause **only** automatic startup and scheduled imports. This gate does **not** block the command consumer: `ImportCommandConsumer` still processes any queued or requested `ImportDatasetRequested`, `ImportAllDatasetsRequested` or `AggregationRebuildRequested` message, and the existing DataSources endpoints can publish those commands. Before a targeted import, inspect the `yeglens.import.commands` RabbitMQ queue (`messages_ready`, `messages_unacknowledged`), confirm no other command is pending/in flight, coordinate concurrent triggers and do not purge legitimate queued messages. A single `ImportDatasetRequested` for one key runs only that dataset through `ImportOrchestrator.RunImportAsync(key)` without triggering aggregation; `ImportAllDatasetsRequested` and `AggregationRebuildRequested` still run their normal all-import/rebuild behavior. Restore normal scheduling explicitly within the maintenance window by recreating the worker with the original configuration (no gate); that normal startup/scheduled loop will import then-due sources and rebuild aggregates/AI summaries as designed.

---

## ⚖️ Ethical Design & Privacy Constraints

This project is built around strict data guidelines to prevent common biases found in real estate aggregation platforms:

1. **No Neighbourhood Rankings:** We do not publish rankings labeling neighbourhoods as "best" or "worst". Custom preference lens values are unique to each browser session.
2. **Safety Privacy & Decoupling:** We do not pull, display, or aggregate criminal record maps, preventing crime-related demographic bias.
3. **No Private Real Estate Data:** Valuation datasets are median calculations aggregated by the City. Individual property addresses or valuations are not displayed or queried.
4. **Transparent Data Source Tracking:** Every metric displayed includes detailed data freshness indicators and references back to the original Edmonton open dataset.

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🤝 Acknowledgments

* Geospatial boundaries and indicators sourced from the **[City of Edmonton Open Data Portal](https://data.edmonton.ca/)**.
* Base maps rendered using open coordinates from **[OpenFreeMap](https://openfreemap.org/)** and **[OpenStreetMap](https://www.openstreetmap.org/)** contributors.

