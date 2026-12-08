---
title: "McpGuard"
description: "Origin, bearer token and host checks for an MCP endpoint on streamable HTTP, or any endpoint only non-browser clients call."
order: 17
section: "Reference"
---

`Switchknife.McpGuard` guards an ASP.NET Core endpoint with three checks. It has no dependency on the MCP SDK. Full text: [package README](../../src/Switchknife.McpGuard/README.md).

```bash title="Add the package"
dotnet add package Switchknife.McpGuard
```

```csharp title="Guard an MCP endpoint"
app.MapMcp("/mcp").RequireMcpGuard(app.Configuration["Mcp:Token"]);
```

## Checks

| Method | Refuses with | When |
|---|---|---|
| `RequireMcpGuard(token)` | 403 | the request has any `Origin` header |
| `RequireMcpGuard(token)` | 401 | `Authorization` is not exactly `Bearer {token}`, or the token is null or empty |
| `RejectOrigin()` | 403 | the request has any `Origin` header; use it beside your own authentication |
| `AllowHosts(...)` | 403 | the `Host` header is not in the list, or is missing |

Refused requests get the status code and an empty body. The token is compared in fixed time. A null or empty token refuses every request, so a missing setting closes the endpoint.

```csharp title="Origin check beside your own auth, and a host allow-list"
app.MapMcp("/mcp").RequireAuthorization("read").RejectOrigin();
app.MapMcp("/mcp").RequireMcpGuard(token).AllowHosts("localhost", "127.0.0.1", "[::1]");
```

An `AllowHosts` entry without a port admits that host on any port; `localhost:5000` admits port 5000 only. Names compare ignoring case.

## Limits

- One static token. Rotate it by restarting with a new value.
- The token's length is not hidden: the comparison is fixed-time for equal lengths only.
