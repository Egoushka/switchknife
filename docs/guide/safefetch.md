---
title: "SafeFetch"
description: "Fetch a URL that untrusted input named without reaching the host's own network. Not yet on nuget.org."
order: 20
section: "Reference"
---

`Switchknife.SafeFetch` fetches a URL that untrusted input named (a link in a feed item, a pasted URL, a redirect target) without letting it reach the host's own network. Full text: [package README](../../src/Switchknife.SafeFetch/README.md).

> [!NOTE]
> This package was not on nuget.org when this page was written. Build it from a clone: see [Quickstart](quickstart.md#build-a-package-that-is-not-published).

```csharp title="Fetch a page"
var http = new HttpClient(GuardedFetcher.CreateHandler());
var fetcher = new GuardedFetcher(http, new SafeFetchOptions { UserAgent = "my-app/1.0 (+https://example.com/bot)" });

var page = await fetcher.FetchAsync(new Uri(link), ct);
if (page.Ok)
    var text = ReadableText.Extract(page.Body!, maxChars: 20_000);
```

## Two layers

`GuardedFetcher` checks the URL before any request and at every redirect: `http` or `https` only, port 80 or 443, no credentials in the URL, no private address literal, at most three redirects, never `https` to `http`. `GuardedConnector` resolves the name once, refuses the connection if any answer is not a global unicast address, and connects to the address it checked.

## Outcomes

Every outcome is a `FetchResult`; only your own cancellation throws. `Outcome` is one of `Ok`, `Refused`, `Blocked`, `BadType`, `TooManyRedirects`, `Failed`, `CapReached`, `Cached`, `NotModified`, `TooLarge`.

| | `FetchAsync` (page) | `FetchFeedAsync` (feed) |
|---|---|---|
| Content type | HTML, XHTML or plain text, else `BadType` | any |
| Body cap | cut at `MaxPageBytes` (1 MB) | over `MaxFeedBytes` (5 MB) is `TooLarge` |
| Conditional GET | no | sends `FeedConditions`; 304 is `NotModified` |
| `BlockedHosts` | `Blocked` | ignored |
| `IFetchQuota` | one taken per fetch; none left is `CapReached` | never taken |
| A failure | `Cached` for `FailureMemory` (24 h) | parks nothing |

Both wait one `HostGap` (1 s) per host; the `Timeout` (10 s) starts after that wait.

## Limits

- Politeness and failure tables are in memory, per instance: register one `GuardedFetcher` per process.
- No robots.txt and no JavaScript rendering.
- The connector judges the addresses, not the system resolver.
