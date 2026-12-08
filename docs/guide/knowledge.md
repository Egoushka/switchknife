---
title: "Knowledge"
description: "Retrieval over Facts and an ideas chain with a promotion gate, board and approval items. Not yet on nuget.org."
order: 16
section: "Reference"
---

`Switchknife.Knowledge` is a knowledge kit over [Facts](facts.md). It never calls a model or the network. Full text: [package README](../../src/Switchknife.Knowledge/README.md); design: [ADR 0005](../../docs/adr/0005-knowledge-kit.md).

> [!NOTE]
> The changelog lists this package as unreleased and it was not on nuget.org when this page was written. Build it from a clone: see [Quickstart](quickstart.md#build-a-package-that-is-not-published).

## Retrieval

```csharp title="Search several Facts namespaces"
var search = new KnowledgeSearch(dataSource, ["prior-art", "notes"]);
var hits = await search.SearchAsync("How do we stop many clients retrying a failing service at once?", limit: 10);
```

- The question's content words are weighted by idf and joined by OR, with prefix match.
- Facts are fused by reciprocal rank, then summed per subject entity.
- Each namespace is searched on its own and the lists are fused.
- Pass an embedding (`vector`, `model`) to add a vector list. `knownAt` asks what the database believed at that instant.

The stage K0 benchmark ended at a stop line; the figures are in [the benchmark note](../../docs/benchmarks/knowledge-k0.md).

## Ideas chain

- `IdeaStore` writes ideas to a `FactsStore` in namespace `ideas`. Call `InitializeAsync()` once to define the predicates.
- An idea enters as a `seed` with only text and a source. Promotion to `testing` needs a value kind, a value hypothesis and a cheapest test; `IdeaValidator.Validate` returns rejection codes and field names, never text from the draft.
- Statuses move `seed`, `testing`, `validated`, `earning`; `killed` can be reached from any status.
- `StartExperimentAsync`, `RecordResultAsync`, `RecordEarnedAsync`, `ChainAsync` and `BoardAsync` record and read the chain.
- `GitHubIssueAdapter` turns an `issues` webhook payload or REST issue into an episode. It never calls GitHub.
- `KnowledgeTools.All(ideas)` returns the definitions of `knowledge_idea` and `knowledge_board`; the host registers them behind [McpGuard](mcp-guard.md).
- `KnowledgeApprovals` builds two approval items and applies signed decisions. The README describes the checks.
