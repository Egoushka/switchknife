---
title: "Hosting"
description: "PollingService, a BackgroundService that polls on a timer, backs off on failure and never stops the host."
order: 13
section: "Reference"
---

`Switchknife.Hosting` has `PollingService`. Since .NET 6 an exception that leaves `ExecuteAsync` stops the whole host by default; this base class catches what a poll throws, logs it, backs off and tries again. Full text: [package README](../../src/Switchknife.Hosting/README.md).

```bash title="Add the package"
dotnet add package Switchknife.Hosting
```

```csharp title="A poller"
public sealed class FeedPoller(FeedClient feeds, TimeProvider time, ILogger<FeedPoller> logger)
    : PollingService(time, logger)
{
    protected override string Name => "feeds";
    protected override TimeSpan Interval => TimeSpan.FromMinutes(5);
    protected override Task PollAsync(CancellationToken cancellationToken) => feeds.FetchNewAsync(cancellationToken);
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<FeedPoller>();
```

## What the loop does

1. Polls once on start, then waits. There is no initial delay and no jitter.
2. After a poll that returns: calls `OnSucceededAsync`, then waits `Interval`.
3. After a poll that throws: logs a warning `{Name} poll failed ({Failures} in a row); next poll in {Delay}`, calls `OnFailedAsync(exception)`, then waits the interval doubled per consecutive failure after the first, at most `MaxBackoff`. One success resets the count.
4. A hook that throws is logged as an error, `{Name} {Hook} failed`, and the loop goes on.
5. When the host stops, the poll or wait in progress is cancelled and `ExecuteAsync` returns without an error.

## Members

| Member | Required | Use |
|---|---|---|
| `Name` | yes | Names the loop in every log line |
| `Interval` | yes | The wait after a success; read before every wait |
| `PollAsync(ct)` | yes | One poll; throw to report a failure |
| `MaxBackoff` | no, 5 minutes | Cap on the wait after failures |
| `OnSucceededAsync(ct)`, `OnFailedAsync(exception, ct)` | no | Record health |

## Limits

- One poll at a time; the period is the poll's duration plus the wait.
- No scope per poll: resolve scoped services with `IServiceScopeFactory` inside `PollAsync`.
- `Interval` and `MaxBackoff` are not validated.
- Every wait uses the `TimeProvider` you pass, so `FakeTimeProvider` drives the loop in tests.
