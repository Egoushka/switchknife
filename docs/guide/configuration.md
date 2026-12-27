---
title: "Configuration"
description: "Build commands, versioning by tag, nuget.config, the Native AOT rules and where each package's options are documented."
order: 10
section: "Reference"
---

Switchknife has no settings file of its own. Each package is configured in code through its constructor or an options record; those are on the per-package pages listed at the end. This page covers what is shared by the family.

## Build commands

| Command | What it does |
|---|---|
| `dotnet build -c Release -warnaserror` | Builds everything; analyzer, AOT and trim warnings are errors |
| `dotnet test` | Runs the tests (xUnit v3 on Microsoft.Testing.Platform) |
| `dotnet format --verify-no-changes` | Fails when a file is not formatted |
| `scripts/aot-smoke.sh [rid]` | Publishes `samples/Switchknife.AotSmoke` with Native AOT and runs it |

`scripts/aot-smoke.sh` takes an optional runtime identifier (for example `linux-x64`); without one it uses the machine's own. Native AOT publishing needs the platform's native toolchain.

## SDK and target

- `global.json`: SDK `11.0.101`, `rollForward` `latestFeature`, test runner `Microsoft.Testing.Platform`.
- `Directory.Build.props`: target framework `net11.0`. Packages already published for `net10.0` build for both.
- Package versions of dependencies live in `Directory.Packages.props`.

## nuget.config

The repository's `nuget.config` clears every configured feed and adds only nuget.org (`https://api.nuget.org/v3/index.json`), so restore uses public packages whatever feeds the machine has configured.

## Versioning

A package stays `0.x` until two projects use it. Versions come from git tags only, through MinVer. A project never sets `<Version>`. Each project has its own `<MinVerTagPrefix>`, so a tag `<prefix>/v<version>` versions that package alone.

| Package | Tag prefix |
|---|---|
| Facts | `facts/v` |
| Facts.Testing | `facts-testing/v` |
| Hosting | `hosting/v` |
| Journal | `journal/v` |
| Journal.Postgres | `journal-postgres/v` |
| Knowledge | `knowledge/v` |
| McpGuard | `mcp-guard/v` |
| Migrations | `migrations/v` |
| Pace | `pace/v` |
| SafeFetch | `safe-fetch/v` |
| Testing.Http | `testing-http/v` |
| Testing.Postgres | `testing-postgres/v` |

A tag such as `journal/v0.2.0` on a commit of `main` names a release. Pushing the tag starts nothing: run `gh workflow run release.yml --ref main -f tag=journal/v0.2.0`. The workflow finds the project whose prefix matches and publishes that package to nuget.org, and it refuses a tag whose commit is not on `main`. A project reference resolves another package to its last release, not to a prerelease of untagged commits.

## Native AOT and trimming

- Every package sets `IsAotCompatible`. The repository rule lets a test-support package (`Switchknife.Testing.*`) opt out when its dependencies lack AOT support; today only `Switchknife.Testing.Postgres` does, and it has no AOT sample case.
- No package uses reflection-based JSON. Where a package stores or reads JSON, you pass a `JsonTypeInfo<T>` from your own source-generated context.
- The public API of each package is checked against its last release (package validation).

## Package options

| Page | Where its options are |
|---|---|
| [Facts](facts.md) | `FactsStore` constructor, `Cardinality`, `ExtractionOptions` |
| [Hosting](hosting.md) | members you override: `Name`, `Interval`, `MaxBackoff` |
| [Journal](journal.md) | the store you open, `StepJournal.OpenAsync(path)` |
| [Journal.Postgres](journal-postgres.md) | `StepOptions`: `Lease`, `Retries`, `Backoff` |
| [McpGuard](mcp-guard.md) | token, `AllowHosts` list |
| [Migrations](migrations.md) | `MigrationOptions` |
| [Pace](pace.md) | `Policy`, `ConsumerPolicy`, `PaceMode` |
| [SafeFetch](safefetch.md) | `SafeFetchOptions` |
| [Testing.Postgres](testing-postgres.md) | image tag, migrate callback, the `CI` environment variable |

The one environment variable the family reads is `CI`, in `Switchknife.Testing.Postgres`: when it is `true`, a missing Docker engine fails `StartAsync` instead of marking the server unavailable.
