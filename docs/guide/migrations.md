---
title: "Migrations"
description: "Apply SQL scripts embedded in an assembly to PostgreSQL with DbUp, once each, creating the database when missing."
order: 18
section: "Reference"
---

`Switchknife.Migrations` applies the SQL scripts embedded in an assembly to PostgreSQL with [DbUp](https://dbup.github.io/): in name order, each once, journalled in the database. Run it on start, before anything reads the schema. Full text: [package README](../../src/Switchknife.Migrations/README.md).

```bash title="Add the package"
dotnet add package Switchknife.Migrations
```

```csharp title="Run the migrations"
var migrator = new DatabaseMigrator(connectionString, typeof(Program).Assembly, logger);
migrator.Run();   // creates the database when missing, runs what is new, returns the names it ran
```

`Run` creates the database if it does not exist, runs each embedded script whose name passes `ScriptFilter` and is not journalled, each in its own transaction, and logs `Database schema is up to date ({Applied} script(s) applied).`

## MigrationOptions

| Option | Default | Use |
|---|---|---|
| `ScriptFilter` | name contains `.Migrations.` | Pick another folder, or migrate only up to a script |
| `Transaction` | `PerScript` | `None` for statements PostgreSQL refuses inside a transaction |
| `DbUpInformationLevel` | `Information` | The level of DbUp's information lines |
| `JournalSchema` | `public` | A schema for the journal table, created if missing |
| `JournalTable` | `schemaversions` | The journal table's name |

A failed script throws `InvalidOperationException` naming the script; see [Troubleshooting](troubleshooting.md#a-migration-throws-database-migration-failed). The changelog lists `JournalSchema` and `JournalTable` as unreleased, so they may not be in the nuget.org version.

## Limits

- PostgreSQL only, scripts embedded in one assembly. DbUp script variables and code scripts are not exposed.
- No down migrations and no locking between processes: run one migrator per database at a time.
- Synchronous, as DbUp is.
