<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/banner-dark.svg">
  <img alt="switchknife: Small .NET libraries for services that run on their own: a step journal that survives a crash, bi-temporal facts, safe URL fetching, polling and test kits. Each does one job and works with Native AOT." src=".github/readme/banner-light.svg" width="100%">
</picture>

<p>
  <a href="https://github.com/Egoushka/switchknife/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/Egoushka/switchknife/actions/workflows/ci.yml/badge.svg"></a>
  <a href="https://www.nuget.org/packages/Switchknife.Journal"><img alt="NuGet version of Switchknife.Journal" src="https://img.shields.io/nuget/v/Switchknife.Journal?label=nuget&color=9a5b00"></a>
  <a href="LICENSE"><img alt="Licence: MIT" src="https://img.shields.io/badge/licence-MIT-5f5a51"></a>
</p>

Small .NET libraries for services that run on their own: a step journal that survives a crash, bi-temporal facts, safe URL fetching, polling and test kits. Each does one job and works with Native AOT.

A service that runs unattended keeps needing the same few parts: remember which side effects already happened, poll
without dying on one error, fetch what a user pasted without reaching your own network, test against a real database.
Each part here is its own package with a small public API, no dependency on the others unless it says so, and a Native
AOT sample that CI publishes and runs. A package graduates from 0.x once two projects use it.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/demo-dark.svg">
  <img alt="Terminal recording: Switchknife.Journal: a job killed mid-step, then run again (samples/JournalDemo)" src=".github/readme/demo-light.svg">
</picture>

<sub>A real run of <a href="samples/JournalDemo">samples/JournalDemo</a> against Switchknife.Journal 0.2.0 from NuGet: killed in the middle of <code>resize</code>, the second run skips <code>fetch</code>, resumes <code>resize</code> as attempt 2 and finishes.</sub>

## Install

You need the .NET 10 SDK (`dotnet --version`). Every package installs the same way, `dotnet add package
Switchknife.<Name>`; see [What it does](#what-it-does) for which name to use and whether it is on NuGet yet.

```sh
dotnet add package Switchknife.Journal
```

[`examples/Journal`](examples/Journal) is the first run, five lines: open a journal, run one step, print whether it
had already run.

```csharp
using Switchknife.Journal;

await using var journal = await StepJournal.OpenAsync("example.db");
await journal.RunAsync("demo", "greet", (step, _) =>
{
    Console.WriteLine(step.Resumed ? "resumed: the last run never finished" : "hello from switchknife");
    return Task.CompletedTask;
});
```

```sh
dotnet new console -o journal-example
cd journal-example
dotnet add package Switchknife.Journal
cp ../switchknife/examples/Journal/Program.cs .
dotnet run
```

[`.github/outsider.sh`](.github/outsider.sh) runs exactly this, in a fresh `HOME` with nothing else installed, on a
schedule and after every release, so this stays true for someone who has never touched this repository. Not working?
See [Help and feedback](#help-and-feedback).

## Quickstart

The install above runs one step once. This is the same package doing the thing it is for: a flow that keeps its place
across a crash. It makes a console app, adds Switchknife.Journal from NuGet, takes the demo's `Program.cs`, kills it
mid-step and runs it again:

```sh
git clone --depth 1 https://github.com/Egoushka/switchknife
dotnet new console -o journal-demo
cd journal-demo
dotnet add package Switchknife.Journal --version 0.2.0
cp ../switchknife/samples/JournalDemo/Program.cs .
dotnet run -- journal.db --crash || echo "exit $?"
dotnet run -- journal.db
```

The second run prints `resumed: the last attempt never finished` for `resize`. Every package on NuGet installs the same
way, `dotnet add package Switchknife.<Name>`; the [user guide](docs/guide/index.md) has a
page for each.

## What it does

| Package | What it does | Status |
|---|---|---|
| [Switchknife.Facts](src/Switchknife.Facts) | Bi-temporal facts in your own PostgreSQL that can explain themselves: "what was true at T, as known at K", retraction, purge of a source by replay, `ExplainAsync`, full-text and vector search fused by reciprocal rank, and a provider-neutral kit for extracting facts with a model. Design: [ADR 0001](docs/adr/0001-facts-library.md). | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.Facts) |
| [Switchknife.Facts.Testing](src/Switchknife.Facts.Testing) | Test doubles for `Switchknife.Facts`: a scripted `IFactExtractor` that replays queued model replies or errors and records each request, so extraction code is tested without calling a model. No test-framework dependency. | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.Facts.Testing) |
| [Switchknife.Hosting](src/Switchknife.Hosting) | `PollingService`, a `BackgroundService` that polls on start and then every interval and never stops the host: a failed poll is logged and retried with exponential backoff, health hooks are optional and guarded, shutdown is clean. `TimeProvider` throughout. | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.Hosting) |
| [Switchknife.Journal](src/Switchknife.Journal) | A durable step journal on SQLite: a side effect records its intent before it runs and its result after, so a restarted process finishes or cleans up what it left. Events per flow, replayable, plus an ordered stream over every flow with tags, keyed idempotent appends and a signal. | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.Journal) |
| [Switchknife.Journal.Postgres](src/Switchknife.Journal.Postgres) | A `Switchknife.Journal` step store on PostgreSQL: a row lease instead of an in-process semaphore, so many processes share one steps table. An optional overload writes a step's result inside the caller's transaction. | 0.x, source only |
| [Switchknife.Knowledge](src/Switchknife.Knowledge) | A knowledge kit over `Switchknife.Facts`: retrieval and an ideas chain with approvals. Never calls a model or the network. Design: [ADR 0005](docs/adr/0005-knowledge-kit.md). | 0.x, source only |
| [Switchknife.McpGuard](src/Switchknife.McpGuard) | Guards an MCP endpoint on streamable HTTP: any `Origin` header refused (the DNS-rebinding guard), a bearer token compared in fixed time, closed when no token is configured; an optional `Host` allow-list for rebinding requests without `Origin`. | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.McpGuard) |
| [Switchknife.Migrations](src/Switchknife.Migrations) | Applies the SQL scripts embedded in an assembly to PostgreSQL with DbUp, once each, journalled in the database; creates the database when missing, logs through `ILogger`, throws naming the failed script. | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.Migrations) |
| [Switchknife.Pace](src/Switchknife.Pace) | The pacing engine for one AI subscription's weekly allowance, with no I/O: the plan's meter and its week, a pace line per consumer, states (ok, over pace, limited, stale), leases that reserve a job's estimate, and attribution of the account-wide meter to consumers. `TimeProvider` throughout. Design: [ADR 0004](docs/adr/0004-pace-engine.md). | 0.x, source only |
| [Switchknife.SafeFetch](src/Switchknife.SafeFetch) | Fetches a URL that untrusted input named without reaching the host's own network: URL checks at every redirect, one DNS lookup pinned to a checked global unicast address, page and conditional feed fetch with size caps, per-host politeness, failure memory and an optional quota; readable text from HTML. | 0.x, source only |
| [Switchknife.Testing.Http](src/Switchknife.Testing.Http) | A stub `HttpMessageHandler` for tests: answers from a function or a scripted sequence and records each request with its body and headers, read before the caller disposes it. No test-framework dependency. | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.Testing.Http) |
| [Switchknife.Testing.Postgres](src/Switchknife.Testing.Postgres) | A PostgreSQL server in a Testcontainers container for integration tests: started once per run, migrated by a callback, emptied between tests or split into a database per test; reports a missing Docker outside CI so tests can skip. No test-framework dependency. | 0.x, [NuGet](https://www.nuget.org/packages/Switchknife.Testing.Postgres) |

## What it does not do

- Journal is not a workflow engine: no timers, no scheduling, no distribution. A step runs at least once, so each step
  must be safe to repeat for its key. One process owns a SQLite journal file; several processes need
  `Switchknife.Journal.Postgres`.
- Nothing here calls a model provider. Facts and Knowledge take a model's replies through an interface you implement.
- Pace, SafeFetch, Journal.Postgres and Knowledge are not on NuGet yet; build them from source.
- The Docker engine client, GitHub and GitLab clients, egress proxy, MCP hosting and service defaults named in earlier
  plans are not here yet; a package arrives once its code has proved itself in more than one project.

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

## Docs

[User guide](docs/guide/index.md) ·
[Decisions](docs/adr) · Facts benchmarks: [plan](docs/benchmarks/facts-library.md) and [harness](bench/Switchknife.Facts.Bench) ·
[Changelog](CHANGELOG.md)

## Help and feedback

- **Something broke or surprised you:** [open an issue](https://github.com/Egoushka/switchknife/issues/new/choose) and
  name the package and its version (`dotnet list package`), your OS, and your .NET runtime (`dotnet --info`).
- **A security problem:** follow [SECURITY.md](https://github.com/Egoushka/.github/blob/main/SECURITY.md), not a public issue.

## Licence

[MIT](LICENSE).
