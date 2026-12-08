# Switchknife

Small .NET libraries for services that run on their own: each package does one job, works with Native AOT, and has no dependency on the others unless it says so. MIT.

| Package | What it does | Status |
|---|---|---|
| [Switchknife.Facts](src/Switchknife.Facts) | Bi-temporal facts in your own PostgreSQL that can explain themselves: "what was true at T, as known at K", retraction, purge of a source by replay, `ExplainAsync`, full-text and vector search fused by reciprocal rank, and a provider-neutral kit for extracting facts with a model. Design: [ADR 0001](docs/adr/0001-facts-library.md). | 0.x |
| [Switchknife.Facts.Testing](src/Switchknife.Facts.Testing) | Test doubles for `Switchknife.Facts`: a scripted `IFactExtractor` that replays queued model replies or errors and records each request, so extraction code is tested without calling a model. No test-framework dependency. | 0.x |
| [Switchknife.Hosting](src/Switchknife.Hosting) | `PollingService`, a `BackgroundService` that polls on start and then every interval and never stops the host: a failed poll is logged and retried with exponential backoff, health hooks are optional and guarded, shutdown is clean. `TimeProvider` throughout. | 0.x |
| [Switchknife.Journal](src/Switchknife.Journal) | A durable step journal on SQLite: a side effect records its intent before it runs and its result after, so a restarted process finishes or cleans up what it left. Events per flow, replayable, plus an ordered stream over every flow with tags, keyed idempotent appends and a signal. | 0.x |
| [Switchknife.Journal.Postgres](src/Switchknife.Journal.Postgres) | A `Switchknife.Journal` step store on PostgreSQL: a row lease instead of an in-process semaphore, so many processes share one steps table. An optional overload writes a step's result inside the caller's transaction. | 0.x |
| [Switchknife.McpGuard](src/Switchknife.McpGuard) | Guards an MCP endpoint on streamable HTTP: any `Origin` header refused (the DNS-rebinding guard), a bearer token compared in fixed time, closed when no token is configured; an optional `Host` allow-list for rebinding requests without `Origin`. | 0.x |
| [Switchknife.Migrations](src/Switchknife.Migrations) | Applies the SQL scripts embedded in an assembly to PostgreSQL with DbUp, once each, journalled in the database; creates the database when missing, logs through `ILogger`, throws naming the failed script. | 0.x |
| [Switchknife.Pace](src/Switchknife.Pace) | The pacing engine for one AI subscription's weekly allowance, with no I/O: the plan's meter and its week, a pace line per consumer, states (ok, over pace, limited, stale), leases that reserve a job's estimate, and attribution of the account-wide meter to consumers. `TimeProvider` throughout. Design: [ADR 0004](docs/adr/0004-pace-engine.md). | 0.x |
| [Switchknife.SafeFetch](src/Switchknife.SafeFetch) | Fetches a URL that untrusted input named without reaching the host's own network: URL checks at every redirect, one DNS lookup pinned to a checked global unicast address, page and conditional feed fetch with size caps, per-host politeness, failure memory and an optional quota; readable text from HTML. | 0.x |
| [Switchknife.Testing.Http](src/Switchknife.Testing.Http) | A stub `HttpMessageHandler` for tests: answers from a function or a scripted sequence and records each request with its body and headers, read before the caller disposes it. No test-framework dependency. | 0.x |
| [Switchknife.Testing.Postgres](src/Switchknife.Testing.Postgres) | A PostgreSQL server in a Testcontainers container for integration tests: started once per run, migrated by a callback, emptied between tests or split into a database per test; reports a missing Docker outside CI so tests can skip. No test-framework dependency. | 0.x |

Facts benchmarks: [plan](docs/benchmarks/facts-library.md) and [harness](bench/Switchknife.Facts.Bench). Changes per release: [CHANGELOG](CHANGELOG.md). User guide: [hrabovskyi.online/projects/switchknife/docs/](https://hrabovskyi.online/projects/switchknife/docs/).

More packages arrive as their code proves itself in more than one project: Docker engine client, GitHub and GitLab clients with app auth, egress proxy, MCP hosting, service defaults, a test kit.

## Rules for every package

- Native AOT and trimming: `IsAotCompatible`, no reflection-based JSON, and `scripts/aot-smoke.sh` publishes and runs a sample of each package without the JIT. Exception: a test-support package (`Switchknife.Testing.*`) that depends on a library without AOT support sets `IsAotCompatible` to false and has no sample; its README says so.
- One job per package; its public API stays small and is checked against the last release (package validation).
- Versioned on its own: a tag `<package>/v<version>` (e.g. `journal/v0.1.0`) releases that package alone. `0.x` until two projects use it.

## Build

```bash
dotnet build
dotnet test
scripts/aot-smoke.sh
```
