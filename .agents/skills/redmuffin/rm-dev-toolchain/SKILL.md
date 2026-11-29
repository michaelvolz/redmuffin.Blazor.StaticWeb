---
name: rm-dev-toolchain
description: Install and troubleshoot the dev toolchain for redmuffin.Blazor.StaticWeb, including SCSS, JS minification, and dotnet workloads. Load when a dev tool is missing, when its version is wrong, or when the SCSS or JS build fails.
---

# rm-dev-toolchain

This skill covers the complete development toolchain for redmuffin.Blazor.StaticWeb: every tool the project needs to build, test, style, and deploy. It works on Arch Linux (Omarchy) and on Windows 11.

## Tool Inventory

| Tool                       | Version              | Required | Purpose                      |
| -------------------------- | -------------------- | -------- | ---------------------------- |
| .NET SDK                   | 10.0.104+            | Required | Build, test, publish, format |
| wasm-tools workload        | Latest (SDK-matched) | Required | Blazor WASM compilation      |
| dart-sass                  | 1.99.0               | Required | SCSS to CSS compilation       |
| Node.js                    | Latest LTS           | Required | Host for npx/terser          |
| terser                     | Latest (via npx)     | Required | JS minification              |
| Git                        | Any 2.x              | Required | Version control              |
| Azure Functions Core Tools | 4.x                  | Optional | API integration testing      |
| PowerShell 7+              | 7.4+                 | Required | Scripting (cross-platform)   |
| jq                         | Any 1.x              | Optional | JSON processing in scripts   |

### Not Required Locally

| Tool                       | Where             | Purpose         |
| -------------------------- | ----------------- | --------------- |
| @azure/static-web-apps-cli | CI only           | SWA deployment  |
| dotnet-format              | Built into SDK 10 | Code formatting |

---

## Install by Platform

### Arch Linux (Omarchy)

```bash
# .NET SDK (priority: pacman)
sudo pacman -S dotnet-sdk aspnet-runtime
dotnet workload install wasm-tools

# dart-sass (priority: pacman, from the extra repo)
sudo pacman -S dart-sass

# Node.js (priority: mise, the Omarchy default for dev runtimes)
mise use -g node@latest

# Git
sudo pacman -S git

# Azure Functions Core Tools (priority: AUR)
yay -S azure-functions-core-tools-bin

# PowerShell
sudo pacman -S powershell

# jq
sudo pacman -S jq
```

**Verification**:

```bash
dotnet --version          # 10.0.104+
dotnet workload list       # wasm-tools must appear
sass --version             # 1.99.0+
node --version             # LTS
git --version              # 2.x
func --version             # 4.x (optional)
pwsh --version             # 7.4+
jq --version               # 1.x (optional)
```

### Windows 11

```powershell
# .NET SDK
winget install Microsoft.DotNet.SDK.10
dotnet workload install wasm-tools

# dart-sass
winget install Sass.DartSass

# Node.js
winget install OpenJS.NodeJS.LTS

# Git
winget install Git.Git

# Azure Functions Core Tools
winget install Microsoft.AzureFunctionsCoreTools

# PowerShell (already included in Windows 11)
winget install Microsoft.PowerShell

# jq
winget install jqlang.jq
```

After the install, restart the terminal or refresh PATH, and run the same verification commands listed under Arch Linux.

---

## Workflows

### SCSS Development (watch mode)

Start it once per session. It is a background process, so never interact with it while you work.

**Linux / macOS**:

```bash
# Check if already running
pgrep -f "sass --watch" > /dev/null || sass --watch scss:wwwroot/css &

# Kill when done
pkill -f "sass --watch"
```

**Windows**:

```powershell
# Check if already running
$running = Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'sass' -and $_.CommandLine -like '*--watch*' }
if (-not $running) { Start-Process sass -ArgumentList '--watch scss:wwwroot/css' -WindowStyle Hidden }

# Kill when done
Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'sass' -and $_.CommandLine -like '*--watch*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
```

**How it integrates with `dotnet watch`**:

1. `sass --watch` runs in the background, watches `scss/`, and compiles to `wwwroot/css/` every time you save a SCSS file.
2. `dotnet watch` runs the Blazor site, sees the CSS change, and triggers a browser hot reload.
3. You edit SCSS, Sass compiles it to CSS, Blazor hot-reloads, and the browser updates.
4. No manual compilation step is involved.

### SCSS Production Build

This build runs once and produces minified CSS with no source maps.

**All platforms**:

```bash
sass --style=compressed --no-source-map scss/app.scss:wwwroot/css/app.min.css
```

Arguments:

- `--style=compressed` minifies the output and removes whitespace.
- `--no-source-map` keeps `.css.map` files out of the production output.

### JS Minification

This step runs once through npx, with no global install.

**All platforms**:

```bash
npx --yes terser wwwroot/js/page-load-timing.js -o wwwroot/js/page-load-timing.min.js -c
```

Arguments:

- `--yes` auto-confirms the package download for a one-off temporary install.
- `-o` names the output file.
- `-c` applies compress with the default optimizations.

### Full Production Build

```bash
# 1. SCSS to minified CSS
sass --style=compressed --no-source-map scss/app.scss:wwwroot/css/app.min.css

# 2. JS to minified JS
npx --yes terser wwwroot/js/page-load-timing.js -o wwwroot/js/page-load-timing.min.js -c

# 3. .NET publish (Blazor WASM + API)
dotnet publish src/redmuffin.Blazor.StaticWeb -c Release -p:PublishTrimmed=true
```

---

## What Was Removed

| Old Tool                     | Why Removed                                                                                                                                |
| ---------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| BuildWebCompiler2022 (NuGet) | It wraps LibSass, which reached end of life in October 2025. Windows-only. It required `dotnet build -c Debug-Sass` after every SCSS edit, which tied SCSS compilation to MSBuild. |
| compilerconfig.json          | The BuildWebCompiler config format, replaced by a direct `sass` CLI invocation.                                                                  |

---

## Conflict Prevention

### sass --watch

- **Only ONE instance** must watch the same `scss/` directory. Two watchers that write the same CSS files on save cause race conditions and corrupt output.
- Always check before you start one: `pgrep -f "sass --watch"` on Linux, or `Get-CimInstance Win32_Process` on Windows.
- Cleanup kills it with `pkill -f "sass --watch"` on Linux, or with `Stop-Process` matched on the command line on Windows.
- `rm-dev-shutdown` handles this automatically at the end of a session.

### dotnet watch

- `dotnet watch` owns a port (5233 by default), and only one instance can bind to that port.
- `rm-dev-shutdown` kills stale dotnet processes before a new session starts.
- The `sass --watch` process holds NO port, so it cannot conflict with `dotnet watch`.

---

## Dev Server (Linux, systemd)

The dev server runs as a transient systemd user service. That detaches it from the bash tool's timeout and gives it a proper process lifecycle.

### Architecture

The service launches three processes inside one unit:

- `sass --watch scss/app.scss:wwwroot/css/app.css` produces expanded CSS that stays readable in DevTools.
- `sass --style=compressed --watch scss/app.scss:wwwroot/css/app.min.css` produces minified CSS that is ready to commit.
- `dotnet watch --launch-profile https` hot-reloads C#, notices CSS changes, and refreshes the browser.

Both sass watchers track imported partials automatically. Every SCSS save updates `app.css` and `app.min.css` in about 0.45 seconds, and `app.min.css` is always fresh, so you can commit it directly.

### Commands

**Start**:

```bash
systemd-run --user \
  --working-directory=$HOME/Projects/redmuffin.Blazor.StaticWeb/src/redmuffin.Blazor.StaticWeb \
  -p TimeoutStopSec=1 \
  --unit=redmuffin.Blazor.StaticWeb-sass-dotnet-watch \
  bash -c 'sass --watch scss/app.scss:wwwroot/css/app.css & sass --style=compressed --watch scss/app.scss:wwwroot/css/app.min.css & dotnet watch --launch-profile https'
```

**Stop** (~2s):

```bash
systemctl --user stop redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service && \
  systemctl --user reset-failed redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service
```

_(`reset-failed` is required after every stop. `TimeoutStopSec=1` always force-kills, putting the unit in `failed` state. The sidebar plugin shows a red dot until reset.)_

**Restart**:

```bash
systemctl --user stop redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service && \
  systemctl --user reset-failed redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service && \
  systemd-run --user --working-directory=$HOME/Projects/redmuffin.Blazor.StaticWeb/src/redmuffin.Blazor.StaticWeb -p TimeoutStopSec=1 --unit=redmuffin.Blazor.StaticWeb-sass-dotnet-watch bash -c 'sass --watch scss/app.scss:wwwroot/css/app.css & sass --style=compressed --watch scss/app.scss:wwwroot/css/app.min.css & dotnet watch --launch-profile https'
```

**Status**:

```bash
systemctl --user is-active redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service    # active/inactive/failed
ss -tlnp | grep 5233                                 # verify port listening
curl -s -o /dev/null -w '%{http_code}' http://localhost:5233/  # verify responds
```

**View logs** when the server crashes or you need build output:

```bash
journalctl --user-unit=redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service --no-pager -n 40
```

### Design Decisions

**`--working-directory` instead of `cd &&`**: a `cd` inside `bash -c` does not reliably reach every background child. systemd's `--working-directory` sets the working directory at the unit level, before bash forks, so every child inherits the same directory. This is the canonical systemd approach.

**`-p TimeoutStopSec=1`**: `dotnet watch` is stateless, with no database connections and no pending writes, and it ignores SIGTERM entirely. A one-second timeout makes SIGKILL fire after one second instead of the default 90, so a stop completes in about two seconds.

**`dotnet watch` as foreground (no `&`)**: when all three processes run in the background with `&`, bash exits at once, systemd marks the service failed, and unit cleanup becomes awkward. Keeping `dotnet watch` in the foreground, with no trailing `&`, keeps bash alive and the service active.

**`app.min.css` always fresh**: both sass watchers use file-syntax targets (`scss/app.scss:wwwroot/css/app.css` and `scss/app.scss:wwwroot/css/app.min.css`), which track imported partials; that behavior is proven. A directory-syntax watcher (`scss:wwwroot/css`) would write `app.css` only, and never `app.min.css`.

### Prerequisites

```bash
# One-time installs
sudo pacman -S dart-sass aspnet-runtime    # SCSS compiler + .NET 10 runtime for dotnet-watch
```

### Dev Server (Windows)

Use the `Start-Process powershell` pattern from `rm-dev-environment`. PowerShell on Windows handles process detachment natively.

---

## Commands

| Command                                                                             | Purpose                           | Platform |
| ----------------------------------------------------------------------------------- | --------------------------------- | -------- |
| `sass --version`                                                                    | Verify dart-sass install          | Both     |
| `sass --watch scss:wwwroot/css`                                                     | Dev: auto-compile on SCSS save    | Both     |
| `sass --style=compressed --no-source-map scss/app.scss:wwwroot/css/app.min.css`     | Prod: one-shot minified build     | Both     |
| `npx --yes terser in.js -o out.min.js -c`                                           | JS minification                   | Both     |
| `pgrep -f "sass --watch"`                                                           | Check if watcher is running       | Linux    |
| `pkill -f "sass --watch"`                                                           | Kill the watcher                  | Linux    |
| `systemd-run --user --unit=redmuffin.Blazor.StaticWeb-sass-dotnet-watch ...`        | Start dev server (detached)       | Linux    |
| `systemctl --user stop redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service`        | Stop dev server                   | Linux    |
| `journalctl --user-unit=redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service -n 40` | View dev server logs              | Linux    |
| `fuser -k 5233/tcp`                                                                 | Kill stale port process           | Linux    |
| `dotnet workload list`                                                              | Verify wasm-tools installed       | Both     |
| `func --version`                                                                    | Verify Azure Functions Core Tools | Both     |
