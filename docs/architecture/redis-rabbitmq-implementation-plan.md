# Redis and RabbitMQ Implementation Plan

This document is a handoff plan for implementing Redis and RabbitMQ in **YEG Neighbourhood Lens** in a careful, portfolio-quality way. The goal is not to add infrastructure for show. The goal is to make each tool solve a clear problem, be observable in demos, and remain understandable for future maintainers.

## Current State

Redis and RabbitMQ are already part of the local and production architecture:

- Aspire registers Redis and RabbitMQ in `apps/apphost/Program.cs`.
- API and worker DI register `ICacheService` and `IMessageBus`.
- `RedisCacheService` implements basic get, set, and wildcard invalidation.
- `RabbitMqMessageBus` publishes events to the `yeglens.events` topic exchange.
- Importers and aggregation publish events such as `DatasetImportCompleted`, `DatasetImportFailed`, and `NeighbourhoodMetricsChanged`.

However, the inspected code currently has two gaps:

- Redis is wired into DI but API workflows do not meaningfully call it.
- RabbitMQ publishes events, but no in-repo queue binding or consumer handles those events.

This plan closes those gaps with realistic caching, cache invalidation, background command processing, and visible operational behavior.

## Design Goals

1. Use Redis for repeat-read API data that is expensive enough to justify caching.
2. Use RabbitMQ for asynchronous workflow coordination between API and worker.
3. Keep PostgreSQL as the source of truth.
4. Keep the app correct if Redis or RabbitMQ is temporarily unavailable.
5. Make the behavior easy to explain in a portfolio presentation.
6. Add tests and logs so the feature is demonstrable, not invisible.

## Non-Goals

- Do not move primary data storage into Redis.
- Do not use RabbitMQ for simple in-process method calls.
- Do not cache personalized POST responses unless the cache key is explicit, bounded, and safe.
- Do not add a complex distributed saga framework.
- Do not require Redis/RabbitMQ for integration tests unless the test explicitly targets those integrations.

## Target Architecture

Redis should sit in the API read path:

```text
Angular SPA -> API -> Redis lookup -> PostgreSQL fallback -> Redis write-through -> response
```

RabbitMQ should sit between API commands, worker jobs, and cache invalidation:

```text
API manual import request -> RabbitMQ command queue -> Worker consumer -> Import/Aggregation
Worker import success -> RabbitMQ event -> Cache invalidation consumer -> Redis delete
Worker metric change -> RabbitMQ event -> Cache invalidation consumer -> Redis delete
```

## Implementation Phases

Complete these phases in order. Each phase should be small enough to review independently.

## Phase 1: Make Cache Usage Explicit and Safe

### 1.1 Add a cache helper abstraction

Create a small helper in `src/YegLens.Application/Interfaces` or `src/YegLens.Infrastructure/Caching`:

- Name suggestion: `ICacheAsideService`.
- Responsibility: centralize cache-aside behavior so controllers do not repeat get/fallback/set logic.
- Behavior:
  - Try `ICacheService.GetAsync<T>(key)`.
  - On hit, return cached value and mark metadata/log as cache hit.
  - On miss, execute fallback query.
  - Store fallback result using `SetAsync`.
  - If Redis throws, log warning and return fallback query result.

Suggested public shape:

```csharp
public interface ICacheAsideService
{
    Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);
}
```

### 1.2 Harden `RedisCacheService`

Update `RedisCacheService` so failures are controlled:

- Use async Redis APIs only.
- Respect `CancellationToken` where StackExchange.Redis supports it indirectly by avoiding long blocking work.
- Add logging for failed cache reads/writes/invalidation.
- Avoid throwing cache failures into API endpoints unless startup connection creation itself is explicitly meant to fail fast.

Recommended improvement:

- Do not connect to Redis synchronously in the constructor if it causes startup fragility.
- Prefer registering `IConnectionMultiplexer` once in DI, then pass it into `RedisCacheService`.
- Use `ConfigurationOptions` with:
  - `AbortOnConnectFail = false`
  - a short connect timeout for local demo friendliness
  - a service name/client name such as `yeglens-api` or `yeglens-worker`

### 1.3 Add cache metadata

For demo visibility, expose cache behavior without changing every DTO:

- Add response header `X-YegLens-Cache: HIT` or `MISS` for cached endpoints.
- Keep this header internal/development-safe; it is fine for this portfolio project.
- Alternatively, add metadata entry in existing `ResponseMetadata` only where convenient.

## Phase 2: Cache High-Value API Reads

Start with endpoints where data is read often, generated from multiple DB queries, or geospatially expensive.

### 2.1 Cache neighbourhood list and search

Targets:

- `GET /api/v1/neighbourhoods`
- `GET /api/v1/neighbourhoods/search?q=...`

Suggested keys:

- `neighbourhood:list:v1`
- `neighbourhood:search:{normalized-query}:v1`

Suggested TTLs:

- List: 6 hours.
- Search: 30 minutes.

Invalidation:

- Delete `neighbourhood:list:*` and `neighbourhood:search:*` after neighbourhood import succeeds.

### 2.2 Cache neighbourhood detail and section endpoints

Targets:

- `GET /api/v1/neighbourhoods/{slug}`
- `GET /api/v1/neighbourhoods/{slug}/overview`
- `GET /api/v1/neighbourhoods/{slug}/recreation`
- `GET /api/v1/neighbourhoods/{slug}/community`
- `GET /api/v1/neighbourhoods/{slug}/family-amenities`
- `GET /api/v1/neighbourhoods/{slug}/transit`
- `GET /api/v1/neighbourhoods/{slug}/cycling`
- `GET /api/v1/neighbourhoods/{slug}/green-space`
- `GET /api/v1/neighbourhoods/{slug}/accessibility`
- `GET /api/v1/neighbourhoods/{slug}/winter`
- `GET /api/v1/neighbourhoods/{slug}/pets`

Suggested keys:

- `neighbourhood:{slug}:detail:v{metricsVersion}`
- `neighbourhood:{slug}:section:{section-name}:v{metricsVersion}`

Important:

- Include `MetricsVersion` in keys when possible.
- If the endpoint loads the version from DB before caching, use a two-step key:
  - First fetch lightweight neighbourhood id/version.
  - Then cache the heavier response under a versioned key.
- If version lookup complicates the first pass, use slug-only keys and rely on invalidation. Add a TODO to migrate to versioned keys later.

Suggested TTL:

- 2 to 6 hours.

Invalidation:

- On `NeighbourhoodMetricsChanged`, delete:
  - `neighbourhood:{slug}:detail:*`
  - `neighbourhood:{slug}:section:*`
- If only the event has `NeighbourhoodId`, the invalidation handler should resolve the slug from PostgreSQL before deleting slug-based keys.

### 2.3 Cache map GeoJSON endpoints

Targets:

- `GET /api/v1/map/neighbourhoods`
- `GET /api/v1/map/recreation`
- `GET /api/v1/map/community-halls`
- `GET /api/v1/map/family-amenities`
- `GET /api/v1/map/bike-routes`
- `GET /api/v1/map/trees`
- `GET /api/v1/map/washrooms`
- `GET /api/v1/map/off-leash-areas`
- `GET /api/v1/map/live-notices`

Suggested keys:

- `map:neighbourhoods:v1`
- `map:{layer}:bbox:{rounded-minLng}:{rounded-minLat}:{rounded-maxLng}:{rounded-maxLat}:v1`
- `map:{layer}:all:v1` when no bbox is supplied

Important:

- Normalize and round bbox values before building keys. Recommended: 4 decimal places.
- Do not cache arbitrary unrounded bbox keys; that will create near-infinite key cardinality.
- For the `trees` endpoint, cache bounded bbox results and avoid caching large all-city responses unless response size is acceptable.

Suggested TTLs:

- Neighbourhood boundaries: 24 hours.
- Static amenities: 6 hours.
- Trees: 6 hours for bbox responses.
- Live notices: 1 to 5 minutes.

Invalidation:

- Dataset imports should invalidate only impacted map layers.
- Examples:
  - `parks`, `playgrounds`, `spray_parks`, `sports_fields`, `tennis_courts`, `outdoor_pools`, `recreation_facilities` -> `map:recreation:*` or relevant layer.
  - `bike_routes` -> `map:bike-routes:*`
  - `city_trees` -> `map:trees:*`
  - `facility_notifications`, `trail_closures` -> `map:live-notices:*`

### 2.4 Cache data source freshness

Targets:

- `GET /api/v1/data-sources`
- `GET /api/v1/data-sources/freshness`

Suggested keys:

- `data-sources:list:v1`
- `data:freshness:v1`

Suggested TTL:

- 1 to 5 minutes.

Invalidation:

- Delete after any import completed or failed event because statuses and timestamps changed.

## Phase 3: Replace Publish-Only RabbitMQ With Real Consumers

### 3.1 Extend messaging interfaces

The current `IMessageBus` only has `PublishAsync<T>`. Add consumer support without making controllers know RabbitMQ details.

Suggested interface:

```csharp
public interface IMessageBus
{
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default);

    Task SubscribeAsync<T>(
        string queueName,
        string routingKey,
        Func<T, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default);
}
```

Implementation requirements:

- Declare durable topic exchange `yeglens.events`.
- Declare durable queues.
- Bind queues to routing keys.
- Use manual acknowledgements.
- Ack only after handler success.
- Nack with requeue for transient failures.
- Reject or dead-letter poison messages after a limited retry strategy.

### 3.2 Add a background RabbitMQ consumer service

Create worker-hosted services under `apps/worker` or infrastructure-hosted services under `src/YegLens.Infrastructure/Messaging`.

Suggested services:

- `ImportCommandConsumer`
- `CacheInvalidationConsumer`
- `SummaryGenerationConsumer` only if summaries become async.

Register consumers in `apps/worker/Program.cs`.

### 3.3 Add command events

Add records in `src/YegLens.Domain/Events/DomainEvents.cs`:

```csharp
public record ImportDatasetRequested(
    string DatasetKey,
    Guid RequestedBy,
    DateTime RequestedUtc,
    Guid CorrelationId);

public record ImportAllDatasetsRequested(
    Guid RequestedBy,
    DateTime RequestedUtc,
    Guid CorrelationId);

public record AggregationRebuildRequested(
    bool GenerateSummaries,
    DateTime RequestedUtc,
    Guid CorrelationId);
```

If no real user identity exists yet, use `Guid.Empty` for `RequestedBy` and document it.

### 3.4 Add manual import API endpoints

Add a small admin/demo API surface to prove RabbitMQ value:

Suggested route:

- `POST /api/v1/data-sources/{key}/import`
- `POST /api/v1/data-sources/import-all`
- `POST /api/v1/data-sources/rebuild-aggregates`

Behavior:

- Validate the requested dataset exists and is enabled.
- Publish an `ImportDatasetRequested` or `ImportAllDatasetsRequested` command.
- Return `202 Accepted` with a correlation id.
- Do not run imports directly in the API process.

Response example:

```json
{
  "data": {
    "status": "Accepted",
    "correlationId": "01913f5f-..."
  },
  "metadata": {
    "generatedAtUtc": "2026-07-19T12:00:00Z",
    "warnings": []
  }
}
```

### 3.5 Consume import commands in the worker

The worker consumer should:

- Resolve the target `DataSource`.
- Reuse existing importer resolution logic.
- Run import inside a transaction.
- Publish existing `DatasetImportCompleted` or `DatasetImportFailed` events.
- Rebuild aggregates after successful imports where appropriate.
- Log correlation id, dataset key, record count, and duration.

Important implementation note:

- `ImportWorker.GetImporter` is currently private static. Extract importer resolution and import execution into an injectable service, for example:
  - `IImportOrchestrator`
  - `ImportOrchestrator`
- Both the scheduled worker and RabbitMQ consumer should call this shared service.
- This avoids duplicate import logic.

## Phase 4: Event-Driven Cache Invalidation

### 4.1 Create a cache invalidation policy

Add a focused service:

```csharp
public interface ICacheInvalidationPolicy
{
    Task<IReadOnlyList<string>> GetPatternsForDatasetAsync(
        Guid dataSourceId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetPatternsForNeighbourhoodAsync(
        Guid neighbourhoodId,
        CancellationToken cancellationToken);
}
```

Responsibilities:

- Map dataset keys to cache key patterns.
- Resolve `DataSourceId` to dataset key.
- Resolve `NeighbourhoodId` to slug.
- Keep invalidation rules out of controllers.

### 4.2 Consume import and metric events

The `CacheInvalidationConsumer` should subscribe to:

- `DatasetImportCompleted`
- `DatasetImportFailed`
- `NeighbourhoodMetricsChanged`
- `CacheInvalidationRequested`

Behavior:

- For `DatasetImportCompleted`, delete dataset-specific keys and `data:*` status keys.
- For `DatasetImportFailed`, delete `data:*` status keys only.
- For `NeighbourhoodMetricsChanged`, delete detail and section keys for that neighbourhood.
- For `CacheInvalidationRequested`, delete the requested pattern after validating the pattern is allowed.

Suggested allowed prefix list:

- `neighbourhood:`
- `map:`
- `data:`
- `data-sources:`

Do not allow arbitrary Redis wildcard deletion from untrusted input.

### 4.3 Consider direct invalidation fallback

Because this is a demo app, resilience matters more than strict purity:

- The worker can publish invalidation events through RabbitMQ.
- If RabbitMQ publishing fails after a successful import, log an error.
- Optionally, call `ICacheService.InvalidateAsync` directly as a fallback inside the worker.

This keeps the demo from showing stale data just because the broker is unavailable.

## Phase 5: Reliability and Operational Polish

### 5.1 RabbitMQ queue design

Use a small number of durable queues:

| Queue | Routing keys | Consumer | Purpose |
| --- | --- | --- | --- |
| `yeglens.import.commands` | `ImportDatasetRequested`, `ImportAllDatasetsRequested`, `AggregationRebuildRequested` | worker | Runs manual background work requested by API |
| `yeglens.cache.invalidation` | `DatasetImportCompleted`, `DatasetImportFailed`, `NeighbourhoodMetricsChanged`, `CacheInvalidationRequested` | worker or API | Deletes stale Redis keys |
| `yeglens.deadletter` | failed messages | none initially | Inspect poison messages in RabbitMQ UI |

Use the existing exchange name `yeglens.events`.

For a portfolio demo, the RabbitMQ Management UI should show:

- exchange `yeglens.events`
- queues above
- bindings
- messages published during manual import
- consumers attached while worker is running

### 5.2 Message envelope

Optional but recommended after basic consumers work:

```csharp
public record MessageEnvelope<T>(
    Guid MessageId,
    Guid CorrelationId,
    string MessageType,
    DateTime PublishedUtc,
    T Payload);
```

Benefits:

- Easier logs.
- Easier demo explanation.
- Avoids relying only on AMQP properties.

Keep this optional for the first pass so implementation does not stall.

### 5.3 Idempotency

Add light idempotency where it matters:

- Manual import commands should be safe if delivered twice.
- Do not run two imports for the same dataset at the same time.
- Use Redis lock keys for short-lived import locks:
  - `lock:import:{datasetKey}`
  - TTL: 30 to 60 minutes depending on import size.
- Acquire lock with Redis `StringSet` using `When.NotExists`.
- Release lock only if the stored token matches the owner token.

If implementing distributed locks feels too large, start with an in-process `SemaphoreSlim` keyed by dataset, then add Redis locks in a later PR.

### 5.4 Observability

Add structured logs:

- Cache hit/miss:
  - endpoint
  - key
  - duration
- Cache invalidation:
  - event type
  - pattern
  - deleted key count if available
- RabbitMQ publish:
  - message type
  - routing key
  - correlation id
- RabbitMQ consume:
  - queue
  - message type
  - correlation id
  - ack/nack outcome
- Import command:
  - dataset key
  - result
  - record count
  - duration

Do not log full GeoJSON payloads or large DTOs.

### 5.5 Health checks

Add or verify health checks for:

- Redis connection.
- RabbitMQ connection.
- PostgreSQL connection.

Expose health status through the existing API health route if one exists, or add:

- `GET /health/live`
- `GET /health/ready`

`live` should not fail just because Redis/RabbitMQ is down.
`ready` may report degraded/unhealthy when Redis or RabbitMQ is unavailable.

## Phase 6: Tests

### Unit tests

Add tests for:

- Cache key normalization.
- Bbox rounding.
- Cache-aside hit uses cached value and does not call factory.
- Cache-aside miss calls factory and writes cache.
- Cache failure falls back to factory.
- Invalidation policy maps dataset keys to expected patterns.
- Unknown invalidation pattern is rejected.

### Integration tests

Add focused integration tests without requiring every endpoint to use real Redis:

- Use fake `ICacheService` for API endpoint tests.
- Verify `GET /api/v1/neighbourhoods` caches result after first call.
- Verify `POST /api/v1/data-sources/{key}/import` publishes `ImportDatasetRequested` and returns `202`.
- Verify cache invalidation consumer deletes expected fake cache keys.

If local test infrastructure supports containers, add optional Redis/RabbitMQ integration tests under a separate category:

- `dotnet test --filter Category=Infrastructure`

Do not make normal `dotnet test` slow or flaky.

### Manual demo checklist

1. Start the stack:

   ```bash
   dotnet run --project apps/apphost/YegLens.AppHost.csproj
   ```

2. Open Aspire Dashboard and confirm PostgreSQL, Redis, RabbitMQ, API, worker, and web are healthy.

3. Call a cached endpoint twice:

   ```bash
   curl -i http://localhost:PORT/api/v1/neighbourhoods
   curl -i http://localhost:PORT/api/v1/neighbourhoods
   ```

   Expected:

   - First response has `X-YegLens-Cache: MISS`.
   - Second response has `X-YegLens-Cache: HIT`.
   - Redis shows matching key.

4. Trigger manual import:

   ```bash
   curl -i -X POST http://localhost:PORT/api/v1/data-sources/parks/import
   ```

   Expected:

   - API returns `202 Accepted`.
   - RabbitMQ UI shows command message flow.
   - Worker logs command consumption.
   - Import completion event is published.
   - Cache invalidation consumer deletes related keys.

5. Refresh the web app and confirm data still loads normally.

## Recommended File-Level Work Plan

Use this order for implementation:

1. `src/YegLens.Application/Interfaces/ICacheAsideService.cs`
2. `src/YegLens.Infrastructure/Caching/CacheAsideService.cs`
3. `src/YegLens.Infrastructure/Caching/RedisCacheService.cs`
4. `apps/api/Program.cs`
5. `apps/worker/Program.cs`
6. `apps/api/Controllers/NeighbourhoodsController.cs`
7. `apps/api/Controllers/MapController.cs`
8. `apps/api/Controllers/DataSourcesController.cs`
9. `src/YegLens.Domain/Events/DomainEvents.cs`
10. `src/YegLens.Application/Interfaces/IMessageBus.cs`
11. `src/YegLens.Infrastructure/Messaging/RabbitMqMessageBus.cs`
12. `apps/worker/ImportOrchestrator.cs`
13. `apps/worker/ImportWorker.cs`
14. `apps/worker/ImportCommandConsumer.cs`
15. `apps/worker/CacheInvalidationConsumer.cs`
16. Unit and integration test files under `tests/`

## Acceptance Criteria

The implementation is complete when:

- At least three high-value API endpoint groups use Redis cache-aside.
- Cache keys are normalized and documented.
- Cache failures do not break normal API reads.
- Manual import requests are accepted by API and processed by the worker through RabbitMQ.
- RabbitMQ has at least one real consumer in the repo.
- Import and metric events trigger Redis invalidation.
- Logs show cache hit/miss, publish, consume, and invalidation activity.
- Tests cover cache-aside behavior, invalidation policy, and manual import command publishing.
- The README or architecture docs are updated to remove any gap between described architecture and actual behavior.

## Presentation Talking Points

Use this wording in the portfolio/demo:

- Redis is used as a cache-aside layer for read-heavy neighbourhood and map endpoints.
- PostgreSQL/PostGIS remains the source of truth.
- RabbitMQ decouples API-triggered work from the background worker so imports do not block HTTP requests.
- Import completion and metric-change events drive targeted Redis invalidation.
- The system is intentionally small but demonstrates production patterns: durable queues, explicit cache keys, idempotent background work, health checks, and observable message flow.

## Implementation Warnings

- Do not cache responses that include request-specific or future user-specific data unless the key includes all inputs.
- Do not invalidate Redis with broad `*` unless running a local development reset.
- Do not publish RabbitMQ messages inside a database transaction if the message implies committed data unless the transaction has committed first.
- If publishing after commit fails, record a log entry and consider a retry or outbox in a later phase.
- Do not make every endpoint cached just to increase Redis usage. Cache where repeated reads or geospatial serialization justify it.
- Keep demos honest: show the RabbitMQ consumer processing real commands, not just messages piling up unused.

