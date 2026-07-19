# YEG Neighbourhood Lens

**Know the neighbourhood before you make the move.**

YEG Neighbourhood Lens helps people understand Edmonton neighbourhoods before renting, buying, or moving. It aggregates City of Edmonton open data — parks, transit, property assessments, development, construction, and community services — into clear, visually rich neighbourhood profiles.

> YEG Neighbourhood Lens is an independent project and is not affiliated with or endorsed by the City of Edmonton. Information is provided for general research purposes and should be verified with official sources before making housing decisions.

---

## Project Status

Active development. The repository includes:

- Angular frontend for exploring and comparing Edmonton neighbourhoods
- ASP.NET Core API with EF Core migrations
- Background worker for importing and aggregating City of Edmonton open data
- Local Aspire orchestration for PostgreSQL/PostGIS, Redis, RabbitMQ, API, worker, and web
- Docker-based production deployment assets

---

## Architecture

```
Angular 22 SPA → Caddy → ASP.NET Core 10 API → PostgreSQL 16 + PostGIS
                                  ↕                      ↕
                               Redis 7            RabbitMQ 3
                                                       ↕
                                        .NET Background Worker
                                                       ↕
                                           Edmonton Socrata API
                                                       ↓
                                              Gemini API (optional)
```

**Stack:** Angular 22 · TypeScript · .NET 10 · EF Core · PostgreSQL · PostGIS · Redis · RabbitMQ · MapLibre GL · ECharts

---

## Quick Start

### Prerequisites

- Node.js 22.22.3+, 24.15.0+, or 26+
- .NET SDK 10.0
- Docker + Docker Compose

### 1. Clone and install

```bash
git clone <repo-url>
cd yeg-neighbourhood-lens

npm --prefix apps/web install --include=dev
```

### 2. Configure local environment

The app runs without optional API keys. For AI summaries or Docker Compose deployment, copy the example file and fill in values. Aspire only needs the Gemini and feature flag values; Docker Compose also needs the infrastructure values.

```bash
cp .env.example .env
```

Do not commit `.env`; it is intentionally ignored.

### 3. Start the local stack

```bash
dotnet run --project apps/apphost/YegLens.AppHost.csproj
```

Aspire prints a dashboard URL. The API applies migrations on startup, seeds the data source registry, and the worker imports data in the background.

Open http://localhost:4200 after the web resource is running.

---

## Project Structure

```
yeg-neighbourhood-lens/
  apps/
    web/                  # Angular 22 SPA
    api/                  # ASP.NET Core Web API
    worker/               # Background import/aggregation worker
  src/
    YegLens.Domain/       # Domain entities, value objects
    YegLens.Application/  # Application services, DTOs
    YegLens.Infrastructure/ # EF Core, Redis, RabbitMQ, Socrata
    YegLens.Contracts/    # Shared API contracts
  tests/
    YegLens.UnitTests/
    YegLens.IntegrationTests/
    YegLens.ArchitectureTests/
    YegLens.DataQualityTests/
    e2e/                  # Playwright
  deployment/
    docker/               # Dockerfiles
    caddy/                # Caddy reverse proxy
    scripts/              # Backup, restore, deploy
  docs/
    architecture/         # C4 diagrams, ADRs
    data/                 # Dataset inventory
```

---

## Data Sources

All data comes from the City of Edmonton Open Data Portal (Socrata). 14 datasets validated as of July 18, 2026:

| Dataset | ID | Updated |
|---------|-----|---------|
| Neighbourhoods | 65fr-66s6 | Jul 11, 2026 |
| Parks | gdd9-eqv9 | Jul 11, 2026 |
| Playgrounds | 9nqb-w48x | Jul 11, 2026 |
| Libraries | jn25-zspi | Jul 14, 2026 |
| Transit Stops | bubb-yjc9 | Apr 18, 2026 |
| Schools (EPSB) | 996c-239n | Apr 20, 2026 |
| Building Permits | 24uj-dj8v | Jul 18, 2026 |
| Development Permits | 2ccn-pwtu | Jul 18, 2026 |
| Traffic Disruptions | k4tx-5k8p | Jul 18, 2026 |
| 311 Requests | q7ua-agfg | Jul 18, 2026 |
| Current Assessments | q7d6-ambg | Jul 11, 2026 |
| Historical Assessments | qi6a-xuwt | Jan 12, 2026 |

Full dataset inventory: [docs/data/dataset-inventory.md](docs/data/dataset-inventory.md)

---

## Ethical Design

This application explicitly does NOT:
- Rank neighbourhoods as "best" or "worst"
- Use crime data or make safety claims
- Rank schools or guarantee attendance
- Make financial predictions or investment recommendations
- Use protected demographic characteristics
- Expose raw property records or personal information

These rules should guide product, data, and copy decisions throughout the project.

---

## Testing

```bash
# .NET
dotnet test

# Angular build
npm --prefix apps/web run build

# E2E (requires Playwright)
npx playwright test
```

---

## Deployment

Production deployment uses container images for the API, worker, and web frontend:

```bash
# Build images locally
docker build -f deployment/docker/Dockerfile.api -t yeglens-api .
docker build -f deployment/docker/Dockerfile.worker -t yeglens-worker .
docker build -f deployment/docker/Dockerfile.web -t yeglens-web .

# Deploy
docker compose -f docker-compose.production.yml up -d
```

Set `API_IMAGE`, `WORKER_IMAGE`, `WEB_IMAGE`, `SITE_HOST`, and required secrets in your deployment environment or `.env`.

---

## Environment Variables

Copy `.env.example` to `.env` and fill in values:

```bash
cp .env.example .env
```

Required for Docker Compose: `POSTGRES_PASSWORD`, `RABBITMQ_PASSWORD`  
Optional: `SOCRATA_APP_TOKEN`, `GEMINI_API_KEY`, `GEMINI_PRIMARY_MODEL_NAME`, `GEMINI_FALLBACK_MODEL_NAME`, `GEMINI_PREMIUM_MODEL_NAME` (app works without AI)

---

## License

MIT

---

## Acknowledgments

Built with data from the [City of Edmonton Open Data Portal](https://data.edmonton.ca/).  
Maps provided by [OpenFreeMap](https://openfreemap.org/) and [OpenStreetMap](https://www.openstreetmap.org/) contributors.
