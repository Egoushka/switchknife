---
title: "Journal.Postgres"
description: "A Journal step store on PostgreSQL that leases a row, so many processes share one steps table."
order: 15
section: "Reference"
---

`Switchknife.Journal.Postgres` provides `PgStepStore`, an `IStepStore` for [Journal](journal.md) on PostgreSQL. It leases a row (`lease_until`) instead of using an in-process semaphore, so two processes claiming one key agree on which runs the step. Full text: [package README](../../src/Switchknife.Journal.Postgres/README.md); design: [ADR 0002](../../docs/adr/0002-journal-postgres-step-store.md).

> [!NOTE]
> This package was not on nuget.org when this page was written. Build it from a clone: see [Quickstart](quickstart.md#build-a-package-that-is-not-published).

## Use

```csharp title="Open a journal on PostgreSQL"
await using var dataSource = NpgsqlDataSource.Create(connectionString);
await using var journal = StepJournal.Open(new PgStepStore(dataSource));
```

The rest of the code is the same as for SQLite.

## Schema

`PgStepStoreSchema.Sql` holds every script under `Migrations/` in order: `0001_steps.sql`, then `0002_event_stream.sql`. They create `steps` and `step_events`. Each script is idempotent. Run them with your own migrator or with [Migrations](migrations.md). `PgStepStore` does not create or alter these tables itself.

## Options

| Option | Use |
|---|---|
| `Lease` | How long a claim lasts; make it longer than your slowest step |
| `Retries` | How many times to wait out another process's lease |
| `Backoff` | The wait between those retries |

```csharp title="StepOptions"
new PgStepStore(dataSource, options: new StepOptions
{
    Lease = TimeSpan.FromSeconds(30),
    Retries = 50,
    Backoff = TimeSpan.FromMilliseconds(200),
});
```

When all retries are used up while another process holds the lease, `TimeoutException` is thrown. A lease left by a crashed process expires and the next claim resumes it.

## Exactly once in your transaction

`RunInTransactionAsync(transaction, flow, key, step, jsonTypeInfo)` writes a step's result in your own transaction instead of taking a lease. A key already completed returns its recorded result and does not run again.

## Limits

- PostgreSQL only (`NpgsqlDataSource`); the store does not own or dispose it.
- The event signal is in-process; across processes, poll.
