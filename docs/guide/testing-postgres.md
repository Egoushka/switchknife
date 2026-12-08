---
title: "Testing.Postgres"
description: "A PostgreSQL server in a Testcontainers container for integration tests, reset between tests, skippable without Docker."
order: 22
section: "Reference"
---

`Switchknife.Testing.Postgres` starts a PostgreSQL server in a [Testcontainers](https://dotnet.testcontainers.org/) container once per run, migrates it with your callback, and empties it between tests. It does not depend on a test framework or on `Switchknife.Migrations`. It needs a running Docker engine. Full text: [package README](../../src/Switchknife.Testing.Postgres/README.md).

```bash title="Add the package"
dotnet add package Switchknife.Testing.Postgres
```

```csharp title="Start, reset, dispose"
var postgres = new PostgresDatabase("postgres:18-alpine", connectionString =>
    new DatabaseMigrator(connectionString, typeof(Program).Assembly, NullLogger.Instance).Run());
await postgres.StartAsync();
await postgres.ResetAsync();
await postgres.DisposeAsync();
```

## Members

| Member | Use |
|---|---|
| `new PostgresDatabase(image, migrate?)` | Pin the image by tag; `migrate` gets the connection string once |
| `ConnectionString`, `DataSource` | The server's database |
| `ResetAsync()` | Truncate every table of every schema; keeps `schemaversions` |
| `CreateDatabaseAsync()`, `DropDatabaseAsync(name)` | An empty extra database, and its removal |
| `ConnectionStringFor(name)` | The same server, another database |
| `Unavailable` | Why the server is not running, or null |

## Without Docker

Outside CI (`CI` is not `true`), `StartAsync` does not throw when no Docker engine answers. It sets `Unavailable`, and members that need the server throw `InvalidOperationException` with that reason. In CI a missing engine fails `StartAsync`. See [Troubleshooting](troubleshooting.md#testingpostgres-docker-is-not-available).

## Limits

- One container per `PostgresDatabase`, with Testcontainers' default user, password and database.
- Tests that share it and call `ResetAsync` must not run in parallel.
- Native AOT is not supported; the package sets `IsAotCompatible` to false.
