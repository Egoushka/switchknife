---
title: "Journal"
description: "A durable step journal on SQLite: record a side effect's intent before it runs and its result after, so a restart can finish or clean up."
order: 14
section: "Reference"
---

`Switchknife.Journal` is for processes that must survive a restart in the middle of their work. A step is one side effect with a stable key inside a flow. Full text: [package README](../../src/Switchknife.Journal/README.md).

```bash title="Add the package"
dotnet add package Switchknife.Journal
```

```csharp title="Run a step"
await using var journal = await StepJournal.OpenAsync("state/journal.db");

var container = await journal.RunAsync("batch-7", "prep/task-3", async (step, ct) =>
{
    var name = $"prep-{step.Flow}-task-3";
    if (step.Resumed)
        await engine.RemoveIfExistsAsync(name, ct);
    return await engine.CreateAndStartAsync(name, ct);
}, MyJson.Default.ContainerInfo);

var leftovers = await journal.UnfinishedAsync();   // on start: what a crash left mid-step
```

## Behaviour

- A completed key never runs again; its recorded result comes back.
- A key whose earlier attempt recorded its intent and never its outcome runs again with `Resumed = true`.
- A step that throws is recorded as failed and rethrown; the next run of the key is a fresh attempt.
- `ResetAsync(flow, key)` removes a completed or failed step's record so the key runs as a first attempt. It throws on a step that is still started.

## Events

Events are per flow (`AppendEventAsync`, `ReadEventsAsync`). A store that implements `IEventFeed` (`SqliteStepStore` and `PgStepStore` do) also gives one stream over every flow: keyed idempotent appends, batches in one transaction, an optional indexed tag, and a `Signal` raised after commit. The signal covers one store instance; a reader in another process polls. Wait with a timeout and re-read.

## Guarantees and limits

- A step runs at least once; its result is recorded at most once. Make each step safe to repeat for its key.
- Every commit is synced to disk (`synchronous = FULL`, WAL).
- One process owns a SQLite journal file. For several processes use [Journal.Postgres](journal-postgres.md).
- A SQLite file at schema version 1 upgrades to 2 on first open; an older library then refuses it.
- Not a workflow engine: no timers, scheduling or distribution.
