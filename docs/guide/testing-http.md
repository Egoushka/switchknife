---
title: "Testing.Http"
description: "A stub HttpMessageHandler for tests that records each request with its body and headers."
order: 21
section: "Reference"
---

`Switchknife.Testing.Http` is a stub `HttpMessageHandler` for tests of code that takes an `HttpClient`. It depends on nothing beyond the base class library and not on a test framework. Full text: [package README](../../src/Switchknife.Testing.Http/README.md).

```bash title="Add the package"
dotnet add package Switchknife.Testing.Http
```

```csharp title="Stub a response and assert on the request"
var stub = new StubHttpHandler((request, body) => StubHttpHandler.Json("""{"number":7}""", HttpStatusCode.Created));
var client = stub.Client("https://api.example.test/");

var (method, uri, requestBody, headers) = Assert.Single(stub.Requests);
```

## Members

- `new StubHttpHandler((request, body) => response)`: the body is read once and passed as a string. The function may throw to simulate a dropped connection.
- `new StubHttpHandler(async (request, body, ct) => response)`: for responses that wait.
- `StubHttpHandler.Sequence(reply1, reply2, ...)`: the n-th request gets the n-th reply; the last one keeps answering.
- `Requests`: every request in arrival order as `RecordedRequest(Method, Uri, Body, Headers)`, still readable after the caller disposed it. Recording is thread-safe.
- `StubHttpHandler.Json(json, status = 200)`: a JSON response.
- `Client(baseAddress?)`: an `HttpClient` over the stub.

There is no routing table: use a `switch` on method and path inside the function.
