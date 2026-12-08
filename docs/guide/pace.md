---
title: "Pace"
description: "A pacing engine with no I/O for one AI subscription's weekly allowance shared by several programs. Not yet on nuget.org."
order: 19
section: "Reference"
---

`Switchknife.Pace` is the pacing engine for one AI subscription that several programs share. It does no I/O: you feed it meter readings and usage, and ask whether a program may start. Time comes from the `TimeProvider` you pass. Full text: [package README](../../src/Switchknife.Pace/README.md); design: [ADR 0004](../../docs/adr/0004-pace-engine.md).

> [!NOTE]
> The changelog lists version 0.1.0 but no release tag existed and the package was not on nuget.org when this page was written. Build it from a clone: see [Quickstart](quickstart.md#build-a-package-that-is-not-published).

```csharp title="Admit, report, read status"
var policy = new Policy
{
    Consumers = new Dictionary<string, ConsumerPolicy> { ["nightly-review"] = new(Share: 0.25) },
    Mode = PaceMode.Observe,
};
var ledger = new Ledger(policy, TimeProvider.System);
ledger.Observe(new MeterReading(MeterWindow.SevenDay, utilization: 0.42, resetsAt));
var admission = ledger.Admit(new AdmitRequest("nightly-review", EstimateUsd: 0.80));
ledger.Report(new UsageReport("nightly-review", new Dictionary<string, double> { ["model"] = 0.74 }, admission.LeaseId));
var status = ledger.Status();
```

## Ideas

- Each consumer has a share of the week. Its pace line is `share x elapsed / 7 days`, so unused allowance carries forward.
- States, first match wins: `Limited`, `Stale` (newest reading older than `StaleAfter`, 6 hours by default), `OverPace`, `Ok`.
- In `Observe` mode `Admit` always allows and `Would` says what `Enforce` would answer: `Allow`, `Hold`, `Api` or `Cheap`.
- An allowed job reserves its estimate as a lease until a report names it or `LeaseTtl` passes.
- The consumer named `Policy.Owner` is measured and never gated.
- `Snapshot()` returns plain data; pass it to the constructor to continue after a restart.
- Thread-safe, with no dependencies beyond the base library.
