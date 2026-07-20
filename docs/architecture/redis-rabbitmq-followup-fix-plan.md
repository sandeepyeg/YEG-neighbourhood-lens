# Redis and RabbitMQ Follow-Up Fix Plan

This document reviews the current Redis/RabbitMQ implementation against `docs/architecture/redis-rabbitmq-implementation-plan.md` and lists the remaining fixes needed before calling the work complete.

The current implementation is a strong first pass: it adds cache-aside services, cache keys, cached API endpoints, RabbitMQ subscribe support, worker consumers, manual import endpoints, health checks, and unit tests. It also builds successfully and the current test suite passes.

However, there are important runtime issues in the RabbitMQ implementation and a few polish gaps that should be fixed before presenting this as complete portfolio architecture.

## Review Result

Status: **not fully complete yet**.

Verification performed:

```bash
dotnet test
dotnet build YegNeighbourhoodLens.slnx --no-restore
```

Result:

- Build passes.
- Unit and integration tests pass.
- Architecture test project currently reports no discoverable tests.

Passing tests are not enough here because the largest problems are RabbitMQ queue semantics and runtime behavior.

## Critical Fixes

## 1. Fix RabbitMQ typed consumers sharing one queue

### Problem

`ImportCommandConsumer` registers three separate typed consumers on the same queue:

- `ImportDatasetRequested`
- `ImportAllDatasetsRequested`
- `AggregationRebuildRequested`

All three subscriptions use queue `yeglens.import.commands`.

`CacheInvalidationConsumer` does the same pattern with queue `yeglens.cache.invalidation`:

- `DatasetImportCompleted`
- `DatasetImportFailed`
- `NeighbourhoodMetricsChanged`
- `CacheInvalidationRequested`

RabbitMQ does not route a message to a consumer based on the C# generic type. It routes messages to a queue, then load-balances messages among consumers attached to that queue. This means an `ImportDatasetRequested` message can be delivered to the consumer that tries to deserialize it as `AggregationRebuildRequested`, or a `NeighbourhoodMetricsChanged` message can be delivered to the wrong cache invalidation handler.

Depending on JSON deserialization behavior, this can cause:

- wrong handlers running with default values,
- repeated nacks/requeues,
- messages stuck in a loop,
- imports not running,
- cache invalidation silently failing.

### Files

- `apps/worker/ImportCommandConsumer.cs`
- `apps/worker/CacheInvalidationConsumer.cs`
- `src/YegLens.Infrastructure/Messaging/RabbitMqMessageBus.cs`

### Required Fix

Use one of these two approaches.

Preferred approach: **single queue consumer with message type dispatch**.

- Add a non-generic subscribe method that receives raw envelope metadata:

```csharp
Task SubscribeAsync(
    string queueName,
    IReadOnlyCollection<string> routingKeys,
    Func<MessageContext, CancellationToken, Task> handler,
    CancellationToken cancellationToken = default);
```

- `MessageContext` should include:
  - routing key
  - AMQP `Type`
  - body JSON
  - message id
  - correlation id if available

- Each queue should have exactly one consumer in the worker process.
- Inside that one consumer, dispatch by routing key or `Type`.

Example:

```csharp
switch (context.RoutingKey)
{
    case nameof(ImportDatasetRequested):
        await HandleImportDatasetRequested(context.Deserialize<ImportDatasetRequested>(), ct);
        break;
    case nameof(ImportAllDatasetsRequested):
        await HandleImportAllRequested(context.Deserialize<ImportAllDatasetsRequested>(), ct);
        break;
    case nameof(AggregationRebuildRequested):
        await HandleAggregationRebuildRequested(context.Deserialize<AggregationRebuildRequested>(), ct);
        break;
    default:
        throw new InvalidOperationException($"Unsupported routing key {context.RoutingKey}");
}
```

Alternative approach: **one queue per message type**.

- Use queue names like:
  - `yeglens.import.commands.import-dataset`
  - `yeglens.import.commands.import-all`
  - `yeglens.import.commands.rebuild-aggregates`
  - `yeglens.cache.invalidation.dataset-completed`
  - etc.
- Keep generic `SubscribeAsync<T>`.
- This is simpler but creates more queues.

Do not keep multiple generic consumers attached to the same queue.

## 2. Declare durable command queues before API publishes commands

### Problem

The API publishes manual import commands to exchange `yeglens.events`, but the command queues are declared only when the worker starts and subscribes.

If the API publishes a command before the worker has declared/bound `yeglens.import.commands`, RabbitMQ may treat the message as unroutable. The publisher currently uses `mandatory: true`, but there is no return handler, so the API may still return `202 Accepted` even though no durable queue received the command.

### Files

- `apps/api/Controllers/DataSourcesController.cs`
- `apps/api/Program.cs`
- `src/YegLens.Infrastructure/Messaging/RabbitMqMessageBus.cs`

### Required Fix

Add queue topology declaration at startup for both API and worker.

Suggested abstraction:

```csharp
public interface IMessageTopology
{
    Task DeclareAsync(CancellationToken cancellationToken = default);
}
```

Declare:

- exchange `yeglens.events`
- queue `yeglens.import.commands`
- queue `yeglens.cache.invalidation`
- dead-letter queue if implemented
- bindings for all supported routing keys

Call topology declaration on startup before accepting command requests.

Also handle unroutable messages explicitly:

- Register a BasicReturn handler if using `mandatory: true`.
- Or declare all topology reliably and remove `mandatory` if not needed.
- If a command publish cannot be confirmed as routed, return a failure instead of `202 Accepted`.

## 3. Do not use a real invalidation event as RabbitMQ health check

### Problem

`RabbitMqHealthCheck` publishes `CacheInvalidationRequested("data:health-check", ...)`.

That is a real domain event routed to the cache invalidation queue. It is mostly harmless today, but health checks should not mutate queues or trigger business handlers. Repeated readiness probes will create noise in RabbitMQ and worker logs.

### File

- `apps/api/HealthChecks/RabbitMqHealthCheck.cs`

### Required Fix

Replace this with a non-mutating broker check.

Options:

- Expose `IMessageBus.IsConnected`.
- Add `PingAsync` that checks connection/channel state.
- Use RabbitMQ management API only if already configured.

Do not publish domain events from health checks.

## 4. Publish import completion events only after DB commit

### Problem

`BaseImporter.ImportAsync` publishes `DatasetImportCompleted` before `ImportOrchestrator` calls `SaveChangesAsync` and commits the database transaction.

This means RabbitMQ can announce successful committed data before the commit has actually succeeded. If `SaveChangesAsync` or `CommitAsync` fails, consumers have already seen a success event.

### Files

- `src/YegLens.Infrastructure/Importing/BaseImporter.cs`
- `apps/worker/ImportOrchestrator.cs`

### Required Fix

Move event publication out of `BaseImporter` and into `ImportOrchestrator`, after the transaction commits.

Suggested shape:

- `BaseImporter.ImportAsync` should only:
  - fetch/parse/import data,
  - update tracked entities,
  - return `ImportResult`.
- `ImportOrchestrator.RunImportAsync` should:
  - begin transaction,
  - call importer,
  - save changes,
  - commit transaction,
  - publish `DatasetImportCompleted`,
  - publish `DatasetImportFailed` only after failure status is saved.

This keeps messages aligned with committed database state.

## 5. Decide whether RabbitMQ is allowed to take down the API

### Problem

The API creates `RabbitMqMessageBus` during DI setup. Its constructor connects synchronously to RabbitMQ. If RabbitMQ is unavailable, the API can fail startup.

For a demo app this may be acceptable, but the original plan said normal API reads should remain correct if Redis or RabbitMQ is temporarily unavailable. Since RabbitMQ is only needed for manual background commands, normal read endpoints should ideally still work.

### Files

- `apps/api/Program.cs`
- `src/YegLens.Infrastructure/Messaging/RabbitMqMessageBus.cs`

### Required Fix

Choose one:

1. Keep fail-fast startup and document it clearly.
2. Prefer resilient startup:
   - create a lazy/reconnecting RabbitMQ publisher,
   - make command endpoints return `503 Service Unavailable` if broker is down,
   - keep normal read endpoints running.

For portfolio polish, option 2 is better.

## Important Fixes

## 6. Add RabbitMQ tests that catch wrong-consumer routing

### Problem

The current tests cover cache behavior but do not catch the shared-queue/multiple-consumer problem.

### Required Tests

Add unit-level tests for the dispatcher if using the preferred single-consumer approach:

- `ImportDatasetRequested` dispatches only to import-dataset handler.
- `ImportAllDatasetsRequested` dispatches only to import-all handler.
- `AggregationRebuildRequested` dispatches only to rebuild handler.
- Unknown routing key nacks or rejects without running a handler.

If adding container-based RabbitMQ tests:

- Publish each command type.
- Assert the expected handler receives it.
- Assert the message is acked.

## 7. Add publisher confirmation or routing failure handling

### Problem

`PublishAsync` logs after `BasicPublishAsync`, but it does not prove a durable queue accepted the message.

### Required Fix

For manual command endpoints, the API should not return `202 Accepted` unless publish success is credible.

Options:

- Enable publisher confirms if supported by the RabbitMQ client version in use.
- Declare queues and bindings before publishing.
- Handle returned unroutable messages.
- Log and return `503` when command publishing fails.

## 8. Clean generated build artifacts before committing

### Problem

The working tree contains generated `bin/` and `obj/` outputs under many projects.

These may already be gitignored, but they showed up in local file scans as newly modified after builds. Do not include any generated artifacts in commits or handoffs.

### Required Fix

Before committing:

```bash
git status --short
```

Only source/docs/test files should be staged.

Do not stage:

- `bin/`
- `obj/`
- test output files

## Nice-To-Have Fixes

## 9. Improve cache key normalization

Current search keys trim and lowercase query text. Consider also collapsing internal whitespace.

Example:

- `"Garneau  "` -> `garneau`
- `"  west   jasper  "` -> `west jasper`

This avoids duplicated keys for equivalent searches.

## 10. Avoid caching null 404 results unless intentional

Some controller factories return `null!` for missing neighbourhoods. The cache layer attempts to store the result.

This currently does not create a useful cache hit because JSON `null` deserializes back to null. Make this behavior explicit:

- either do not cache null results,
- or add a negative-cache wrapper with a short TTL.

Recommended first pass: do not cache null results.

## 11. Consider targeted versioned neighbourhood keys later

The current implementation uses `v1` static keys plus invalidation. That is acceptable for the first implementation.

Later improvement:

- include `MetricsVersion` in detail/section keys,
- reduce reliance on wildcard deletes,
- make stale data less likely if invalidation is missed.

## Suggested Fix Order

1. Fix RabbitMQ consumer queue semantics.
2. Add topology declaration before publishing.
3. Remove domain-event publishing from health checks.
4. Move import completion/failure events after transaction commit.
5. Add tests for message dispatch/routing.
6. Decide API startup behavior when RabbitMQ is down.
7. Polish cache null/search behavior.

## Acceptance Criteria For The Follow-Up

The follow-up is complete when:

- One message type cannot be consumed by the wrong handler.
- Command queues exist before API command endpoints publish.
- API does not return `202 Accepted` for a command that was not routed or publishable.
- Health checks do not publish domain events.
- Import success events are published only after DB commit.
- Tests cover command dispatch and cache invalidation dispatch.
- `dotnet test` and `dotnet build YegNeighbourhoodLens.slnx --no-restore` pass.

