---
title: "Troubleshooting"
description: "Real errors the Switchknife packages raise, what causes each one and how to fix it."
order: 3
section: "Guides"
---

Every entry below comes from an exception message or a documented behaviour in the source. If your problem is not here, see [Report a problem](#report-a-problem).

## A migration throws "Database migration failed"

Symptom: `Run()` throws `InvalidOperationException` with the message `Database migration failed on '<script name>'.`

Cause: a script raised a database error. The inner exception is the `PostgresException`. Each script runs in its own transaction by default, so the failed script left nothing behind and is not journalled; scripts before it stay applied.

Fix: read the inner exception, correct the script, run again. If the script uses a statement PostgreSQL refuses inside a transaction (`create index concurrently`, a TimescaleDB continuous aggregate), set `Transaction` to `None` in `MigrationOptions` and write each statement so it can run again safely. See [Migrations](migrations.md).

## A migration runs nothing

Symptom: `Run()` returns an empty list and the log says `(0 script(s) applied)`, but you expected scripts.

Cause: the default `ScriptFilter` only picks embedded resources whose name contains `.Migrations.`, or the scripts were already journalled in `schemaversions`.

Fix: embed the scripts so the resource name contains `.Migrations.` (for example `<EmbeddedResource Include="Migrations/*.sql" />`), or pass your own `ScriptFilter`.

## Facts: the btree_gist extension is missing

Symptom: the Facts schema script fails.

Cause: `0001_facts.sql` runs `create extension if not exists btree_gist` for the exclusion constraint that allows one live value per slot. The database role needs permission to create it, and the server needs the extension available.

Fix: create the extension as a privileged role first, or run the migration as one. This is the only extension Facts needs.

## Facts: "Predicate ... is not defined"

Symptom: `InvalidOperationException`: `Predicate '<name>' is not defined in namespace '<ns>'; call DefinePredicateAsync first.`

Cause: a fact names a predicate that was never defined in this store's namespace.

Fix: call `DefinePredicateAsync(name, cardinality)` once before ingesting. A predicate cannot change cardinality later: that throws `Predicate '<name>' is already defined with cardinality ...`.

## Facts: a query with a future knownAt throws

Symptom: `ArgumentOutOfRangeException` naming `knownAt`.

Cause: `knownAt` is the instant of belief and must not be after the store's clock.

Fix: omit `knownAt` to mean now, or pass an instant that is not in the future.

## Facts: RestoreAsync throws

Symptom: `InvalidOperationException`: `The retracted fact cannot be restored: a newer fact occupies its interval, or it is live again.`

Cause: after a retraction, a newer fact took the interval, or the fact is already live.

Fix: retract or supersede the newer fact first, or leave the old one retracted.

## Facts: SupersedeAsync refuses

Symptom: `InvalidOperationException` such as `Fact <id> is already retired.` or `A fact can only be superseded by a fact about the same subject.`

Cause: `SupersedeAsync` is for `Many` predicates only. It refuses events, `One` facts, retired rows, and a successor about another subject or predicate.

Fix: for a `One` predicate, write the new value; it supersedes the old one by rule.

## Journal: ResetAsync throws on a started step

Symptom: `InvalidOperationException`: `Step '<flow>/<key>' is started: resume it (run it again) instead of resetting it.`

Cause: the earlier attempt recorded its intent and never its outcome. The journal will not forget an interrupted attempt.

Fix: run the key again. It runs with `Resumed = true`; adopt or remove what the earlier attempt left. `ResetAsync` is for completed or failed steps.

## Journal: NotSupportedException on event methods

Symptom: `NotSupportedException`: `<store type> has no event stream: it does not implement IEventFeed.`

Cause: the store behind your `StepJournal` does not implement `IEventFeed`. `SqliteStepStore` and `PgStepStore` do.

Fix: use one of those stores for `AppendEventsAsync`, `ReadAllEventsAsync` and `Signal`.

## Journal: "The journal has schema version ..."

Symptom: `InvalidOperationException`: `The journal has schema version <n>; this library reads up to <m>. Upgrade Switchknife.Journal.`

Cause: a SQLite file at schema version 1 upgrades to 2 on first open by a newer library, and an older library then refuses it.

Fix: upgrade the library in every process that opens the file.

## Journal.Postgres: TimeoutException on a step

Symptom: `TimeoutException`: `Step '<flow>/<key>' is leased by another process; gave up after <n> retries.`

Cause: another process holds the step's lease for longer than `Retries` times `Backoff`. A lease left by a crashed process expires on its own and the next claim resumes it.

Fix: raise `StepOptions.Retries` or `Backoff`, or make `Lease` longer than your slowest step so it is not taken over while running. See [Journal.Postgres](journal-postgres.md).

## Journal.Postgres: missing tables or columns

Symptom: errors from PostgreSQL about a missing `steps` or `step_events` table or a missing `tag` or `key` column.

Cause: `PgStepStore` does not create or alter its tables. `PgStepStoreSchema.Sql` holds `0001_steps.sql` then `0002_event_stream.sql`; a host that ran only `0001` must run `0002` before reading or appending events.

Fix: run both scripts in order, with your own migrator or with [Migrations](migrations.md).

## Testing.Postgres: "Docker is not available"

Symptom: tests throw `InvalidOperationException` whose message starts `Docker is not available:`, or `StartAsync` fails.

Cause: no Docker engine answered. Outside CI (the `CI` environment variable is not `true`), `StartAsync` does not throw; it sets `Unavailable` to that reason and every member that needs the server throws. In CI (`CI=true`) a missing engine fails `StartAsync`.

Fix: start Docker. To skip instead of fail under xUnit v3, use `Assert.SkipWhen(Postgres.Unavailable is not null, Postgres.Unavailable ?? "")`.

## Testing.Postgres: "The server was started already"

Symptom: `InvalidOperationException`: `The server was started already.`

Cause: `StartAsync` was called twice on one `PostgresDatabase`.

Fix: share one instance through an xUnit collection or class fixture and call `StartAsync` once.

## McpGuard: every request gets 401 or 403

Symptom: a client gets an empty response with status 403 or 401.

Cause, 403: the request carried an `Origin` header (browsers always do; MCP clients send none), or `AllowHosts` is set and the `Host` header is not in the list, or the request had no `Host` header. Cause, 401: the `Authorization` header is not exactly `Bearer <token>`, or the token you passed is null or empty, which refuses every request on purpose.

Fix: check the token setting actually reaches `RequireMcpGuard`, send `Authorization: Bearer <token>`, and add the exact host names the server is addressed by to `AllowHosts`. Behind a reverse proxy, the `Host` checked is the one the server sees after forwarded-headers middleware.

## McpGuard: "has no request delegate to guard"

Symptom: `InvalidOperationException`: `Endpoint '<name>' has no request delegate to guard.`

Cause: the guard was applied to an endpoint that has no request delegate.

Fix: apply the guard to the endpoint `MapMcp` returns, or to a route group that holds such endpoints.

## SafeFetch returns a result instead of the page

Symptom: `FetchAsync` does not throw, but `page.Ok` is false.

Cause: `SafeFetch` reports every outcome in `FetchResult.Outcome` instead of throwing: `Refused`, `Blocked`, `BadType`, `TooManyRedirects`, `Failed`, `CapReached`, `Cached`, `NotModified` or `TooLarge`. Only your own cancellation throws. A `Cached` result means an earlier failure parked the host for `FailureMemory` (24 hours by default).

Fix: branch on `Outcome`. See [SafeFetch](safefetch.md) for what each one means.

## Report a problem

Open an issue at [github.com/Egoushka/switchknife/issues/new/choose](https://github.com/Egoushka/switchknife/issues/new/choose). Include the package and its version, your OS and .NET SDK version, the code or command, and the full exception message or output.
