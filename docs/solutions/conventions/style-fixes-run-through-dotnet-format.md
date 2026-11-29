---
title: Style fixes run through dotnet format
date: 2026-11-29
category: conventions
module: build-tooling
problem_type: convention
component: tooling
severity: medium
applies_when:
  - "A build reports an IDE style rule such as IDE0045 or IDE0046 that has a code fix."
  - "A StyleCop or Roslyn analyzer offers a Fix All for a mechanical rule."
  - "A manual edit would only retype a transformation the formatter applies."
tags:
  - dotnet-format
  - editorconfig
  - code-style
  - stylecop
  - sa1143
  - csharpier
  - analyzer-fixes
---

# Style fixes run through dotnet format

## Context

On 2026-11-29 the repo raised
`dotnet_style_prefer_conditional_expression_over_assignment` and
`dotnet_style_prefer_conditional_expression_over_return` to `warning`, and set
`EnforceCodeStyleInBuild=true` so `dotnet build` runs them. The two rules
reported IDE0045 and IDE0046 across several projects. Rewriting those
conditionals by hand would have repeated a transformation Roslyn already
performs, one site at a time, with a fresh chance of error at each.

`dotnet format style --diagnostics IDE0045 IDE0046 --no-restore` applied both
rules across the whole solution in one pass. A hand edit was needed only where
the code fix could not produce a shape that survives csharpier and StyleCop.

## Guidance

Run the settings-aware formatter before editing a style violation by hand.

```powershell
dotnet format style --diagnostics IDE0045 IDE0046 --no-restore
```

Use `dotnet format analyzers --diagnostics <ID>` for analyzer rules that ship
a code fix, and `dotnet format whitespace` for pure layout. Reserve hand edits
for the shapes this toolchain cannot express.

A hand edit must survive two formatters. csharpier runs on every agent write
and reflows conditional expressions, and StyleCop 1.3.180 checks the result
with SA1143. That rule accepts a single-line conditional, or an expanded
layout whose `?` and `:` lines are indented past the condition's last line
and whose continuation lines are indented past their operator. csharpier's
multiline layout does not always meet that bar, so prefer shapes with
single-line branches:

- Hoist a wrapping branch call into a local before the conditional.
- Hoist a lambda into a `Func<...>` local so the conditional passes the same
  delegate to `ConcurrentDictionary.GetOrAdd`.
- Express a chain of guard conditions as a switch expression.

Hoisting a value into a local, a logger for example, evaluates it on both
paths. Keep the hoisted expression side-effect free.

Verify with the analyzer version CI runs. The local pin can lag the PR that
introduces a rule, and SA1143 arrived with StyleCop 1.3.180.

```powershell
dotnet build redmuffin.Blazor.StaticWeb.slnx -p:NuGetAudit=false -p:StyleCopAnalyzersVersion=1.3.180
dotnet format style redmuffin.Blazor.StaticWeb.slnx --diagnostics IDE0045 IDE0046 --verify-no-changes --no-restore
```

## Why This Matters

A code fix applies one rule to every site in a single pass. The diff stays
small, the result does not drift between files, and no model output goes to
retyping a transformation the SDK performs for free. A hand pass also leaves
the untouched sites for the next session, which turns one build error into a
sequence of them.

The csharpier and SA1143 interaction is the part a formatter cannot settle
alone. A shape that satisfies only one of the two returns as a build error the
next time the file is touched. A shape that satisfies both survives every
later edit.

## When to Apply

- A new or raised `.editorconfig` style rule produces IDE diagnostics with a
  code fix.
- An analyzer reports a mechanical violation that supports Fix All.
- A proposed edit would change only syntax shape, with no behavior change.

## Examples

A wrapping constructor call becomes a local, and the conditional keeps
single-line branches:

```csharp
var serviceLogger = loggerFactory.CreateLogger<HealthCheckService>();
return useSyntheticData
    ? new SyntheticHealthCheckService()
    : new HealthCheckService(httpClientFactory, serviceLogger);
```

A chain of validation guards becomes a switch expression, which SA1143 does
not inspect:

```csharp
private string? GetValidationErrorOrNull() =>
    this switch
    {
        { Id: < 1 } => "ID must be a positive value.",
        { Title.Length: > 500 } => "Title cannot exceed 500 characters.",
        _ => null,
    };
```

## Related

- `.editorconfig` — the two `dotnet_style_prefer_conditional_expression_*`
  settings and their severity.
- `Directory.Build.props` — `EnforceCodeStyleInBuild` and
  `TreatWarningsAsErrors`.
- `docs/solutions/tooling-decisions/analyzer-warning-distribution-prioritization.md`
  — which analyzer categories justify a custom fixer.
