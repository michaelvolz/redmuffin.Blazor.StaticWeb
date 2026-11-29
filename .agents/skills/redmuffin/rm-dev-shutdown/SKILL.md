---
name: rm-dev-shutdown
description: >-
  Dev environment cleanup: stop the frontend host, close agent-browser
  sessions, kill orphan Chromium under ~/.agent-browser, and stop agent-owned
  dotnet processes while leaving Visual Studio's alone. Use when you clean up,
  tear down, end a session, stop the site, kill the host before a rebuild, free
  port 5233, close agent-browser, or deal with orphan chrome, and on rm:cleanup.
  Browser cleanup is agent-browser only. Load this skill immediately on a
  cleanup or host-stop request.
---

# rm-dev-shutdown (Parallel)

This skill cleans up the development environment quickly and in parallel. Run the three cleanup operations at once through your harness's parallel dispatch mechanism, and stay silent on the steps that succeed, so that only warnings and errors reach the reader.

## Execution

Run the three cleanup operations in parallel:

### Browser Cleanup

**agent-browser only.**

```powershell
agent-browser --session redmuffin close 2>$null
$ab = Join-Path $env:USERPROFILE '.agent-browser\browsers'
Get-CimInstance Win32_Process | Where-Object {
  ($_.Name -in 'chrome.exe','agent-browser-win32-x64.exe') -and
  ($_.CommandLine -like "*$ab*" -or $_.Name -eq 'agent-browser-win32-x64.exe' -or
   $_.CommandLine -like '*\.agent-browser\*')
} | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
```

Never kill the user's Chrome or Brave outside `~/.agent-browser`, and never run `close --all` while a human is inspecting a headed browser.

Silence is the success signal, so report only warnings or errors.

### Server Cleanup

1. Collect the Visual Studio process IDs first:
   $devenvPids = Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'devenv.exe' } | Select-Object -ExpandProperty ProcessId
2. Collect the dotnet processes:
   $dotnet = Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'dotnet.exe' }
3. Kill the dotnet processes whose ParentProcessId does not appear in $devenvPids, and only those:
   Stop-Process -Id <PID> -Force
4. Stay silent on success, and report only warnings or errors.

### Filesystem Cleanup

1. Look for a stray nul file at the root of the workspace.
2. Remove it when it is present.
3. Do not print a success summary unless there is a warning or an error.

### Verification (background)

1. Wait until the three cleanup operations finish.
2. Take one final `Get-CimInstance Win32_Process` snapshot, and request only the properties you need to judge ownership for `dotnet.exe`, `chrome.exe`, `agent-browser-win32-x64.exe`, and `devenv.exe`.
3. Filter that single snapshot in memory, and decide whether any agent-owned `dotnet.exe` survives or any Chromium or daemon under `~/.agent-browser` survives.
4. Protect Visual Studio-owned `dotnet.exe` by using the `devenv.exe` PIDs from the same snapshot.
5. Surface only warnings and errors, and print no success table or success summary.

## Global Cleanup Rules

- Never identify a process through browser pages, screenshots, or any method other than process inspection.
- Never kill a dotnet process that Visual Studio owns.
- Never halt or raise an error when a target process has already exited.

## Linux Cleanup

On Linux, the dev server runs as a systemd user unit, and two commands cover the whole cleanup:

1. **Stop dev server**: stop the unit, which kills dotnet watch and the sass watchers through the cgroup.

   ```bash
   systemctl --user stop redmuffin.Blazor.StaticWeb-sass-dotnet-watch.service 2>/dev/null
   ```

2. **Kill orphaned sass watchers**: catch the rare watchers that escaped the cgroup after a crashed session, which systemd could not track.

   ```bash
   pkill -f "sass --watch" 2>/dev/null
   ```

Never run `pkill -u $USER dotnet`, because it kills your own process. Never kill MCP server processes, because they are permanent infrastructure. Linux needs no IDE-ownership protection, because Visual Studio does not run there.
