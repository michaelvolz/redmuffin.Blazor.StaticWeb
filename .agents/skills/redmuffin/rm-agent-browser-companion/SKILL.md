---
name: rm-agent-browser-companion
description: >-
  Browser automation for this app (agent-browser CLI). DEFAULT target: local
  frontend-only http://localhost:5233 synthetic — not full API unless named.
  Use when: agent-browser, live-site QA, snapshot, screenshot, a11y, console
  errors, network HAR, lazy-load proof, FileNotFoundException in browser,
  /api-health, redmuffin.net, navigate local dev, vitals, headed/headless.
  Load BEFORE the first agent-browser command. Co-loads upstream agent-browser.
  Not for bUnit (rm-coding-test-mechanics). Host start/stop: rm-dev-environment +
  rm-dev-shutdown.
contract: references/skill-contract.md
---

# rm-agent-browser-companion

Load `references/skill-contract.md` before you edit this skill.

This skill is the project overlay for [agent-browser](https://agent-browser.dev/) on **redmuffin.Blazor.StaticWeb**. It was evaluated on 2026-06-20 against https://redmuffin.net, on version 0.28.0.

The human-readable guide is `docs/agent-browser-guide-2026-06-20.md`. Keep it in sync with this skill; agents continue to load this skill as the runtime source of truth.

## When to load (MANDATORY — immediate, not delayed)

Load **rm-agent-browser-companion** on the **first** turn that needs any of the following:

- `agent-browser`, live browser QA, a snapshot, a screenshot, or an accessibility check
- navigation to the local `localhost:5233` site or to redmuffin.net
- console, network, HAR, lazy-load, or WASM route evidence
- a runtime error the browser reports, such as a `FileNotFoundException` inside the ErrorBoundary

Load it before the first `agent-browser` command. When you start or choose a host, co-load the host rules from `rm-dev-environment`.

Never load it for bUnit; that work belongs to `rm-coding-test-mechanics`.

## Co-load upstream (first command in session)

1. Read `~/.agents/skills/agent-browser/SKILL.md`.
2. Run `agent-browser skills get core`, and add `--full` when you need the full command reference.

Never use a stale skill copy from `node_modules`; the CLI is the version-matched truth.

---

## 0 — Critical viewpoint

The **agent-browser** CLI is the standard browser automation tool for this project on every OS. It runs a Rust daemon over CDP against the **bundled Chromium** that `agent-browser install` provides, and that browser is distinct from the user's Brave browser. The user's browser is Brave on every OS, and the Google Chrome product is never the target.

Use it for agent-driven QA, accessibility snapshots, annotated screenshots, live-site navigation, and vitals on a deployed or local build.

The default target is the local **frontend-only** host at `http://localhost:5233`, which serves synthetic data and covers about 99% of tasks. Production and the full-stack API are opt-in and apply when the task names them. The host rules live in `rm-dev-environment` under Default mode.

Never use it for bUnit component tests, for parallel command bursts from the harness (the daemon restarts on Windows), or on the assumption that an upstream example works without the Blazor wait below. Silent mid-session daemon death has its own root cause, covered in §2.8.

### Evaluation verdict (2026-06-20)

| Dimension                       | Rating    | Summary                                                             |
| ------------------------------- | --------- | ------------------------------------------------------------------- |
| Core value for AI agents        | Excellent | `snapshot -i` is token-efficient and a11y-rich                      |
| redmuffin.net compatibility     | Good      | Works after Blazor WASM boot wait                                   |
| Windows / PowerShell ergonomics | Fair      | Prefer `find` locators; sequential commands only                    |
| Reliability under stress        | Fair      | Parallel calls kill the daemon                                      |
| Observability                   | Excellent | Annotated screenshots, vitals, console, network                     |
| Upstream docs                   | Excellent | [agent-browser.dev](https://agent-browser.dev/) + `skills get core` |

---

## 1 — Installation and health

Install the CLI and its bundled Chromium, then check the version:

```powershell
npm install -g agent-browser
agent-browser install
agent-browser --version
```

Run this check before a session that follows an upgrade or an odd failure:

```powershell
agent-browser doctor --offline --quick
```

Never run the full `agent-browser doctor` on Windows, because it hangs for more than 60 seconds. Prefer `--offline --quick`, which checks the CLI, the bundled Chromium path, and stale daemons, and cleans the stale ones automatically.

List the installed skills, and pull the full core reference when you need it:

```powershell
agent-browser skills list
agent-browser skills get core --full
```

---

## 2 — Mandatory workflow rules

These rules were verified on Windows against https://redmuffin.net, and they are non-negotiable.

### 2.1 Sequential commands only

Never issue two `agent-browser` command chains in parallel, and never run browser automation in the background while another `agent-browser` command is in flight.

Parallel calls produced `about:blank`, `os error 10060`, and empty snapshots. Run one command, or one sequential chain, at a time.

### 2.2 Named session on every command

```powershell
agent-browser --session redmuffin open https://redmuffin.net
agent-browser --session redmuffin snapshot -i
```

The same session can be set once for the whole shell with `$env:AGENT_BROWSER_SESSION = 'redmuffin'`.

Never omit `--session`, because the command then reaches the wrong daemon or leaves orphan bundled-Chromium windows.

### 2.3 Blazor WASM boot wait

Never treat `wait --load networkidle` as sufficient, because WASM boots after the network goes idle.

```powershell
agent-browser --session redmuffin wait --load networkidle
agent-browser --session redmuffin wait --fn "document.querySelector('main') !== null && document.body.innerText.length > 50"
```

Re-run the wait after a `reload`, a `back`, or a tab switch when a snapshot comes back empty. A healthy session takes about 4 seconds.

### 2.4 Re-snapshot after page changes

A ref such as `@e1` or `@e2` belongs to one snapshot and goes stale as soon as the page navigates, submits a form, or re-renders. After each of those events, take the same four steps: act, wait for the page to settle, run `snapshot -i`, and then use the new refs or a `find` locator that survives the change.

### 2.5 PowerShell: prefer `find` over bare `@refs`

```powershell
agent-browser --session redmuffin find role link click --name "COUNTER"
agent-browser --session redmuffin find label "Demo Input:" fill "test value"
agent-browser --session redmuffin find role button click --name "Click me"
```

Never leave a ref such as `@eN` bare; write it in single quotes as `'@e7'`, the form PowerShell accepts. Never pass `--%` stop-parsing through `agent-browser` either. A quoted `'@e7'` works for `get text` and `get value` when the session is healthy.

### 2.6 Headed vs headless

| Mode     | Flag       | When                   |
| -------- | ---------- | ---------------------- |
| Headless | (default)  | CI, unattended loops   |
| Headed   | `--headed` | Human watching locally |

Headless mode may flash a small black window on Windows, which is normal. Never change `--headed` on a daemon that is already running; run `close` on that session first. Headless also works on redmuffin.net once the Blazor `--fn` wait has run in an isolated session.

### 2.7 Cleanup

End of session:

```powershell
agent-browser --session redmuffin close
```

Orphan processes after interrupted sessions:

```powershell
$ab = Join-Path $env:USERPROFILE '.agent-browser\browsers'
Get-CimInstance Win32_Process | Where-Object {
  ($_.Name -in 'chrome.exe','agent-browser-win32-x64.exe') -and
  ($_.CommandLine -like "*$ab*" -or $_.Name -eq 'agent-browser-win32-x64.exe' -or
   $_.CommandLine -like '*\.agent-browser\*')
} | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
agent-browser close --all
```

Never run `close --all` while a human is inspecting a headed browser, and never kill the user's **Brave**. Kill only the bundled-Chromium processes under `~/.agent-browser`; a `chrome.exe` that carries agent-browser context is Chromium, not the user's Chrome.

### 2.8 Daemon dies silently mid-session (Windows, ≤ 0.38.2)

The cause is upstream [vercel-labs/agent-browser#1993](https://github.com/vercel-labs/agent-browser/issues/1993). On Windows the daemon holds on to the piped stderr of the CLI that launched it. That CLI exits immediately, so the daemon's next warning write meets a closed pipe and panics. It dies with no output, and the next command quietly starts a fresh daemon and browser, whose `get url` answers `about:blank` with exit code 0. The page state is gone. Blazor dev pages emit the triggering warnings often enough that this happens in ordinary work. The fix is pending in PR #2051, so for earlier releases attach every session to a daemon you start by hand, with its stderr redirected to a file:

```powershell
# 1. Probe. "active": true with a numeric pid means a live daemon — attach to it.
agent-browser --session redmuffin session info --json

# 2. When inactive: let one normal launch write the launch fingerprint, then
#    stop that daemon (its stderr pipe is the one that panics).
agent-browser --session redmuffin open http://localhost:5233/ 2>&1
Stop-Process -Id (Get-Content $env:USERPROFILE\.agent-browser\redmuffin.pid) -Force

# 3. Start the daemon with stderr on a file. Run this as a harness background
#    task (block 0): the launcher stays alive for the daemon's lifetime.
cmd /c "set AGENT_BROWSER_DAEMON=1&& set AGENT_BROWSER_SESSION=redmuffin&& $env:APPDATA\npm\node_modules\agent-browser\bin\agent-browser-win32-x64.exe 2>$env:TEMP\ab-daemon.log 1>$env:TEMP\ab-daemon-stdout.log"

# 4. Attach and confirm session info reports the pid from
#    ~\.agent-browser\redmuffin.pid (written by step 3's launcher).
agent-browser --session redmuffin session info --json
```

A test on 0.38.2 on 2026-10-09 confirmed the difference: the daemon attached by hand stayed alive through 8 minutes of idle with its page and preset localStorage intact, while normal daemons died within minutes of the CLI that launched them exiting. Keep the launch flags identical from one command to the next, including `--headed`, `--idle-timeout`, and the `AGENT_BROWSER_*` environment, because a changed value still restarts the daemon without a word (upstream #1742/#1835/#1939). After a close followed by an open, send the CLI output to files; if PowerShell captures it instead, the CLI can hang (upstream #1407).

---

## 3 — Standard agent workflow

Follow this procedure for any browser task: QA, a screenshot, a navigation check, or a form.

### 3.0 Default local target (99%) — frontend-only

Agent browser work on this app starts from this target by default. The user or the scenario has to name production, real Functions HTTP, or another full stack before the target changes.

| Rule                | Detail                                                                                                                                                           |
| ------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Host                | Frontend only: `http://localhost:5233` (see `rm-dev-environment` **Default mode**). Synthetic / mock data. **No API project.**                                   |
| Start               | Reuse if port is up. Otherwise start frontend-only as a harness **background** host — do not block multi-minute on startup logs; site is ready in a few seconds. |
| Stop before rebuild | Kill the host before assembly-touching rebuilds; restart after build.                                                                                            |
| Browser             | Sequential `agent-browser` with `--session redmuffin` (§2).                                                                                                      |
| Full stack          | Opt-in only when explicitly required. Do not invent API + SWA startup for ordinary QA.                                                                           |

```powershell
# Confirm / start frontend-only host first (rm-dev-environment Default mode).
# Then:

agent-browser --session redmuffin open http://localhost:5233/

agent-browser --session redmuffin wait --load networkidle
agent-browser --session redmuffin wait --fn "document.querySelector('main') !== null && document.body.innerText.length > 50"

agent-browser --session redmuffin snapshot -i
agent-browser --session redmuffin console
agent-browser --session redmuffin errors

# Route check example
agent-browser --session redmuffin find role link click --name "API HEALTH"
agent-browser --session redmuffin wait --url "**/api-health**"
agent-browser --session redmuffin wait --fn "document.body.innerText.length > 30"
agent-browser --session redmuffin snapshot -i
agent-browser --session redmuffin console

agent-browser --session redmuffin close
```

Never invent an alternate host; the ports and profiles live in `src/redmuffin.Blazor.StaticWeb/Properties/launchSettings.json`. Host conventions are in `rm-dev-environment`.

### 3.1 Production / deployed target (opt-in)

Use this target only when the task names the live site or another origin. The session rules and the Blazor wait are the same; only the base URL changes.

```powershell
agent-browser --headed --session redmuffin open https://redmuffin.net

agent-browser --session redmuffin wait --load networkidle
agent-browser --session redmuffin wait --fn "document.querySelector('main') !== null && document.body.innerText.length > 50"

agent-browser --session redmuffin snapshot -i
agent-browser --session redmuffin screenshot --annotate .tmp/page.png

agent-browser --session redmuffin find role link click --name "COUNTER"
agent-browser --session redmuffin wait --url "**/counter**"
agent-browser --session redmuffin wait --fn "document.body.innerText.length > 30"
agent-browser --session redmuffin snapshot -i

agent-browser --session redmuffin console
agent-browser --session redmuffin errors
agent-browser --session redmuffin vitals --json

agent-browser --session redmuffin close
```

---

## 4 — Verified feature matrix (redmuffin.net, 2026-06-20)

### Reliable (with workflow rules)

| Feature                                 | Notes                                     |
| --------------------------------------- | ----------------------------------------- |
| `open <url>`                            | Headed and headless                       |
| `wait --load networkidle`               | Required, not sufficient alone            |
| `wait --fn "<js>"`                      | Best Blazor boot detector                 |
| `wait --url "**/route**"`               | SPA route changes                         |
| `get url` / `get title`                 | Sanity checks                             |
| `snapshot -i`                           | ~33 refs: nav, regions, form, perf widget |
| `snapshot -i --json`                    | Machine-readable                          |
| `eval "<js>"`                           | e.g. main h1 text                         |
| `get text '@eN'`                        | Quoted refs + live session                |
| `find role/text/label/placeholder`      | **Recommended on PowerShell**             |
| `screenshot` / `--full` / `--annotate`  | Annotate maps `[N]` → `@eN`               |
| `scroll`, `is visible`                  | Basic interaction                         |
| `tab new --label <name>`                | Labeled tabs                              |
| `back` / `reload`                       | When session healthy                      |
| `console`, `errors`, `network requests` | After page load                           |
| `state save` / `state load`             | Persist auth state                        |
| `skills list` / `skills get core`       | Version-synced CLI docs                   |
| `doctor --offline --quick`              | Fast health check                         |

### Flaky / context-dependent

| Feature             | Notes                                        |
| ------------------- | -------------------------------------------- |
| `click '@eN'`       | Needs fresh snapshot; fails on `about:blank` |
| `vitals --json`     | Zeros when page not loaded                   |
| `batch --json`      | Session must be alive                        |
| `wait --text "..."` | Timed out; prefer `--fn` for Blazor          |

### Failed / not recommended

| Feature           | Notes                 |
| ----------------- | --------------------- |
| Parallel commands | Kills daemon          |
| Full `doctor`     | Hangs >60s on Windows |
| `--% click @eN`   | Does not pass through |

### Deferred (upstream docs; not verified here)

`auth save/login`, `--profile`, `--auto-connect`, `network route`, HAR,
`record`, `trace`, `profiler`, `react tree`, `mcp`, `chat`, `dogfood`,
`electron`, `slack` skills.

---

## 5 — Good snapshot on home page

When WASM is loaded, `snapshot -i` includes:

- Nav: HOME, COUNTER, WEATHER, MARKDOWN, FOUNDATION, ICONS, VIDEOS, ARTICLES,
  API HEALTH
- Regions: `main "redmuffin.StaticWeb"`, `Emoji Display`, `Interactive Controls`
- Controls: `Click me`, `Demo Input:` textbox, `Submit Form`
- PAGE PERFORMANCE: the WASM metrics widget, exposed as an interactive ref

The result is about 30 lines, where the raw DOM runs to thousands.

---

## 6 — Use cases

### High value

1. Agent-driven QA: walk the routes and watch for snapshot regressions, with the local frontend-only host as the default (§3.0).
2. Accessibility: read the ARIA roles, labels, and regions straight from the snapshot.
3. Visual evidence: attach `screenshot --annotate` output to a PR.
4. Live-site checks that complement bUnit, run on the opt-in origin in §3.1.
5. API Health: navigate to the route and read `console` and `network requests`; it stays frontend-only unless the task names a real API.
6. Web Vitals: `vitals --json`.

### Low value / skip

- `chat` mode, because the harness already has an agent.
- The Electron and Slack skills.
- The auth vault, because the site has no login.
- Repeatable test-runner scripts; use §3 once per task.

---

## 7 — Risks and mitigations

| Risk                     | Mitigation                                     |
| ------------------------ | ---------------------------------------------- |
| Silent daemon death      | §2.8 manual-daemon attach; sequential commands |
| Orphan Chrome            | §2.7 cleanup                                   |
| PowerShell `@ref`        | Default to `find` (§2.5)                       |
| Blazor boot race         | `--fn` wait on `main` (§2.3)                   |
| Accidental `close --all` | Close named session only                       |

---

## 8 — Relationship to other tools

| Tool                       | Role                                                           |
| -------------------------- | -------------------------------------------------------------- |
| bUnit                      | Component tests in isolation                                   |
| agent-browser + this skill | Live-app QA — snapshots, screenshots, console, network, vitals |
| ce-test-browser            | Disabled in Grok; use §3 workflow when enabled elsewhere       |

---

## Out of scope

Never use this skill for bUnit or TUnit work, which belongs to `rm-coding-test-mechanics` and `rm-coding-test-tdd`, or for component architecture docs, which belong to `rm-coding-ui-blazor` and `rm-coding-design-architecture`.

---

## Related

- Human doc (aligned twin): `docs/agent-browser-guide-2026-06-20.md`
- Learning: `docs/solutions/tooling-decisions/agent-browser-daemon-silent-death-windows.md`
- Upstream stub: `~/.agents/skills/agent-browser/SKILL.md`
- [agent-browser.dev](https://agent-browser.dev/)
- [GitHub: vercel-labs/agent-browser](https://github.com/vercel-labs/agent-browser)
