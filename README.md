# Cem .NET Backend

Developers starting a .NET 10 API can use Notes to follow a request from HTTP to PostgreSQL and see what happens when a write, event handler or cache fails. The example includes a controller, a domain model, EF Core writes, Dapper reads, a transactional outbox and an optional Redis cache.

## Start locally

From a checkout, run `docker compose up --build`. Compose starts PostgreSQL 17 and Redis, initializes the empty database, then starts the API on [localhost:5080](http://127.0.0.1:5080/health). Open [Swagger UI](http://127.0.0.1:5080/swagger/index.html) or [the OpenAPI document](http://127.0.0.1:5080/openapi/v1.json). Set `API_PORT` to change the host port. Only the API is published, on loopback. Use `docker compose down` to stop the stack and retain its database volume.

To generate a renamed solution, install the .NET 10 SDK and run the following from the template checkout.

```sh
dotnet new install .
dotnet new cem-backend -n Inventory -o ../Inventory
cd ../Inventory
dotnet test
docker compose up --build
```

### Try Notes

```sh
curl -i http://127.0.0.1:5080/notes \
  -H 'Content-Type: application/json' -H 'X-Correlation-Id: example-42' \
  -d '{"title":"First note","dueOn":"2032-02-29"}'
curl 'http://127.0.0.1:5080/notes?search=first&dueOn=2032-02-29&page=1&pageSize=10'
```

Follow the `Location` header to retrieve the new note. The due date is optional and omitted from undated responses. Titles are trimmed, must contain text and may contain up to 200 characters. Null characters are rejected.

| Request | Behavior |
| --- | --- |
| `POST /notes` | Returns 201 with the ID and a location. |
| `GET /notes/{id}` | Returns the current note or 404. |
| `GET /notes` | Filters by literal case-insensitive title substring and exact date. Pages start at 1 and contain 1–100 notes, default 20. Check `hasMore` for another page. |
| `PUT /notes/{id}` | Replaces the title and due date. Omitting the date clears it. Returns 204. |
| `DELETE /notes/{id}` | Soft-deletes the note. Returns 204, then 404 on subsequent reads or deletes. |
| `GET /notes/summary` | Returns active and scheduled counts as `total` and `scheduled`. Cached for 30 seconds. |
| `GET /health` | Checks database connectivity. Returns 503 when unavailable. |

Invalid requests return 400. A conflicting change between the server loading and saving a note returns 409. The API does not check a version supplied by the client. Errors use Problem Details with `code` and `traceId`. Look for the response's `X-Correlation-Id` in the JSON logs. Request bodies are excluded from the request log.

## Run without Compose

These Bash commands start a disposable database for local development and tests. Skip this step if you already have an empty development database.

```sh
docker run --rm -d --name notes-dev -e POSTGRES_PASSWORD=local-only -p 127.0.0.1:55432:5432 postgres:17-alpine
export ConnectionStrings__Database='Host=127.0.0.1;Port=55432;Database=postgres;Username=postgres;Password=local-only'
export TEST_DATABASE="$ConnectionStrings__Database"
# Wait for docker exec notes-dev pg_isready -U postgres to report ready.
dotnet run --project src/CemBackend.Api -- --create-schema
dotnet test -c Release
dotnet run --project src/CemBackend.Api -- --urls http://127.0.0.1:5080
```

Set `ASPNETCORE_ENVIRONMENT=Development` to enable API documentation. Set `ConnectionStrings__Redis` to a Redis connection string to share cached entries across instances. Without it each process has a separate memory cache. Stop the example database with `docker stop notes-dev`.

### Upgrade an existing sample database

`--create-schema` uses EF Core's initial schema creation. It cannot upgrade tables. If your database contains the original `notes(id, title)` table, back it up, stop writers and run [UpgradeNotes.sql](src/CemBackend.Infrastructure/UpgradeNotes.sql) once using a PostgreSQL client. The script assigns the upgrade time to existing rows because their original creation dates are unknown. It creates no historical events. Review the script before applying it to a customized schema.

## Extend the example

- Start with [NotesController](src/CemBackend.Api/Controllers/Notes/NotesController.cs). Bind HTTP input, dispatch through `ISender`, describe success and error responses and map failures with [ApiErrors](src/CemBackend.Api/Extensions/ApiErrors.cs).
- Keep invariants in the [domain feature](src/CemBackend.Domain/Notes). Use records for values and sealed events in the feature's `Events` namespace with the `DomainEvent` suffix. [SharedKernel](src/CemBackend.SharedKernel) contains the entity, repository, clock, guard, error and result contracts.
- Pair each command with a validator and an internal handler as in [CreateNote](src/CemBackend.Application/Notes/CreateNote). [Application registration](src/CemBackend.Application/DependencyInjection.cs) discovers handlers and validators. Handlers coordinate repository changes and call `IUnitOfWork.SaveChangesAsync`. Register persistence adapters in [Infrastructure](src/CemBackend.Infrastructure/DependencyInjection.cs).
- Use parameterized Dapper projections and cancellation for [queries](src/CemBackend.Application/Notes/ListNotes). Apply the soft-delete predicate in SQL. EF query filters only apply to EF reads.
- For data that tolerates short-lived staleness, implement `ICachedQuery<T>` with a serializable response DTO, a versioned key and an expiration. Include all filters and any user or tenant scope in the key. Cache reads and writes tolerate Redis outages. The [summary handler](src/CemBackend.Application/Notes/GetNoteSummary/InvalidateNoteSummaryHandler.cs) removes the key after a change. Individual Notes and list reads always use PostgreSQL.

### Operate the outbox

[ApplicationDbContext](src/CemBackend.Infrastructure/ApplicationDbContext.cs) stores events alongside the write. The [worker](src/CemBackend.Infrastructure/Outbox/OutboxWorker.cs) polls committed rows every 5 seconds and processes up to 20 per batch. Each delivery uses a row lock and a separate MediatR scope. A crash after a side effect and before acknowledgment can repeat delivery. Make handlers idempotent. A handler that writes data must save its own unit of work. Delivery order is not guaranteed.

Configure `Outbox__IntervalInSeconds`, `Outbox__BatchSize`, `Outbox__MaxAttempts` and `Outbox__RetryDelaySeconds` in the environment. The defaults allow five attempts, 30 seconds apart. Failed invalidations follow the same retry policy. Exhausted rows retain the exception type and have no next attempt. Inspect them with the following query.

```sql
SELECT id, event_type, attempts, error
FROM outbox_messages
WHERE processed_on_utc IS NULL AND next_attempt_utc IS NULL;
```

After fixing the cause and checking whether the side effect already occurred, reset `attempts` to zero and set `next_attempt_utc` to `now()` for the affected unprocessed ID only. Persisted event types use their full .NET names. Drain or migrate pending messages before renaming an event or namespace. Plan retention for processed rows.

## Verify changes

The [xUnit project](tests/CemBackend.Tests) groups tests under `Domain`, `Application`, `Integration`, `Functional` and `Architecture`. Run `dotnet test` for the local suite or use `--filter FullyQualifiedName~Architecture` for the dependency and naming checks. Database tests require `TEST_DATABASE` pointing at a disposable PostgreSQL instance with permission to create and drop isolated schemas. Set `TEST_REDIS` to exercise Redis in the cache integration test. CI runs the Release build, recommended analyzers, formatting checks, tests with both services and Compose validation. The template workflow also builds a renamed project.

Before deploying, replace the local credentials, add authentication and authorization for the anonymous sample routes, configure TLS and choose a migration and retention policy. When replacing Notes, update the domain assembly references in the architecture tests and [outbox event discovery](src/CemBackend.Infrastructure/Outbox/OutboxMessage.cs).

[MIT license](LICENSE)
