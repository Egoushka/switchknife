# Changelog

Each package is versioned on its own by a tag `<package>/v<version>`. Entries are per package, newest first.

## Switchknife.Facts 0.2.2 (2026-12-26)

Builds for net10.0 and net11.0; the net10.0 build depends on Npgsql 10.x, the net11.0 build on Npgsql 11.x. Carries the 0.2.1 fix below: 0.2.1 never reached nuget.org.

## Switchknife.Facts 0.2.1 (2026-12-06)

Fix: `TextListAsync` ORs the question's words (`to_tsquery`, ranked by `ts_rank_cd`) instead of ANDing them with `plainto_tsquery`, so a question matches a fact that holds some of its words and more matching words rank higher. Hybrid search no longer collapses to vector-only (ADR 0006). No schema change (#92, #95).

## Switchknife.Facts.Testing 0.2.0 (2026-11-15)

`GoldScorer` and `GoldRunner`: score an extractor against a gold set (items recalled, fact recall, strict precision, negatives clean, kind and deadline accuracy), with feed-eater's frozen match rule. Spec: [`docs/specs/2026-11-15-facts-goldset.md`](docs/specs/2026-11-15-facts-goldset.md).

## Switchknife.Facts 0.2.0 (2026-11-14)

`SupersedeAsync` closes a fact by naming the fact that replaces it (the old row is kept, with the successor's id and the time), `CurrentAsync` answers "what do we believe now", and `QueryAsync` / `WhileAsync` query validity windows by Allen's interval relations. No schema change. Spec: [`docs/specs/2026-11-14-facts-supersession-intervals.md`](docs/specs/2026-11-14-facts-supersession-intervals.md).

## Unreleased: Switchknife.Knowledge

`KnowledgeSearch`: per-namespace fan-out, idf-weighted OR full text, entity-level grouping and reciprocal-rank fusion across namespaces over Switchknife.Facts, plus the `Switchknife.Knowledge.Bench` harness (`recall`, `latency`). Stage K0 of [ADR 0005](docs/adr/0005-knowledge-kit.md); the stop line fires (0.234 recall@10 on the rebuild, 0.232 on the production corpus, against 0.27), see [`docs/benchmarks/knowledge-k0.md`](docs/benchmarks/knowledge-k0.md).

## Unreleased: Switchknife.Migrations

`JournalSchema` and `JournalTable` on `MigrationOptions` (#63), so an app and a library (or two libraries) migrating the same database do not share DbUp's default `schemaversions` table. A configured schema is created with `CREATE SCHEMA IF NOT EXISTS` before any script runs, even one that would create that schema itself.

## Switchknife.Pace 0.1.0 (2026-10-29)

First release. A pacing ledger for one AI subscription's weekly allowance, with no I/O, designed in [ADR 0004](docs/adr/0004-pace-engine.md) for [subgate](https://github.com/Egoushka/subgate).

- **Ledger** (#36): the plan's weekly meter and its week (keyed by the meter's own reset, kept eight weeks), a pace line per consumer (`share × elapsed ÷ 7 days`, unused allowance carries forward), states `Ok`, `OverPace` (a consumer, and the account backstop), `Limited` until a reported reset and `Stale`, leases that reserve an admitted job's estimate until it reports or expires, running session totals, observe and enforce modes, `Snapshot` and restore. `TimeProvider` throughout; the owner is measured and never gated.
- **Attribution** (#37): an apportioned and a calibrated estimate of each consumer's share of the account-wide meter, k fitted only in quiet hours, switching when reported use stops explaining the meter. Simulated week, 40 seeds, six cells: worst consumer p95 error 1.4 to 1.6 points of the week (limit 5); apportioning alone would be 7 to 21 points when the owner's use goes unreported.

Native AOT compatible, no dependencies beyond the base library.

## Switchknife.Facts.Testing 0.1.0 (2026-10-28)

First release (#30). `ScriptedExtractor`, an `IFactExtractor` that replays queued model replies or errors and records each request in `Requests`, so code that extracts facts runs through the full `ExtractAsync` pipeline without calling a model. No test-framework dependency, Native AOT compatible. Depends on Switchknife.Facts 0.1.0.

## Switchknife.Facts 0.1.0 (2026-10-28)

First release. Bi-temporal facts in your own PostgreSQL, designed in [ADR 0001](docs/adr/0001-facts-library.md).

- **F1, typed core** (#16): episodes, entities, cardinality-typed predicates (`One`, `Many`, `Event`) that supersede by clipping, `AsOfAsync` ("true at T, as known at K") and `HistoryAsync`, an exclusion constraint for one live value per slot, embedded schema for `Switchknife.Migrations`, Native AOT smoke case.
- **Vector storage** (#17, #18, #19): `SetEmbeddingsAsync` and `NearestAsync` on a sign-bit scan with an int8 rerank, no `vector` extension needed (ADR 0003); gates G3 and G4 held in 10 of 10 runs.
- **F2, write path** (#20, #21): closed ranges, entity objects, retraction, trust, changed sources; purge of a source by slot replay with a replay integrity check.
- **F3, retrieval** (#22, #23, #24): `ExplainAsync` (why a fact is believed: its sources with extractor and model, its retraction, and the rows it replaced or was replaced by) and `SearchAsync`, full-text and vector search fused by reciprocal rank.
- **F5, extraction** (#25, #26, #27): a provider-neutral extraction kit (prompt, JSON schema, parser, validator), `ExtractAsync` and `IngestExtractedAsync`, failed episodes recorded with a code, extractor and model stored on the episode.

Measured at 50,000 facts on PostgreSQL 18 in a 384 MB container: nearest p95 27.5 ms (limit 50), embeddings 76.8 MB (limit 100), ingest p95 21.2 ms (limit 30), on a loaded laptop. The F2, F3 and F5 pull requests list a one-line mutation that turns each new test red (23 of 23 in #27).

Not in this release: entity resolution and merge (F4), tool definitions (F6). The scripted extractor ships as `Switchknife.Facts.Testing`.
