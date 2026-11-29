---
name: rm-coding-build-repo-config-companion
description: redmuffin.Blazor.StaticWeb build, test, publish, and device rules. Load when building, testing, or publishing that repo. General .NET build conventions live in rm-coding-build-repo-config.
purpose: Repo-specific build, publish, and device rules for redmuffin.Blazor.StaticWeb.
---

# rm-coding-build-repo-config-companion

This skill is the companion to `rm-coding-build-repo-config`. The global skill owns the general routine; this one owns only what is unique to redmuffin.Blazor.StaticWeb. Where the two conflict, this skill wins for this repo.

## WHEN TO LOAD

Load this skill when you build, test, or publish redmuffin.Blazor.StaticWeb, or when you edit its publish, fingerprint, or device configuration.

## Build and test

The pre-commit build and test gate lives in `AGENTS.md`, and you run it before every commit. SCSS compilation belongs to `rm-dev-toolchain`: never invoke sass outside its workflows, because a second watcher corrupts the output.

## Publish

Publish through the full production build in `rm-dev-toolchain`, and never publish with `--no-build`, because fingerprinting needs the whole pipeline. Keep the `#[.{fingerprint}]` placeholders in `index.html` intact; MSBuild replaces them during `dotnet publish`. Leave the custom `AfterTargets="Publish"` target in the Blazor `.csproj` in place. That target fingerprints the CSS, regenerates the compressed files, and rewrites `index.html`, because the Blazor SDK fingerprints no CSS in standalone WASM by design.

```html
<script src="_framework/blazor.webassembly#[.{fingerprint}].js"></script>
```

## Target frameworks

All projects in this repo target `net10.0`. SWA managed functions support `dotnet-isolated:10.0`, verified on 2026-10-17, so the Api no longer needs a lower target. When the Api target framework changes, `apiRuntime` in `staticwebapp.config.json` and `api-version` in the workflow change with it. Never bump a target framework as part of a config edit.

## WASM mobile (iOS Safari)

This repo defines no browser support floor, so no WASM compatibility property is policy here. Before you set any property listed in `rm-coding-ui-blazor` → `references/dotnet10-blazor.md`, ask the repo owner; never apply one unprompted.
