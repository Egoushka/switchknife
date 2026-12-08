---
title: "Facts"
description: "Bi-temporal facts in your own PostgreSQL: what was true at T, as known at K, with retraction, purge, search and an extraction kit."
order: 11
section: "Reference"
---

`Switchknife.Facts` keeps facts in your PostgreSQL database with two timelines: when a fact was true in the world (`valid`) and when your database learned it (`recorded_at`, `retired_at`). Rows are never edited. A new value ends the old one by retiring it, so both "what was true on 1 March" and "what did we believe on 1 March" have an answer. The full API text is in the [package README](../../src/Switchknife.Facts/README.md); the design is [ADR 0001](../../docs/adr/0001-facts-library.md).

## Install and set up

```bash title="Add the package"
dotnet add package Switchknife.Facts
```

Run `Migrations/0001_facts.sql` once per database. It needs the `btree_gist` extension. With [Migrations](migrations.md) you can run `FactsSchema.Scripts` through a `DatabaseMigrator`.

```csharp title="Store, predicate, entity, ingest, read"
var facts = new FactsStore(dataSource, "my-app");   // the namespace
await facts.DefinePredicateAsync("lives_in", Cardinality.One);
var anna = await facts.EnsureEntityAsync("person", "Anna", externalRef: "app:people/7");

await facts.IngestAsync(new NewEpisode("note", "note-1", contentHash),
    [new NewFact(anna, "lives_in", "Kyiv", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))]);

var now = await facts.AsOfAsync(anna, "lives_in", validAt: DateTimeOffset.UtcNow);
var rows = await facts.HistoryAsync(anna, "lives_in");
```

`Cardinality` is `One` (one value at a time), `Many` (values coexist) or `Event` (a point in time).

## Main operations

| Method | What it does |
|---|---|
| `IngestAsync` | Writes an episode and its facts; the same source, ref and hash is a no-op reported as `Duplicate` |
| `AsOfAsync`, `CurrentAsync`, `HistoryAsync` | Read by valid time and by what was known when |
| `RetractAsync`, `RestoreAsync` | Retire a fact so it is never written again; lift that |
| `SupersedeAsync` | Close a `Many` fact by naming its replacement |
| `PurgeSourceAsync`, `VerifySlotAsync` | Delete a source for privacy by replay; check a slot against a replay |
| `ExplainAsync` | Sources, trust, version, retraction and successors of one fact |
| `QueryAsync`, `WhileAsync` | Query validity windows by Allen's interval relations |
| `SetEmbeddingsAsync`, `NearestAsync` | Store your vectors; find the nearest by cosine |
| `SearchAsync` | Full text and vectors fused by reciprocal rank |
| `ExtractAsync` | Run an extractor through the kit's prompt, parser and validator |

## Guarantees

- Only `retired_at`, `retired_reason` and `superseded_by` are written after the insert.
- An exclusion constraint refuses two live, overlapping rows for one subject and predicate, even from raw SQL.
- The ingest clock is the only `recorded_at`; a future `knownAt` throws.
- One store never reads another namespace's facts.

## Extraction kit

The library never calls a model. `ExtractionPrompt.Build`, `ExtractionParser.TryParse` and `ExtractionValidator.Validate` give you the prompt, the output schema, a parser and a validator. Test extraction code with [Facts.Testing](facts-testing.md).

## Not in 0.1.0

Entity resolution beyond exact names, entity merge and tool definitions for agents. The README lists measurements in its Measured section; the method is in [the benchmark plan](../../docs/benchmarks/facts-library.md).
