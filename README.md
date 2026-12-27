<picture>
  <source media="(max-width: 600px)" srcset=".github/readme/welcome-phone.svg">
  <img alt="switchknife: a pocket knife whose blades are packages: Journal, Facts, SafeFetch, Hosting, McpGuard, Migrations and Testing." src=".github/readme/welcome.svg" width="100%">
</picture>

<p>
  <a href="https://github.com/Egoushka/switchknife/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/Egoushka/switchknife/actions/workflows/ci.yml/badge.svg"></a>
  <a href="https://www.nuget.org/packages/Switchknife.Journal"><img alt="NuGet version of Switchknife.Journal" src="https://img.shields.io/nuget/v/Switchknife.Journal?label=nuget&color=9a5b00"></a>
  <a href="LICENSE"><img alt="Licence: MIT" src="https://img.shields.io/badge/licence-MIT-5f5a51"></a>
</p>

Small .NET libraries for services that run on their own. Take the one you need and leave the rest in the box.

## What you can leave running

- **A job that survives being killed halfway.** A step records its intent before the side effect and its result after. On restart, finished steps return their recorded result, and the interrupted one comes back marked `Resumed`, so it can adopt or remove what it left. A photo upload, a batch of emails, a container you created: [samples/JournalDemo](samples/JournalDemo) kills one and finishes it. ([Journal](src/Switchknife.Journal), on NuGet)
- **A feature that opens any link a user or a model gives it.** `GuardedFetcher` refuses local files, your own machine, private networks and cloud metadata addresses, checks each redirect again, and connects only to the address it checked. [samples/SafeFetchDemo](samples/SafeFetchDemo) shows the refusals. ([SafeFetch](src/Switchknife.SafeFetch), from source)
- **A local MCP server that a web page cannot drive.** MCP (Model Context Protocol) is how AI agents call tools. `app.MapMcp("/mcp").RequireMcpGuard(token)` refuses every request that carries an `Origin` header, which browsers send, and every request without your token. No token configured means closed, not open. ([McpGuard](src/Switchknife.McpGuard), on NuGet)
- **A memory that can answer "what did we believe in February?"** Facts keeps two timelines in your own PostgreSQL: when something was true and when you learned it. `AsOfAsync(person, "lives_in", april1, knownAt: feb1)` reads the past as you saw it then, `ExplainAsync` names the sources of one fact, and `PurgeSourceAsync` removes a source and rebuilds what remains. ([Facts guide](docs/guide/facts.md), on NuGet, needs PostgreSQL)
- **Tests for code that calls a model or an API, without calling either.** `ScriptedExtractor` replays model replies and errors you write, and `GoldScorer` scores an extractor against answers you trust ([Facts.Testing](src/Switchknife.Facts.Testing)). A stub HTTP handler records each request ([Testing.Http](src/Switchknife.Testing.Http)), and [Testing.Postgres](src/Switchknife.Testing.Postgres) gives tests a real PostgreSQL in Docker.
- **Several programs on one AI subscription without one eating the week.** Pace gives each program a share of the weekly allowance and says whether it may start a job now. You feed it the meter readings; it does no network calls. ([Pace](src/Switchknife.Pace), from source)

Together they cover the risky edges of an unattended agent: it fetches what a model asks for, serves its tools behind a token, records each side effect before making it, and keeps what it learned with its sources. Each package also works alone, so you can take one.

## Point it at a hostile link

A service that fetches a URL from a form or a model can be told to read its own network. This runs the guard against the usual tries. You need the .NET 11 SDK, because SafeFetch is built from source for now.

```sh
git clone --depth 1 https://github.com/Egoushka/switchknife
cd switchknife
dotnet run --project samples/SafeFetchDemo
```

```text
Refused  file:///etc/passwd                         scheme, port or credentials
Refused  http://127.0.0.1/admin                     address
Refused  http://169.254.169.254/latest/meta-data/   address
Refused  http://[::1]/                              address
Refused  http://10.0.0.1/                           address
Refused  http://localhost/                          localhost resolves to an address a fetch may not connect to
Refused  http://someone@example.com/                scheme, port or credentials
Refused  https://example.com:8443/                  scheme, port or credentials
```

Give it your own URLs after `--`. A public page comes back as readable text:

```sh
dotnet run --project samples/SafeFetchDemo -- https://example.com/
```

```text
Ok       https://example.com/                       Example Domain  This domain is for use in documentation exam
```

To use it in your project, reference `src/Switchknife.SafeFetch` as the [SafeFetch guide](docs/guide/safefetch.md) shows. The [program](samples/SafeFetchDemo/Program.cs) is under 30 lines.

## Quickstart

You need the .NET 10 SDK or later and git. This makes a console app, adds Switchknife.Journal from NuGet, takes the demo's
`Program.cs`, kills it mid-step and runs it again:

```sh
git clone --depth 1 https://github.com/Egoushka/switchknife
dotnet new console -o journal-demo
cd journal-demo
dotnet add package Switchknife.Journal --version 0.2.0
cp ../switchknife/samples/JournalDemo/Program.cs .
dotnet run -- journal.db --crash || echo "exit $?"
dotnet run -- journal.db
```

The first run stops inside `resize` with `exit 137`. The second run prints:

```text
skip fetch   done in attempt 1, recorded result "fetch-ok"
run  resize  attempt 2, resumed: the last attempt never finished
     resize  -> resize-ok
run  upload  attempt 1
     upload  -> upload-ok
```

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/demo-dark.svg">
  <img alt="Terminal recording: Switchknife.Journal: a job killed mid-step, then run again (samples/JournalDemo)" src=".github/readme/demo-light.svg">
</picture>

<sub>A real run of <a href="samples/JournalDemo">samples/JournalDemo</a> against Switchknife.Journal 0.2.0 from NuGet: killed in the middle of <code>resize</code>, the second run skips <code>fetch</code>, resumes <code>resize</code> as attempt 2 and finishes.</sub>

## What it does

Each part is its own package with a small public API. None depends on another unless its page says so.

| Package | Job | Get it |
|---|---|---|
| [Journal](docs/guide/journal.md) | Durable step journal on SQLite, with events you can replay | [NuGet](https://www.nuget.org/packages/Switchknife.Journal) |
| [Facts](docs/guide/facts.md) | Facts with history in PostgreSQL, full-text and vector search | [NuGet](https://www.nuget.org/packages/Switchknife.Facts) |
| [Facts.Testing](docs/guide/facts-testing.md) | Scripted model replies and gold-set scoring | [NuGet](https://www.nuget.org/packages/Switchknife.Facts.Testing) |
| [Hosting](docs/guide/hosting.md) | A polling background service that survives a failed poll and backs off | [NuGet](https://www.nuget.org/packages/Switchknife.Hosting) |
| [McpGuard](docs/guide/mcp-guard.md) | Origin and bearer token checks for an MCP endpoint | [NuGet](https://www.nuget.org/packages/Switchknife.McpGuard) |
| [Migrations](docs/guide/migrations.md) | Runs the SQL scripts inside your assembly once each | [NuGet](https://www.nuget.org/packages/Switchknife.Migrations) |
| [Testing.Http](docs/guide/testing-http.md) | A stub `HttpMessageHandler` | [NuGet](https://www.nuget.org/packages/Switchknife.Testing.Http) |
| [Testing.Postgres](docs/guide/testing-postgres.md) | A PostgreSQL container for integration tests | [NuGet](https://www.nuget.org/packages/Switchknife.Testing.Postgres) |
| [Journal.Postgres](docs/guide/journal-postgres.md) | The same journal shared by many processes | source |
| [SafeFetch](docs/guide/safefetch.md) | Fetches a URL from untrusted input | source |
| [Pace](docs/guide/pace.md) | Paces a shared AI subscription allowance | source |
| [Knowledge](docs/guide/knowledge.md) | Retrieval and an ideas chain with approvals over Facts | source |

A NuGet package installs with `dotnet add package Switchknife.<Name>`. The [quickstart guide](docs/guide/quickstart.md) shows how to reference a source-only one. Every package except Testing.Postgres is built for Native AOT (compiled ahead of time, with no JIT at run time).

## What it does not do

- Journal is not a workflow engine: no timers, no scheduling, no distribution. A step runs at least once, so it must be safe to repeat. One process owns a SQLite journal file.
- Nothing here calls a model. Facts and Knowledge take a model's replies through an interface you implement.
- SafeFetch reads no robots.txt and runs no JavaScript.
- McpGuard checks one static token. The `Host` allow-list in its README is in source and not in the 0.1.0 package.
- Knowledge retrieval missed its recall bar in the last run (0.199 against 0.32, [ADR 0006](docs/adr/0006-k0-stop-on-production-corpus.md)).
- Every package is `0.x`: the API may change between minor versions.

## Where it is going

| | State | Source |
|---|---|---|
| One ordered event stream over every job, with tags, repeat-safe appends and a wake-up signal | Works today from source, not yet on NuGet | [ADR 0008](docs/adr/0008-journal-event-stream.md) |
| `Host` allow-list for McpGuard | Works today from source, not yet on NuGet | [McpGuard](src/Switchknife.McpGuard/README.md) |
| One schema for a claim and the evidence it rests on, so tools can exchange claims | Schema and check work today; no converters | [docs/claims.md](docs/claims.md) |
| McpGuard 1.0 | Planned | [#54](https://github.com/Egoushka/switchknife/issues/54) |
| Facts that weigh how reliable a source is and record contradictions | Planned | [#93](https://github.com/Egoushka/switchknife/issues/93) |
| Better retrieval: a reranker, then late interaction | Planned | [#53](https://github.com/Egoushka/switchknife/issues/53) |
| More tools folded into the kit: subgate, implock, handrail, x402-mcp-dotnet | Planned | [#94](https://github.com/Egoushka/switchknife/issues/94) |
| Readers in another process woken by PostgreSQL | Idea | [ADR 0008](docs/adr/0008-journal-event-stream.md) |

## Docs

[User guide](docs/guide/index.md) ·
[Build, versions and AOT rules](docs/guide/configuration.md) ·
[Decisions](docs/adr) · Facts benchmarks: [plan](docs/benchmarks/facts-library.md) and [harness](bench/Switchknife.Facts.Bench) ·
[Changelog](CHANGELOG.md)

## Help and feedback

- **Something broke or surprised you:** [open an issue](https://github.com/Egoushka/switchknife/issues/new/choose) and
  name the package and its version (`dotnet list package`).
- **A security problem:** follow [SECURITY.md](https://github.com/Egoushka/.github/blob/main/SECURITY.md), not a public issue.

## Licence

[MIT](LICENSE).
