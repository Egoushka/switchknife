# CLAUDE.md — switchknife

Public MIT repository of small .NET 11 libraries, one package per folder under `src/`. Consumers: chargehand (public) and the owner's other services.

## Commands

```bash
dotnet build -c Release -warnaserror   # analyzers, AOT and trim warnings are errors
dotnet test                            # xUnit v3 on Microsoft.Testing.Platform
dotnet format --verify-no-changes
scripts/aot-smoke.sh                   # publishes samples/Switchknife.AotSmoke with Native AOT and runs it
```

Dev builds skip the Roslyn analyzers when `DOTNET_FAST_COMPILE=1` (the devbox `dotnet` shim sets it outside CI); `DOTNET_FAST_COMPILE=0 dotnet build` runs them locally. CI always runs them.

## Rules

- A package has no chargehand or other consumer types in it; it enters here when a second project needs it, or when chargehand needs it and it has nothing chargehand-specific.
- Every package: `IsAotCompatible`, no reflection-based JSON (callers pass `JsonTypeInfo<T>`), a case in `samples/Switchknife.AotSmoke`, a README, tests in `tests/<Package>.Tests`.
  Exception: a test-support package (`Switchknife.Testing.*`) whose dependencies lack AOT support sets `IsAotCompatible` false and has no AOT smoke case.
- Versions come from tags only (MinVer, `<MinVerTagPrefix>` per project). Never put a `<Version>` in a project.
- Package versions live in `Directory.Packages.props`. Actions are pinned by commit SHA.
- Public repository: no hostnames, IP addresses, key names, home paths or employer names in any file.
- Commits: Conventional Commits.
- Architecturally significant decisions get an ADR under `docs/adr/`, numbered, one per decision.

## CI gate

The only required status check is `fast-tier`. `ws ship` posts it after the local fast tier; a fork or Dependabot PR runs the full CI instead. The full suite also runs once on push to main.
