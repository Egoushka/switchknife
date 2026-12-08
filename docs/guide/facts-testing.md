---
title: "Facts.Testing"
description: "A scripted fact extractor and a gold-set scorer, so extraction code is tested without calling a model."
order: 12
section: "Reference"
---

`Switchknife.Facts.Testing` has test doubles for [Facts](facts.md). It depends only on `Switchknife.Facts`, not on a test framework. Full text: [package README](../../src/Switchknife.Facts.Testing/README.md).

```bash title="Add the package"
dotnet add package Switchknife.Facts.Testing
```

## ScriptedExtractor

```csharp title="Replay a reply, then an error"
var extractor = new ScriptedExtractor(
    """{"facts":[...]}""",
    new TimeoutException("the model did not answer"));

var first = await store.ExtractAsync(extractor, episode, context);
Assert.Equal(ExtractionStatus.Ingested, first.Status);
Assert.Equal(1, extractor.Calls);
```

- `new ScriptedExtractor(step, step, ...)`: the n-th call runs the n-th step; when the steps run out, the last one keeps answering. A `string` is a model reply (reported as model `scripted`), an `ExtractorResponse` is returned as given, an `Exception` is thrown and becomes a failed episode.
- `new ScriptedExtractor(async token => response)`: answers every call; wait on the token to simulate a hanging model.
- `Calls` and `Requests`: how many calls were made and each `ExtractionRequest`, in arrival order. Recording is thread-safe.

## Gold set scoring

`GoldRunner.RunAsync(extractor, cases)` asks the extractor about each `GoldCase`; `GoldScorer.Score(gold, results)` scores facts you already have. An expected fact matches when every anchor group has an alternative inside the emitted fact's subject, text, value or object. An item with no facts is a negative: any fact emitted for it makes it not clean. Loading the gold set from JSON is your job (pass your own `JsonTypeInfo`).
