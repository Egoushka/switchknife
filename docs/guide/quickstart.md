---
title: "Quickstart"
description: "Install a Switchknife package from nuget.org or build it from a clone, then run one small program and check it worked."
order: 2
section: "Get started"
---

This page installs one package, `Switchknife.Migrations`, runs it against a real PostgreSQL database and shows how you know it worked. Every other package installs the same way.

## Prerequisites

- The .NET SDK 10.0.100 or later to use a package from nuget.org. To build this repository you need SDK 11: its `global.json` pins `11.0.101` with `rollForward` set to `latestFeature`. Check with `dotnet --version`.
- For the example below, a PostgreSQL server you can reach with a connection string.
- For `Switchknife.Testing.Postgres` and the repository's own test suite, a running Docker engine.

## Install from nuget.org

```bash title="Add a package to your project"
dotnet add package Switchknife.Migrations
```

Replace `Migrations` with the package you want. The packages checked on nuget.org on 2026-12-08 are Facts, Facts.Testing, Hosting, Journal, McpGuard, Migrations, Testing.Http and Testing.Postgres. The latest version listed for Facts there was 0.2.0, although the repository has a `facts/v0.2.1` tag: not verified whether 0.2.1 is published, so check the package page on nuget.org.

## Build a package that is not published

Journal.Postgres, Knowledge, Pace and SafeFetch were not on nuget.org when this was checked. Clone the repository, build it, and reference the project from yours.

```bash title="Clone and build"
git clone https://github.com/Egoushka/switchknife.git
cd switchknife
dotnet build -c Release -warnaserror
```

```bash title="Reference a project from your own"
dotnet add reference path/to/switchknife/src/Switchknife.Pace/Switchknife.Pace.csproj
```

Project references resolve each package to its last released version through MinVer, so build the repository as a whole if you need a package that depends on another one. See [Configuration](configuration.md#versioning).

## Run it once

Create a console project, add the package and the PostgreSQL driver, and embed one SQL script.

```bash title="Create the project"
dotnet new console -o migrate-demo
cd migrate-demo
dotnet add package Switchknife.Migrations
dotnet add package Microsoft.Extensions.Logging.Console
mkdir Migrations
```

Add `Migrations/0001_hello.sql`:

```sql title="Migrations/0001_hello.sql"
create table if not exists hello (id int primary key, greeting text not null);
insert into hello values (1, 'hello') on conflict do nothing;
```

Embed the folder in your `.csproj`. The default script filter picks up resources named `<RootNamespace>.Migrations.<file>`:

```xml title="migrate-demo.csproj, inside an ItemGroup"
<EmbeddedResource Include="Migrations/*.sql" />
```

Replace `Program.cs`:

```csharp title="Program.cs"
using Microsoft.Extensions.Logging;
using Switchknife.Migrations;

using var loggerFactory = LoggerFactory.Create(b => b.AddSimpleConsole());
var logger = loggerFactory.CreateLogger("migrations");

var connectionString = args[0];
var migrator = new DatabaseMigrator(connectionString, typeof(Program).Assembly, logger);
var applied = migrator.Run();
Console.WriteLine($"applied: {string.Join(", ", applied)}");
```

```bash title="Run it with your connection string"
dotnet run -- "Host=localhost;Database=demo;Username=postgres;Password=..."
```

## How you know it worked

- The program logs `Database schema is up to date (1 script(s) applied).` and prints the script's resource name.
- Run it a second time: it logs `(0 script(s) applied)` and the list is empty, because the script is journalled in the `schemaversions` table.
- In `psql`, `select * from hello;` returns one row.

If it throws, see [Troubleshooting](troubleshooting.md#a-migration-throws-database-migration-failed).

## Build and test the repository

Use these when you work on the code, not when you only use a package.

```bash title="The repository's checks"
dotnet build -c Release -warnaserror
dotnet test
dotnet format --verify-no-changes
scripts/aot-smoke.sh
```

`dotnet test` runs xUnit v3 on Microsoft.Testing.Platform. Tests that need PostgreSQL start it in Docker. `scripts/aot-smoke.sh` publishes `samples/Switchknife.AotSmoke` with Native AOT and runs it; a healthy run exits 0 with one `ok` line per package.
