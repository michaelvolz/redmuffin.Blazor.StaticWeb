---
name: rm-dev-environment
description: >-
  Dev host startup and process rules for this repo. The default is a
  frontend-only host on http://localhost:5233 with synthetic data and no API,
  which covers about 99% of local QA. Use when you start or stop the site, when
  the site is already up, for port 5233, for the https or Watch launch profile,
  for a background dotnet run during agent tests, before a rebuild that needs
  the host killed, for Start-Process against a harness background task, for hot
  reload, for an SRI-broken site, for ports and watchers, or when you need to
  pick a browser tool. The full API stack is opt-in only when the user names
  it. Pair this skill with rm-agent-browser-companion for browser work and with
  rm-dev-shutdown for cleanup. Load it immediately when you start or choose a
  host, and do not invent a full-site startup.
---

# rm-dev-environment

This skill is the canonical reference for the development workflow on Windows. It covers process management, port handling, browser tab hygiene, and tool selection.

**Default for agents:** a frontend-only host on `:5233` with synthetic data, described under SITE STARTUP → Default mode. Start the full stack only when the task explicitly requires it.

## CRITICAL

- This skill is a **reference**, and you load it when you need guidance on how to do something in the dev environment. It is not an execution workflow.
- Follow every rule in the BOUNDARIES section. No exceptions.
- **Default site mode is frontend-only**, described under SITE STARTUP → Default mode. Use that path for about 99% of agent QA and local page checks, and start the API or the full stack only when the user or the scenario explicitly requires it.
- **Long-running hosts must not block the agent.** A foreground shell with a hard timeout kills `dotnet run`, `dotnet watch`, and their children. For **default agent frontend QA**, start the host as a harness **background** task, give it a few seconds to become ready, then drive the browser. For a **human-visible** console window, use `Start-Process powershell`, shown under Frontend Commands. Never leave a multi-minute foreground `dotnet run` waiting on the agent turn. See `docs/solutions/developer-experience/bash-timeout-kills-long-running-dotnet-processes.md`.
- **Stop the host before a rebuild or edit that touches assemblies**, because the host locks `bin/` and `obj/`. Start it again after a successful build.

## BOUNDARIES

Each section states its rules inline. The key cross-references are:

- Default frontend-only mode → SITE STARTUP
- Process launch rules → CRITICAL
- Session management → BROWSER SESSION HYGIENE
- Safe process handling → PROCESS MANAGEMENT
- Tool choice → TOOL SELECTION

## OUT OF SCOPE

This skill does not cover:

- Cleanup execution → use `rm-dev-shutdown`
- Commit workflow → use `rm-git-commit`
- NuGet management → use `rm-coding-pkg-nuget`
- Coding standards → use `rm-coding-edit-quality`
- Tool installation and SCSS compilation → use `rm-dev-toolchain`
- SCSS conventions → use `rm-coding-ui-styling-companion`

## BROWSER SESSION HYGIENE

**agent-browser** is the browser automation path on every OS. The `rm-agent-browser-companion` skill covers it, and that skill co-loads the upstream `agent-browser` skill.

The bundled Chromium that `agent-browser install` provides is the browser that agent-browser drives, **not** the user's Brave profile. **The user's browser is Brave on every OS**, so never kill user Brave.

### agent-browser

- Load `rm-agent-browser-companion` before the first command, because the Blazor WASM boot wait is mandatory.
- Never omit `--session <name>` on an `agent-browser` command, because the command otherwise reaches the wrong daemon.
- Never issue two `agent-browser` command chains in parallel.
- Never run `agent-browser close --all` while a human inspects a headed browser.
- Never kill user **Brave** or a Chromium that agent-browser did not start; kill only the processes under `~/.agent-browser`.
- End the session with `agent-browser --session <name> close`, or through `rm-dev-shutdown`.

## SITE STARTUP

### Default mode (99%) — frontend-only, synthetic

**This is the default** for agent browser QA, route checks, lazy-load checks, and most local verification. Reach for it whenever the task does not explicitly require the full API or Functions stack.

| Rule                | Detail                                                                                                                                                                                                                                                                                                |
| ------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Scope               | Blazor WASM host only: `src/redmuffin.Blazor.StaticWeb`. **Never** start `src/redmuffin.Blazor.StaticWeb.Api` on this path.                                                                                                                                                                           |
| Data                | Synthetic / mock Strategy by default. No Azure Functions needed.                                                                                                                                                                                                                                      |
| URL / port          | `http://localhost:5233` from `Properties/launchSettings.json` (`https` / `Watch`). Never invent another base URL.                                                                                                                                                                                     |
| Profile             | **Agent QA / quick verify:** `https` (fast, no watcher). **Human coding with hot reload:** `Watch`.                                                                                                                                                                                                   |
| Host process        | **Agent harness (default for tests):** run `dotnet run` as a **background** task so the agent stays free. Startup takes a few seconds, so probe the port or an HTTP 200 and then continue; do not wait minutes on host logs. **Human console:** use `Start-Process powershell` when you want a visible window (below). |
| Reuse               | If port `5233` is already listening, **do not** start another host. Drive the existing origin.                                                                                                                                                                                                        |
| Stop before rebuild | Kill the host **before** any rebuild or edit that locks assemblies under `bin/` / `obj/`. Rebuild, then start again.                                                                                                                                                                                  |
| Cleanup             | Host stop + `agent-browser --session redmuffin close` when done (`rm-dev-shutdown`).                                                                                                                                                                                                                  |

**Never** start a full site (API, SWA, and frontend) for ordinary QA. Full-stack work and real Functions HTTP are **opt-in only** when the user or the scenario names them. Do not expand this default section into a full-stack procedure.

### Decision Tree — Pick the Right Frontend Command

> **Note:** the port comes from the profile's `applicationUrl` in `launchSettings.json`. Agent QA uses the background form, and a human window uses `Start-Process`, as shown under Frontend Commands.

| Situation                                                                                         | Command                                                                      | Profile | Why                                                                       |
| ------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------- | ------- | ------------------------------------------------------------------------- |
| **Agent / quick verification** (default) — page renders, agent-browser QA, no code edits expected | `dotnet run --project src/redmuffin.Blazor.StaticWeb --launch-profile https` | `https` | Fastest startup. No file watcher overhead. Prefer harness **background**. |
| **Active development** — editing `.razor`, `.cs` method bodies, CSS                               | `dotnet run --project src/redmuffin.Blazor.StaticWeb --launch-profile Watch` | `Watch` | Hot reload; human-visible window is fine.                                 |
| **After a rude edit** — hot reload rejected the change                                            | same as Watch (auto-restarts)                                                | `Watch` | Profile's `--non-interactive` auto-restarts without prompting.            |

### Frontend Commands (default path)

> **Mock data:** the frontend uses mock or synthetic data by default, so this path needs no backend or API. The API project is only for rare integration testing that the task requests explicitly, and this skill does not describe it.
>
> **Launch profiles are the single source of truth.** The ports, working directories, and arguments live in `src/redmuffin.Blazor.StaticWeb/Properties/launchSettings.json`, so never hardcode an alternate host.

```powershell
# Port from launchSettings.json profiles.https / Watch.applicationUrl
$port = 5233

# --- Agent harness (DEFAULT for QA / tests): non-blocking background host ---
# Run via harness background so the agent is not blocked. Example shape:
#   $env:ASPNETCORE_ENVIRONMENT = 'Development'
#   dotnet run --project src/redmuffin.Blazor.StaticWeb --launch-profile https
# Then probe (few seconds), do not multi-minute-wait:
#   Invoke-WebRequest http://localhost:5233/ -UseBasicParsing -TimeoutSec 5

# --- Human-visible console (coding sessions) ---
# Active development with hot reload
Start-Process powershell.exe -ArgumentList '-NoExit', '-Command', '$Host.UI.RawUI.WindowTitle = ''Frontend (5233)''; dotnet run --project src/redmuffin.Blazor.StaticWeb --launch-profile Watch'

# Quick start, no hot reload (verification if a window is preferred)
Start-Process powershell.exe -ArgumentList '-NoExit', '-Command', '$Host.UI.RawUI.WindowTitle = ''Frontend (5233)''; dotnet run --project src/redmuffin.Blazor.StaticWeb --launch-profile https'

# Ready check (short — site is up in a few seconds)
$timeout = 15; $start = Get-Date
while (-not (Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue) -and ((Get-Date) - $start).TotalSeconds -lt $timeout) { Start-Sleep -Milliseconds 250 }
if (-not (Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue)) { Write-Error 'Site failed to start within 15s' }
```

**Check whether the site is already running:**

```powershell
$port = 5233  # from launchSettings.json
if (Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue) {
    Write-Host "Site is already running on port $port — skip startup, reuse agent-browser session"
} else {
    Write-Host "Site is not running — start it first (default: frontend-only background host)"
}
```

**Stop the site before a rebuild or an assembly edit:**

```powershell
$port = 5233  # from launchSettings.json
Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue | Where-Object { $_.OwningProcess -ne 0 } | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue }
```

**Profile details** (`src/redmuffin.Blazor.StaticWeb/Properties/launchSettings.json`):

| Profile       | Command                                                                         | URL                     | Hot Reload | Use Case                              |
| ------------- | ------------------------------------------------------------------------------- | ----------------------- | ---------- | ------------------------------------- |
| `https`       | `dotnet run` (Project)                                                          | `http://localhost:5233` | No         | Default agent QA / quick verification |
| `Watch`       | `dotnet watch --non-interactive -- -p:TreatWarningsAsErrors=false` (Executable) | `http://localhost:5233` | Yes        | Active development                    |
| `IIS Express` | IISExpress                                                                      | dynamic                 | Yes        | Legacy — do not use                   |

### ConfigureAwait Fixer

A ConfigureAwait fixer plugin adds `.ConfigureAwait(false)` to `.cs` files whenever an agent writes one. It uses the official CA2007 analyzer through Roslyn.

- **Agent writes:** the plugin fixes CA2007 before any tool reads the file. It needs no configuration, and it logs to the plugin's log file.
- **dotnet watch:** CA2007 is a warning, not an error, gated by `TreatWarningsAsErrors` in `Directory.Build.props` and by the `-p:TreatWarningsAsErrors=false` flag in the Watch launch profile. The watch loop continues. The plugin handles the common case, and the pre-commit `dotnet build` catches anything it misses.
- **dotnet build:** `TreatWarningsAsErrors=true` makes every CA2007 violation a hard error. Never commit with a CA2007 violation.

### Hot Reload — What Works, What Doesn't

**Supported edits** (applied without restart):

- `.razor` markup changes (HTML, CSS classes, text content)
- `.cs` method body changes (add/remove/edit variables, expressions, statements)
- Adding new types, nested classes
- Adding static/instance methods, fields, events, properties to existing types
- Lambda expression and local function body changes
- CSS changes, which cover compiled CSS only; SCSS needs a rebuild, as the SCSS/Sass note below explains

**Rude edits** require a restart, and `dotnet watch` prompts or restarts automatically:

- Adding a new `await` expression to a method that didn't have one
- Adding a new `yield` expression
- Changing method parameter names
- Removing a component parameter attribute (component is disposed and re-initialized)
- Changes to `Program.cs` startup logic (middleware, service configuration, route creation)
- Adding/removing `@inject` directives
- Changing `@inherits` or `@layout` directives

**Hot Reload Troubleshooting**:

- **"No hot reload changes to apply"**: a common Blazor WASM quirk. Save the file again, or run `agent-browser --session redmuffin press Control+R`.
- **Force restart**: run `agent-browser --session redmuffin press Control+R`; Blazor WASM reinitializes and picks up the latest assemblies.
- **Disable hot reload**: set `"hotReloadEnabled": false` in the `launchSettings.json` profile.
- **Env var alternative**: `DOTNET_WATCH_RESTART_ON_RUDE_EDIT=1` achieves the same as `--non-interactive`.

**SCSS/Sass note**: hot reload does not process SCSS changes directly. The `sass --watch` background process compiles them. After you edit a `.scss` file, the compiled CSS lands in `wwwroot/css/`, `dotnet watch` sees the change at once, and no manual build step is needed. Tool installation belongs to `rm-dev-toolchain`, and SCSS conventions belong to `rm-coding-ui-styling-companion`.

### Style Change Workflow (CSS / SCSS)

When the dev server is running (`sass --watch` + `dotnet watch`), the pipeline is fully automatic:

1. Edit the `.scss` file.
2. The Sass watcher compiles `app.css` and `app.min.css` in about half a second.
3. `dotnet watch` detects the CSS change and hot-reloads the browser.
4. Verify with `agent-browser --session redmuffin snapshot -i`, or use `eval` to confirm the computed styles.

**Never restart the dev server for a CSS change, and never run a manual `sass` command.** The watchers are already running, and the pipeline handles it.

**If `dotnet watch` decides to rebuild**, which is rare and happens when it detects non-CSS file changes during the same save cycle, the rebuild produces new WASM assembly fingerprints. The next page load then meets an SRI integrity mismatch; see "Site Broken — Recognition Pattern" below.

### Site Broken — Recognition Pattern

Blazor WASM enters a broken state after a `dotnet watch` rebuild, when the SRI hashes in `blazor.boot.json` no longer match the rebuilt assets. Your code changes did not cause it; the hot reload cycle broke the infrastructure.

**Instant recognition** (`agent-browser --session redmuffin snapshot -i` and `console`):

| Signal            | What you see                                             | Meaning                            |
| ----------------- | -------------------------------------------------------- | ---------------------------------- |
| Page snapshot     | `"An unhandled error has occurred."` and `"Reload"` link | Blazor error boundary triggered    |
| Loading indicator | `"98%"`                                                  | WASM module failed to instantiate  |
| Console errors    | `"SRI's integrity checks failed"`                        | Hash mismatch on `.wasm` or `.pdb` |
| Console errors    | `"still waiting on run dependencies: wasm-instantiate"`  | Module never loaded                |

**Any one of these signals → the site is broken. Stop and fix. Do not keep navigating or testing.**

**Fix** (clean rebuild, no hacks):

```bash
systemctl --user stop redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service
rm -rf src/redmuffin.Blazor.StaticWeb/{bin,obj}
dotnet build src/redmuffin.Blazor.StaticWeb -c Debug --verbosity quiet
systemctl --user reset-failed redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service
systemd-run --user \
  --working-directory=$HOME/Projects/redmuffin.Blazor.StaticWeb/src/redmuffin.Blazor.StaticWeb \
  -p TimeoutStopSec=1 \
  --unit=redmuffin.Blazor.StaticWeb-sass-dotnet-watch \
  bash -c 'sass --watch scss/app.scss:wwwroot/css/app.css & sass --style=compressed --watch scss/app.scss:wwwroot/css/app.min.css & dotnet watch --launch-profile https'
```

### Build Verification

The mandatory build and test rules live in AGENTS.md under CRITICAL BOUNDARIES.

### Port Conflict Resolution

If a port is already in use:

```powershell
$port = 5233  # from launchSettings.json

# Check what's on the port
Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue

# Kill all processes on the port in one pipeline (verify not IDE-owned first; see PROCESS MANAGEMENT > Identify IDE-owned processes)
Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue | Where-Object { $_.OwningProcess -ne 0 } | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue }
```

## PROCESS MANAGEMENT (Windows, PowerShell 7.4+)

### Kill processes

```powershell
# agent-browser orphans only (never user Brave)
$ab = Join-Path $env:USERPROFILE '.agent-browser\browsers'
Get-CimInstance Win32_Process | Where-Object {
  ($_.Name -in 'chrome.exe','agent-browser-win32-x64.exe') -and
  ($_.CommandLine -like "*$ab*" -or $_.Name -eq 'agent-browser-win32-x64.exe' -or
   $_.CommandLine -like '*\.agent-browser\*')
}

# Stop by PID
Stop-Process -Id <PID> -Force
```

### Identify IDE-owned processes

```powershell
# Get Visual Studio PIDs
$devenvPids = Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'devenv.exe' } | Select-Object -ExpandProperty ProcessId

# Kill dotnet processes NOT owned by VS
Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'dotnet.exe' -and $_.ParentProcessId -notin $devenvPids } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
```

### Check ports

```powershell
# Check if a port is in use
Get-NetTCPConnection -LocalPort 5000 -ErrorAction SilentlyContinue
```

### Rules

- Never use `wmic`.
- Never check a port with `netstat | findstr`.
- Always check ParentProcessId before you kill a process, so that IDE-owned processes stay alive.
- Use `Stop-Process -Force` only when a graceful shutdown does not apply.

## TOOL SELECTION

### File operations

| Task                   | Tool                                                      |
| ---------------------- | --------------------------------------------------------- |
| Find files by pattern  | `glob` (builtin)                                          |
| Search file contents   | `grep` (builtin)                                          |
| Read files             | `read` (builtin)                                          |
| List directory         | `ls` via `bash`                                           |
| Search codebase (deep) | `es.exe` (secondary, when builtin tools are insufficient) |

### Browser operations

Load `rm-agent-browser-companion` before the first command.

| Task                | Tool / skill                                           |
| ------------------- | ------------------------------------------------------ |
| Navigate to URL     | `agent-browser --session redmuffin open <url>`         |
| Take snapshot       | `agent-browser --session redmuffin snapshot -i`        |
| Screenshot          | `agent-browser --session redmuffin screenshot`         |
| Click/fill/interact | `agent-browser find role/label/...` (see skill)        |
| Console / errors    | `agent-browser --session redmuffin console` / `errors` |
| Network / HAR       | `agent-browser --session redmuffin network …`          |
| Web Vitals          | `agent-browser --session redmuffin vitals --json`      |

### Code intelligence

| Task                     | Tool / skill                      |
| ------------------------ | --------------------------------- |
| Symbol refs, definitions | Harness `lsp` tool (when enabled) |
| Syntax-shape search      | `rm-coding-ast-grep-lsp-companion` + ast-grep |
| Text / name search       | `grep` (builtin)                  |
| Compilation truth        | `dotnet build`                    |

### Dev Tools

| Task                      | Skill                            |
| ------------------------- | -------------------------------- |
| Tool install & versions   | `rm-dev-toolchain`               |
| SCSS compilation workflow | `rm-dev-toolchain`               |
| SCSS conventions          | `rm-coding-ui-styling-companion` |

### Rules

- Never use external tools when a builtin equivalent can express the same query.
- Use `es.exe` only when the builtin tools cannot express the query.

## CONTEXT

This skill is the canonical reference for the development workflow on Windows. It replaces the old GitHub Copilot instructions file with guidance that is focused and current. Cleanup execution belongs to `rm-dev-shutdown`, and the commit workflow belongs to `rm-git-commit`.
