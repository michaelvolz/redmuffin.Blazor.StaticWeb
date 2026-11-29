# Concepts

Shared domain vocabulary for this project — entities, named processes, and status concepts with project-specific meaning. Seeded with core domain vocabulary, then accretes as ce-compound and ce-compound-refresh process learnings; direct edits are fine. Glossary only, not a spec or catch-all.

## Grok Build CLI

The native Grok agent harness (distinct from OpenCode/Cursor adapter modes). Surfaces direct tools (`read_file`, `search_replace`, `lsp`, `run_terminal_command`, etc.) when the active model is `grok-build`. Requires explicit `[features] lsp_tools = true` and model selection (or pin) for native `lsp` surface.

## .grok/

Per-project (and user) configuration directory for the Grok Build CLI harness. Holds `lsp.json` (language server definitions), `config.toml` (features, models, permissions), skills/, hooks/, etc. Project-level files take precedence for the current workspace.

## .grok/lsp.json

Project-level (or user-level) definition of language servers for the Grok `lsp` tool. Each entry names a server id (e.g. "roslyn"), `command` (absolute path on Windows for .cmd shims), `args`, `extensionToLanguage` mappings, and timeouts. Merged with precedence (project > user > plugins). Changes require a full CLI restart because servers are spawned at host/session init.

## roslyn-language-server (Grok)

The external Roslyn stdio language server (`Microsoft.CodeAnalysis.LanguageServer.exe`, typically exposed on Windows via a `.cmd` shim at `~/.local/bin/windows/roslyn-language-server.cmd`). Configured for C# (`.cs` → `csharp`) and Razor (`.razor` → `razor`). Requires `--stdio --autoLoadProjects` (or equivalent) plus the absolute shim path under direct-spawn harnesses. Emits `window/logMessage` "Language server initialized" on successful startup.

## direct spawn (agent tools)

The non-shell process launch mechanism used by the Grok Build CLI host for stdio-controlled children (language servers, etc.). Equivalent to .NET `ProcessStartInfo { UseShellExecute = false, RedirectStandard* = true }`. Does not resolve bare command names via `PATH` + `PATHEXT` on Windows; absolute paths (or .exe) are required for shims that are .cmd/.bat files.

## session restart (Grok config)

Requirement after changes to `.grok/lsp.json`, `[features]`, or `[models]` that affect tool surfaces or child servers. `grok inspect` re-reads from disk live and shows the current state, but the running host binds `lsp` (and similar) child processes only at TUI/session launch time.

## Manual daemon attach (agent-browser)

Start the agent-browser daemon detached from the agent harness with its stderr redirected to a file, then attach every session to that one daemon. The detach keeps the daemon alive after the command that started it exits, and the file redirect removes the closed-pipe write that would kill the daemon silently.

Reuse an already-attached daemon and launch it with the same flags and environment every time; a changed launch value restarts the daemon and loses the page. *Avoid: detached daemon spawn — that entry names the ConfigureAwaitFixer daemon, and the two processes live under different toolchains.*

## Karpathy Change Gate

Mandatory pre-mutation discipline in this repo: externalize (1) provable problem with cited data, (2) hypothesis, (3) test command via tool call; apply one bounded mutation; run the test; return to INVESTIGATE. Enforced via `rm-karpathy` skill before edits/writes/installs/config changes (git staging/commits during COMMIT_BATCH are exempt).

## docs/solutions/

Searchable archive of past solutions, bugs, best practices, and workflow patterns. Entries use YAML frontmatter (`module`, `tags`, `problem_type`, `date`, `component`, `severity`, track-specific fields) and are organized under category subdirectories (`tooling-decisions/`, `developer-experience/`, `workflow-issues/`, etc.). Relevant when implementing features, debugging, or making decisions in areas that already have documented learnings.

## ConfigureAwaitFixer (fixer)

The Roslyn-based CA2007 code fixer for this repo: rewrites awaits to add `.ConfigureAwait(false)` using the official analyzer’s CodeFix. Not a whitespace formatter. Prefer “fixer,” “CAF,” or “ConfigureAwaitFixer” over “formatter,” even when the harness routes it through a generic post-edit formatters list.

## Formatter (post-edit)

A source-rewriting tool in the post-edit pipeline (for example csharpier, `dotnet format`, prettier). csharpier, prettier, and `dotnet format whitespace` change layout only; `dotnet format style` and `dotnet format analyzers` also apply Roslyn code fixes for style and analyzer rules. Distinct from ConfigureAwaitFixer, which applies one analyzer’s fix at edit time. When diagnosing hangs, name the executable and subcommand (fixer vs which formatter), not a generic “formatter hung.”

## ConfigureAwaitFixer daemon

A long-lived local process that keeps MSBuildWorkspace and the official CA2007 analyzer warm and serves per-file fix requests over a named pipe. Clients use a short-lived `--fix` path; the daemon is not a fixed OS service and idle-exits after a period without requests. Built as WinExe (no console); health is the log file and process list, not a terminal window.

The daemon opens a project once and reuses it for the process lifetime: later fix requests look the project up by csproj path and use the already-open instance, including projects only ever pulled in as references — re-opening a project already part of the workspace is an error. The workspace only re-reads a project from disk after removing it, when it rejects an in-memory change such as a brand-new file that is not yet part of the evaluated project.

## Detached daemon spawn

Starting the ConfigureAwaitFixer daemon outside the agent harness Job Object so the warm process survives when the hook or terminal command that first needed it ends. On Windows this is demand-started via Task Scheduler rather than as a child of the client process; instance, log, and idle options cross that boundary as command-line arguments, not environment variables alone.

## Headless daemon observability

For ConfigureAwaitFixer after WinExe there is no daemon console: health is read from the daemon's lifecycle log (starts, requests, FATAL lines), the process list (a surviving `--daemon` process), the hook failure log for host-side timeouts, and the wall-clock gap between a cold and a warm `--fix` call. A missing console window is not a missing daemon.

## Hook-owned fixer delivery

Delivery model for ConfigureAwaitFixer: harness post-edit hooks invoke a published binary staged under the user’s local bin, not a NuGet `PackageReference` or MSBuild `.targets` import. Pack surface is off; restore for the main solution must not depend on the fixer existing in any package cache. Build-time targets are not a second safety net for this tool.

## Dual TFM stack

Retired multi-target layout: the Azure Static Web Apps Functions API ran on **net9.0** until SWA supported .NET 10 managed Functions, while the Blazor WASM app, launcher, and most tools ran on **net10.0**. Every project now targets **net10.0**, and the API is served by the `dotnet-isolated:10.0` managed Functions runtime. The dated solution records that reason about dual-TFM package policy stay valid for the era they describe.

## Shared Microsoft version property

`MicrosoftExtensionsVersion` in `Directory.Packages.props` — the MSBuild property that pins the Blazor/Components (and related Extensions) package family to one version under Central Package Management so Dependabot or manual bumps move the whole family together—including compile-time packages such as Components.Analyzers that participate in the restore graph.

## Central transitive pinning

CPM setting that applies central package versions to **transitive** dependencies as well as direct references. Without it, a safer direct pin (for example AngleSharp) does not override a vulnerable version pulled by a test framework such as bunit.

## Agent git boundary

Rule for this team’s agents: durable git writes (branch, stage, commit, push, PR) are never part of an automated skill finish unless the human separately and explicitly requests them. Skills that stock-default into branch+PR (for example ce-compound-refresh Phase 5) are overridden via vendor overlays so trunk-based workflow stays human-owned.

## Cache Reset

The destructive recovery flow for the app's client state: one call clears the whole origin's browser storage, including the Raindrop item caches and the sign-in tokens, so completing it signs the user out. *Avoid: support page, cache busting — those were the remembered names for the same flow before the `/debug` index made it discoverable.*

The Cache Reset lives next to a read-only storage inspector on the same hidden `/debug` section, outside the main navigation, and the global error fragment links to that section. A missing or corrupt local cache rebuilds from the server lazily after the reset.

## Quality Gates toolchain

The local metrics suite that enforces agentic coding quality on this repo: CRAP, SCRAP, Architecture, Depth, Mutation, Duplicates, plus the Slopwatch pre-gate. Most gates are ports of Uncle Bob Martin’s public tools; Depth and Slopwatch are local. Ports are expected to stay algorithm-faithful to upstream rather than inventing repo-local thresholds.

## CRAP

Change-risk score for production methods: cyclomatic complexity combined with test coverage so complex under-tested code ranks highest. Used as a hard gate after significant changes; lower is better.

## SCRAP

Structural quality analyzer for **test** code (not production). Scores smells, fuzzy test-body duplication, and extraction pressure, then recommends STABLE, LOCAL, or SPLIT remediation and an AI actionability class. Complements CRAP the way tests complement production risk.

## STABLE / LOCAL / SPLIT

SCRAP remediation modes. STABLE means leave the file alone; LOCAL means clean individual examples or scaffolding in place; SPLIT means reorganize the test file by responsibility before local cleanup.

## Duplicates gate (dry)

Production-code structural duplicate detection using normalized AST fingerprints and Jaccard similarity. Distinct from SCRAP, which analyzes test structure. Ports the dry4* family (dry4clj / dry4java / dry4go).

## Differential mutation

Mutation-testing mode that reuses an embedded per-file manifest so later runs only re-test sites in changed scopes instead of re-mutating the whole file. Default workflow once a file has been mutated cleanly once.

## Module-size discipline

When a source file's total mutation sites exceed `--mutation-warning` (default **100**), the mutation gate prints **STRONG SIGNAL**. That is not advisory and not residual: **split the module by real seams immediately** — no deferral, no "document and leave," no kill-rate chase on the monolith first. Soft human target remains ~50 sites; the gate signal at 100 is mandatory action. Warn-only for exit code (does not fail the gate) does **not** mean optional work.

## Acceptance mutation

Upstream (Acceptance-Pipeline-Specification) concept, not yet a local gate: mutating **acceptance example values** (for example Gherkin table data via an IR), not production source operators. Checks that acceptance tests actually depend on the specified data. Separate from unit-level mutation testing of production code.

## Architecture zones (main sequence)

Upstream dependency-checker concept, not yet implemented in the local architecture gate: classification of components into healthy, pain, or useless zones using abstractness and instability relative to the main sequence. Would extend plain cycle and allowed-edge checks with design-health metrics.

## Depth gate

Local structural quality gate (not an Uncle Bob port) that flags over-decomposition: shallow methods, parameter bloat, wrong abstractions, and entanglement. Peer to CRAP so “extract to fix CRAP” cannot create pointless thin methods without pushback.

## Slopwatch

Local LLM anti-cheat pre-gate that finds reward-hacking patterns agents introduce (disabled tests, suppressions, empty catches, arbitrary delays, project-file slop). Runs before the metric suite; not part of the unclebob/* toolchain.

## RiverBooks-shaped module

Bounded **reusable capability** package using Ardalis RiverBooks **structure** only (not full DDD): Contracts project, module implementation project, and module tests. **No `.razor` files** — class library only. Domain, services, policies, ports, handlers. Not a route and not UI. See ADR 0013, the module guide, and the modularization roadmap.

## Page (client home)

Has `.razor` **and** a route. A page is never a module. Pages get no Contracts; nothing depends on a page as an API. Pages use modules and components; they do not live inside modules. Home: `src/redmuffin.Blazor.StaticWeb.Pages/{Name}/` (Articles, Videos, ApiHealth live).

## Component (client home)

Has `.razor`. Shared / multi-consumer UI under `src/redmuffin.Blazor.StaticWeb.Components/`. Raindrop list/badge UI is the first package. **Razor litmus:** markup ⇒ component or page; no markup ⇒ module.

## Assembly lazy load (product)

Every product **implementation** DLL is lazy by default — page, module, and component. Co-load a route’s full need-set on first navigation; shared deps stay lazy until first need. Eager residual is only framework, host shell, and Contracts/types required at DI `Build`. Homes (Modules / Pages / Components) do not change this policy.

**Modular and lazy are independent axes:** a surface can be modular without being lazy (landing route / critical path) or modular and lazy (demos, rare routes). Homes decide ownership; load policy decides when the DLL downloads.

## Need-set

The ordered set of assemblies a routed page must load before it can render and before module readiness runs. One route key maps to page DLL plus any module, Components, or package DLLs that page requires. Home may prefetch selected need-sets after first paint without changing which assemblies stay off the cold boot graph.

## Module Contracts

Public project for a module’s cross-boundary types: Mediator queries/responses and service interfaces. Implementation types stay in the **sibling** module project (services internal) — **Contracts can never exist without that sibling.** Consumers reference Contracts, not internals. **Pages have no Contracts.**

## Result (Result of T)

Shared success/failure value in Common for expected module outcomes. Factories and `Match` map success and failure as data; cancellation and programmer bugs remain exceptions. Used at service and Mediator response boundaries so pages do not use exception-driven control flow for normal API errors.

## Synthetic (module strategy)

Application implementation that returns artificially generated data instead of a live backend. Registered via the module DI extension when host policy selects synthetic (pure client host only — not every localhost). Distinct from test doubles, which live only in test projects. See also CONTEXT.md **Synthetic**.

## Azure Functions deployment boundary

The isolated-worker Api app is a **separate deployment unit** from the WASM host and RiverBooks modules. Modularization extracts **client** code from the host only; it never relocates Functions triggers, workers, or Api-only types into Modules (or the reverse). Cross-boundary contact is HTTP (and deliberately dual-consumed types in Common), not shared project source.

## Host-time Strategy registration

Composition-root choice of real vs synthetic module implementation via a host-computed boolean passed into `Add{Module}Module(...)`. Replaces NavigationManager-based factories that resolved concrete services at first use.

## Render-and-observe resolution

Image strategy for content pages: a resolver fills URL state synchronously from content metadata with no network access, and the rendered `<img>` element's load event is the sole authority on renderability. *Avoid: image validation, HEAD validation, background validation — those named the removed probe layer.*

A failed load moves the URL to placeholder state in the in-memory cache for the page session. Verdicts are never persisted; localStorage stays for the Raindrop item caches, and image URL state never lives there.

*(Seeded from the 2026-06-20 Grok Build CLI Roslyn LSP Windows spawn + restart learning in tooling-decisions/ + prior session memory on agent harness enablement. Package-management terms accreted from the 2026-07-22 NU1605/NU1902 CPM restore learning. Quality-gates terms accreted from the 2026-08-02 Uncle Bob upstream-sync learning. Modular monolith terms accreted 2026-08-03; Raindrop Phase 1 / Api boundary terms accreted 2026-08-03; Modules vs Pages vs Components homes accreted 2026-08-03; need-set + modular/lazy axes refined 2026-08-03 with end-to-end client modularization learning. Render-and-observe resolution accreted 2026-10-09 from the image-pipeline learning. Manual daemon attach accreted 2026-10-09 from the agent-browser daemon learning. Cache Reset entry and Image validation retirement accreted 2026-10-09 from the storage blast-radius learning. Image-proxy accreted 2026-10-10 from the URL-unfurling image-proxy platform learning.)*

## Image-proxy

The project's name (fixed 2026-10-10) for the planned pipeline that previews third-party links the way platforms do: a server-side fetch of the bookmark's target page with no visitor involvement, `og:`/`twitter:` meta tags read first, the declared image stored behind this project's own serving home with a long cache, and the Raindrop cover hotlink kept only as last fallback. *Publish-side* scope (target pages) is planned; *consume-side* scope (proxying third-party cover assets) stays rejected under the render-and-observe decision. The storage home is an open trade-off review under a $0.00-per-month bar; no home is decided. See `docs/solutions/architecture-patterns/url-unfurling-image-proxy-platform-pattern.md`.

## Retired

### Image validation

Pre-2026-10 concept in the image pipeline: a service layered HTTP probes over cover URLs and persisted per-URL verdicts under `img_validation_*` logical keys. Render-and-observe resolution replaced the probe layer as the architecture and removed it; the `img_validation_*` logical keys are legacy data, and legacy localStorage entries sit under hashed keys of those logical keys. Older solution docs still carry the term.
