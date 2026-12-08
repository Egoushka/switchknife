---
title: "Switchknife"
description: "Small .NET libraries for services that run on their own: facts, a step journal, polling, migrations, an MCP guard and test helpers."
order: 1
section: "Get started"
---

Switchknife is a family of small .NET 10 libraries. Each package does one job, works with Native AOT, and does not depend on the others unless its page says so. The code is MIT licensed and lives in one repository, [Egoushka/switchknife](https://github.com/Egoushka/switchknife).

## Who it is for

You write a service that runs without a person watching it: a poller, a worker, an MCP server, a small API. You want one focused building block (a durable step journal, a guarded fetch, a migration runner) and not a framework.

## The packages

| Package | Job | On nuget.org |
|---|---|---|
| [Facts](facts.md) | Bi-temporal facts in PostgreSQL | yes |
| [Facts.Testing](facts-testing.md) | Scripted extractor for tests | yes |
| [Hosting](hosting.md) | A polling `BackgroundService` that never stops the host | yes |
| [Journal](journal.md) | A durable step journal on SQLite | yes |
| [Journal.Postgres](journal-postgres.md) | The journal's step store on PostgreSQL | not yet |
| [Knowledge](knowledge.md) | Retrieval and an ideas chain over Facts | not yet |
| [McpGuard](mcp-guard.md) | Origin, bearer token and host checks for an MCP endpoint | yes |
| [Migrations](migrations.md) | Apply embedded SQL scripts to PostgreSQL | yes |
| [Pace](pace.md) | Pacing engine for a shared AI subscription allowance | not yet |
| [SafeFetch](safefetch.md) | Fetch a URL named by untrusted input safely | not yet |
| [Testing.Http](testing-http.md) | A stub `HttpMessageHandler` | yes |
| [Testing.Postgres](testing-postgres.md) | A PostgreSQL container for integration tests | yes |

The "On nuget.org" column was checked against the nuget.org package index on 2026-12-08 and will go stale as releases are made. For a package marked "not yet", build it from a clone: see [Quickstart](quickstart.md#build-a-package-that-is-not-published).

## How it fits together

- **One job per package.** A package's public API stays small and is checked against its last release (package validation).
- **Native AOT.** Every package except `Switchknife.Testing.Postgres`, whose Testcontainers dependency has no AOT support, is built with `IsAotCompatible`, takes no reflection-based JSON (you pass a `JsonTypeInfo<T>`), and has a case in `samples/Switchknife.AotSmoke`.
- **Versioned on its own.** A tag `<package>/v<version>` releases that package alone. Versions are `0.x`: the API may change between minor versions.

## What it is not

- It is not a framework. There is no shared host, container or configuration system to adopt.
- `Journal` is not a workflow engine: no timers, no scheduling, no distribution.
- `Facts` never calls a model and never holds your source text; you bring the model and the text.
- There is no hosted service. You run the PostgreSQL or SQLite database yourself.

## Where to go next

- [Quickstart](quickstart.md): install a package and run one thing.
- [Configuration](configuration.md): build commands, versioning, nuget.config and the Native AOT rules.
- [Troubleshooting](troubleshooting.md): the failures the code can actually raise.

## Report a problem

Open an issue at [github.com/Egoushka/switchknife/issues/new/choose](https://github.com/Egoushka/switchknife/issues/new/choose). Include the package and its version, your OS and .NET SDK version (`dotnet --info`), the code or command that failed, and the full output or exception message.
