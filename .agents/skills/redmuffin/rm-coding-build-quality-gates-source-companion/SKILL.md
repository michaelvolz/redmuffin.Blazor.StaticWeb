---
name: rm-coding-build-quality-gates-source-companion
description: QualityGates tool source home, build, feed, and wiring. Load when developing the QualityGates product source itself. General gate patterns live in rm-coding-build-quality-gates-source.
purpose: Repo-specific home and procedures for the QualityGates tool source.
---

# rm-coding-build-quality-gates-source-companion

This skill is the companion to `rm-coding-build-quality-gates-source`. The global skill owns the gate patterns and the CLI conventions; this one owns only where the tool source lives and how it ships. That source sits in this repo under `tools/`, with its own solution and its own `global.json` pin.

## Build and test

Run every tool-source command from `tools/`:

```bash
dotnet build src/redmuffin.Tools.QualityGates --verbosity quiet
dotnet run --project tests/redmuffin.Tools.QualityGates.Tests
```

To verify the whole tool, run `dotnet clean`, then `dotnet build`, then the test run above. Run `dotnet format` from the root of the tools solution, and never pass `--severity info`.

When you work on the tool itself, run it from source instead:

```bash
cd tools
dotnet run --project src/redmuffin.Tools.QualityGates -- <gate> [options]
```

## Feed

The global `quality-gates` command installs from a private local feed in this repo, mapped through `tools/nuget.config`; the tool is not published to NuGet.org. Pack and update the global command only after you change the package version, following the private-feed procedure in `rm-sysadmin`.

## Project structure

```
tools/
├── global.json                        .NET 10 SDK pin
├── redmuffin.Tools.slnx               Separate solution
├── src/redmuffin.Tools.QualityGates/
│   ├── Program.cs                     CLI root
│   ├── Commands/                      CLI wiring + handlers (one per gate)
│   ├── Analysis/                      Gate engines (CC, coverage, mutation, etc.)
│   └── Models/                        YAML config parsing
├── tests/redmuffin.Tools.QualityGates.Tests/
│   ├── Commands/                      Handler + composition tests
│   ├── Analysis/                      Per-gate unit tests
│   └── Fixtures/                      Coverage XML + MutationTarget project
└── quality-gates/                     Architecture rules config
```

## New-gate wiring

A new gate follows the shape of `CrapCommand` and `CrapHandler` exactly. Wire it into `Program.cs` with `rootCommand.Subcommands.Add(XxxCommand.Create());`, and hook it into `AllCommand.cs` with the flags it needs. When the gate executes real test projects, add fixture projects under `tests/.../Fixtures/`.
