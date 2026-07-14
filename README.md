# JobProcessor

![build](https://github.com/brfgomes/job-processor-challenge/actions/workflows/build-and-test.yml/badge.svg)

A background job processing service built with .NET 8, MongoDB and RabbitMQ.

> Technical challenge: expose an API that receives jobs for background processing, process them with one or more workers, support retries with a maximum attempt limit, handle concurrency between workers safely, and track job status end to end.

## Quick Start

1. Clone the repository and enter the folder:

   ```bash
   git clone https://github.com/brfgomes/job-processor-challenge.git
   cd job-processor-challenge
   ```

2. Start everything (API, worker, MongoDB, RabbitMQ) with Docker Compose:

   ```bash
   docker compose up --build
   ```

3. Confirm the services are up. Either check container status:

   ```bash
   docker compose ps
   ```

   or wait for the healthchecks to pass and then hit the API's own health endpoint:

   ```bash
   curl http://localhost:8080/health
   ```

   A `200 OK` with `Healthy` means the API can reach both MongoDB and RabbitMQ.

4. Create a job. `payload` is a **JSON object**, whose shape is defined by the handler for the given `type`:

   ```bash
   curl -X POST http://localhost:8080/jobs \
     -H "Content-Type: application/json" \
     -d '{"type": "SendEmail", "payload": {"to": "user@example.com", "subject": "Hello"}}'
   ```

   This returns `201 Created` with a `Location: /jobs/{id}` header and a JSON body containing the job's `id`.

5. Check the job's status using the `id` from the previous response:

   ```bash
   curl http://localhost:8080/jobs/{id}
   ```

   The `status` field starts as `Pending` and should reach `Completed` within a few seconds, once a worker picks it up and processes it.

6. Explore the API interactively via Swagger at [http://localhost:8080/swagger](http://localhost:8080/swagger).

## How it works

```
Client -> POST /jobs -> API
                         |-- persists Job (Pending) in MongoDB
                         |-- publishes JobCreated to RabbitMQ (MassTransit)

Worker(s) <- consume JobCreated
   |-- claim the job atomically (Pending -> Processing)
   |-- resolve the handler for the job type (Strategy + Factory)
   |-- on success: Processing -> Completed
   |-- on failure: attempts++ -> Pending (retry) or Failed (max attempts reached)

Client -> GET /jobs/{id} -> current status, attempts, last error
```

## Stack

- .NET 8 / ASP.NET Core (minimal APIs)
- MongoDB (persistence and job state)
- RabbitMQ + MassTransit v8 (messaging)
- Serilog (structured logging), health checks
- xUnit, Testcontainers (tests)
- Docker + Docker Compose

## Running: further details

| Service             | Address                                                            |
| ------------------- | ------------------------------------------------------------------ |
| API                 | http://localhost:8080 (Swagger UI at `/swagger`, health at `/health`) |
| RabbitMQ management | http://localhost:15672 (guest/guest)                               |
| MongoDB             | localhost:27017                                                    |

To watch multiple workers competing for jobs:

```bash
docker compose up --build --scale worker=3
```

### Creating a job

Returns `201 Created` with a `Location: /jobs/{id}` header. An empty `type` or a missing/null `payload` returns `400` as RFC 9457 problem details.

Available job types: `SendEmail` and `GenerateReport` (both simulate work with a structured log and a short delay).

### Checking status

```json
{
  "id": "0e8ab533-...",
  "type": "SendEmail",
  "status": "Completed",
  "attempts": 0,
  "maxAttempts": 3,
  "lastError": null,
  "createdAt": "2026-07-13T12:00:00Z",
  "updatedAt": "2026-07-13T12:00:01Z"
}
```

`attempts` counts **failed** attempts, so a job that succeeds first try finishes with `attempts: 0`.

### Simulating failure and retry

Handlers throw when the payload contains `"shouldFail": true`, exercising the retry flow end to end:

```bash
curl -X POST http://localhost:8080/jobs \
  -H "Content-Type: application/json" \
  -d '{"type": "GenerateReport", "payload": {"shouldFail": true}}'
```

The job is retried until `maxAttempts` (3) and ends `Failed` with `attempts: 3` and `lastError` set.

A job with an **unknown type** (no registered handler) fails immediately and permanently, since retrying could never succeed, so the retry budget is not consumed (`attempts` stays 0).

## Tests

```bash
dotnet test
```

Unit tests cover the domain state machine, the use cases and the handler factory. Integration tests (Docker required) start real MongoDB and RabbitMQ containers via Testcontainers, host the API in-memory with `WebApplicationFactory`, run a worker host with the production DI wiring, and assert on the actual Mongo documents and RabbitMQ exchange, covering the happy path, the retry-until-terminal-failure path, and the publish contract.

## Architecture

Clean Architecture with a strict dependency rule:

```
src/
  JobProcessor.Domain          # Job entity, state machine, domain rules. References nothing.
  JobProcessor.Application     # Use cases, ports (IJobRepository, IJobQueue, IJobHandler), DTOs, message contract.
  JobProcessor.Infrastructure  # MongoDB repository, MassTransit wiring, consumer, concrete handlers.
  JobProcessor.Api             # HTTP endpoints, validation, composition root.
  JobProcessor.Worker          # Consumer host, composition root.
tests/
  JobProcessor.UnitTests
  JobProcessor.IntegrationTests
```

MongoDB.Driver and MassTransit never leak into Domain or Application; those layers only know the interfaces.

## Architecture decisions and trade-offs

- **Retry is a domain rule.** `Job.MarkAsFailed()` decides between retrying (back to `Pending`) or terminal failure (`Failed`) based on `Attempts`/`MaxAttempts`. The consumer only orchestrates. Errors that no retry can fix (unknown job type) go through `MarkAsFailedPermanently()` straight to `Failed`.
- **Status transitions are an explicit state machine inside the entity**, implemented as a transition table with private setters. The formal GoF State pattern was considered and rejected: the states have no divergent behavior, only transition constraints, so one class per state would add indirection without benefit.
- **Strategy + Factory for job handlers.** Each job type has its own `IJobHandler`; the factory resolves it via .NET 8 keyed DI services (`GetKeyedService<IJobHandler>(jobType)`). New job types are added by registering a handler, without touching the worker (OCP). An unresolved type is a permanent failure.
- **Concurrency via atomic claim.** Workers claim jobs with a single atomic `FindOneAndUpdate` (`Pending -> Processing`), so only one worker can win a job; the losers get `null` back, ack and skip. This also makes the consumer idempotent for duplicate deliveries: a job that is no longer `Pending` is skipped.
- **Retry is an immediate re-publish of `JobCreated`**, not MassTransit delayed redelivery: delayed redelivery needs the RabbitMQ delayed-exchange plugin, and scheduled redelivery needs an external scheduler (Quartz), both extra infrastructure for a simulated workload. Trade-off: no backoff between attempts, but the loop is bounded by the domain's `MaxAttempts`.
- **The `JobCreated` message contract lives in Application**, next to the `IJobQueue` port that publishes it. It is a plain record with no MassTransit reference; the bus wiring stays in Infrastructure. This keeps the port self-describing without breaking the layering rule.
- **`payload` is accepted as a JSON object (`JsonElement`) at the API boundary** and serialized to the raw JSON string `Job.Payload` stores in the Domain, right before calling `Job.Create`. The API validates only that it is present; the shape is a contract between the client and the specific handler. A payload that doesn't match what the handler expects is a processing-time failure, not a creation-time one.
- **Job type is not validated against a closed list at creation time.** The handler factory already treats an unknown type as a permanent processing failure; rejecting it at the API would duplicate that rule in two layers and couple the API to the current set of handlers.
- **No secondary indexes on the `jobs` collection.** Every query filters by `_id` (which MongoDB indexes automatically), including the atomic claim, where `Status` is a compare-and-swap guard on a single document, not a search predicate. An index with no query to serve is pure write cost; one should be added together with the first query that needs it.
- **Business-event logs live in the Application use cases** via `ILogger<T>` (a pure abstraction, allowed in Application) with structured properties (`JobId`, `JobType`, `Attempt`, `MaxAttempts`). Serilog itself (sinks, enrichers, level overrides) is configured only in the Api/Worker composition roots.
- **Worker concurrency knobs** (`PrefetchCount`, `ConcurrentMessageLimit`) are exposed through `RabbitMq` configuration and applied to the receive endpoint.
- **Deliberately not used:** MediatR, AutoMapper, generic repositories, CQRS, outbox pattern, Hangfire/Quartz. Considered and rejected as disproportionate to the scope; each would add indirection without solving a real problem for this service. The outbox trade-off is the visible one: the API persists the job and then publishes, so a crash between the two operations could leave a `Pending` job with no message. Accepted for this scope, and recoverable by re-publishing `Pending` jobs.

## Status model

`Pending -> Processing -> Completed`
`Processing -> Pending` (retry, while attempts < max)
`Processing -> Failed` (max attempts reached, or unknown job type)

`Completed` and `Failed` are terminal.

## Configuration

All settings come from `appsettings.json`, overridable via environment variables (as in `docker-compose.yml`):

| Setting                          | Purpose                                  |
| -------------------------------- | ---------------------------------------- |
| `Mongo__ConnectionString`        | MongoDB connection string                |
| `Mongo__Database`                | Database name (`job_processor`)          |
| `RabbitMq__Host` / `Port` / `VirtualHost` / `Username` / `Password` | Broker connection |
| `RabbitMq__PrefetchCount`        | Messages prefetched per worker (default 16) |
| `RabbitMq__ConcurrentMessageLimit` | Messages processed concurrently per worker (default 8) |

There is no `.env` file in this project: all default values, including the RabbitMQ credentials, are safe for local development and demonstration purposes. A real deployment would externalize secrets via environment variables or a secrets manager instead of committing them anywhere in the repository.
