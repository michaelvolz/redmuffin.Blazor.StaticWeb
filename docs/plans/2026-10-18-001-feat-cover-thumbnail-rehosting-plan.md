---
title: Re-host Raindrop cover thumbnails on Cloudflare R2
type: feat
status: approved
date: 2026-10-18
origin: docs/specs/2026-10-17-cover-thumbnail-rehosting-spec.md
---

# Cover thumbnail re-hosting program plan

Every Raindrop cover thumbnail moves onto Cloudflare R2 and is served from there. A visitor stops seeing the 403 that the origin hosts return, and a repeat visitor keeps the same picture because the R2 URL never changes and the browser caches it for a year.

The program enforces one rule. No R2 work may run past the free-tier ceiling for the billing cycle, and a skipped item leaves no permanent mark, so the next cycle repairs itself with no repair step.

Secret and store rules live in the spec, under "Secrets and the two stores". Local lanes, tests, and CI use the memory store. A box below that calls R2, writes a live Raindrop tag, or reads the Cloudflare API is satisfied by the memory store, a fake Raindrop client, and a fake usage reader. The one real R2 call in CI is the dedicated proof test against the long-lived test account, which mirrors the Raindrop test token. No production key enters the harness, the repository, or CI. Test values for the test R2 live in gitignored `local.settings.json` locally and in GitHub secrets for CI; the deployed package contains no such file, and `Settings` holds no fallback literal.

Units run in order. PR 1 records the fetch verdict and removes the probe. PR 2 stores and serves. PR 3 shows the result to visitors. PR 4 guards the ceiling. PR 5 adds the operator retry lever. PR 6 moves serving to a custom domain when the measurement calls for it.

## How to read this

One box is one unit of work. Every box names the evidence that checks it, such as a file, a log line, a screenshot, a test run, or a SHA. A nested box is a sub-step of the box above it. Check a box only when its evidence exists. The body is a how-to, and the appendices explain and record.

The program runs the vendor playbook `playbooks/autopilot-stack.md`, because the units are sequenced and the operator keeps landing authority. Resolve its paths once. Repository files come from `origin/master`, so the vendor playbook's `git show origin/main:<path>` form becomes `git show origin/master:<path>` here.

Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

Live lanes drive the local full stack at the PR head. After the operator lands a unit, one deployed check on `https://redmuffin.net` repeats that unit's load-bearing scenario, because only a push to `master` deploys.

The operator lands one unit at a time. PR 6 waits for a reading from PR 4.

## Program checklist

### Arm the program

- [ ] Resolve the two path roots once. Repository files use the form `git show origin/master:<path>`. The vendor playbook's own `git show origin/main:<path>` form names files in the installed pstack plugin tree, which sits outside this repository.
- [ ] Read these from trunk at program start. Re-read them at every tick.
  - [ ] `git show origin/master:.agents/skills/redmuffin/rm-dev-environment/SKILL.md`
  - [ ] `git show origin/master:.agents/skills/redmuffin/rm-agent-browser-companion/SKILL.md`
  - [ ] `git show origin/master:.agents/skills/redmuffin/rm-coding-build-repo-config-companion/SKILL.md`
  - [ ] `git show origin/master:docs/specs/2026-10-17-cover-thumbnail-rehosting-spec.md`
  - [ ] `git show origin/master:docs/plans/2026-10-18-001-feat-cover-thumbnail-rehosting-plan.md`, or read the working-tree copy until the plan itself lands on `master`.
  - [ ] The execution playbook `playbooks/autopilot-stack.md`, the shipping playbook, the opening-a-pr playbook, and `swarm/SKILL.md` from the installed pstack plugin tree.
- [ ] State the protocol and this plan to the operator, then stop. Start execution only on the operator's explicit go.
- [ ] On the operator's go, arm the audit tick as `/loop 1h` with the tick prompt below. Skip this box when the operator runs the units by hand.
- [ ] Use this tick prompt, verbatim. "Re-read the execution playbook from trunk. Audit the operation against it and fix drift in this tick. Probe every active lane and judge progress by side effects only. Stand down a stuck lane and dispatch its replacement now. Then post a short status message to the operator in chat only when the audit found a tracked change that no earlier status message reported, such as a PR opened, a code-ready head, a round launched or closed, a verdict, a merge, a stuck agent and the action taken, a blocker added or cleared, or a decision only the operator can make. Name every such change and nothing else. Do not repeat a table, the merged list, or an unchanged blocker. If the audit found none, end the turn with no reply text. Either way, log this tick's row in your decision trail. The row names the items reported, or none."
- [ ] On the operator's hold or stand-down, send every owner a zero-writes order at once.

### Spawn owners

- [ ] Spawn one owner per unit with the full lifecycle the execution playbook names. Name the model on every dispatch.
- [ ] Follow this dependency graph, one unit at a time. Start a dependent unit only after its parent is merged to `master`.
  - [ ] PR 1 is first. It branches from `master`.
  - [ ] PR 2 depends on PR 1's recorded verdict.
  - [ ] PR 3 depends on PR 2.
  - [ ] PR 4 depends on PR 2.
  - [ ] PR 5 depends on PR 2.
  - [ ] PR 6 depends on PR 4's usage reading.
- [ ] Branch every unit from the current `master`, and land that unit before the next dependent unit starts.
- [ ] Hold the file boundaries. PR 2 touches `src/redmuffin.Blazor.StaticWeb.Api/**`, the debug page family under `src/redmuffin.Blazor.StaticWeb.Pages/Debug/**`, `Directory.Packages.props`, `tests/redmuffin.Blazor.StaticWeb.Api.Tests/**`, and the spec.
- [ ] Hold the review gate. PR 2, PR 3, PR 4, PR 5, and PR 6 change an interaction. Each waits for the operator's review in chat with screenshots and a video before merge.

### PR mechanics, for every PR

- [ ] Resolve the forge once. Use `gh`, because this repository has no Origin CLI. Record any fallback.
- [ ] The forge configuration was verified on 2026-10-18. `master` carries no branch protection and no rulesets, so no review and no check blocks a merge. Both workflows run on `pull_request`, and the deploy workflow runs change detection plus all seven test projects on a PR, then stops. Merge commit, squash, and rebase are all enabled, and auto-merge is off.
- [ ] The operator pushes the branch and merges the PR. The agent opens the PR and watches the checks with `gh pr checks --watch`.
- [ ] Open the PR ready, never draft, per the vendor `playbooks/opening-a-pr.md`. Every PR targets `master`.
- [ ] Run `dotnet build --verbosity quiet` and the unit boxes before the PR-facing push. Push with hooks on.
- [ ] Run the vendor `/deslop` before each commit and `/no-comments` before review.
- [ ] Triage every Bugbot and security-reviewer comment per the vendor `references/bugbot-triage.md`.
- [ ] Rebase onto current `master` before the code-ready report and babysit. Keep that merge base in fix rounds. Rebase again only at merge prep, on a conflict with `master`, or on a CI failure that comes from a change on `master`.

### Verdict and merge, for every PR

- [ ] A full swarm runs once, at the code-ready head. Another full swarm runs only for new behavior, a redesign, or a large new diff. A rebase, a conflict resolution, or a minor fix gets a single verifier at the new head.
- [ ] One gates lane, the live lanes from the unit's **Verify, live** block, the perf lane from its **Verify, perf** block, and two audit lanes that read the diff and the receipts and distrust the PR body. A unit that removes code carries fewer lanes than one that adds behavior.
- [ ] Clean only when every lane is `PASS`. Findings go back to the owner, including a defect that a lane filed as a note.
- [ ] Land one unit at a time. The operator merges the PR into `master` with a merge commit, which matches the dependabot merges already in this history. The next dependent unit then starts from the new `master`. Apply the patch-id rule from the vendor `playbooks/shipping.md` before trusting any older verdict.

### Boot recipe, for every live lane

Each lane drives the local full stack at the PR head, in its own browser session. The vendor `control-ui` skill is not installed here, so the browser skill is `rm-agent-browser-companion`.

- [ ] `git fetch origin <head-branch> && git checkout <head SHA>`.
- [ ] Start the API host from its own directory. Run `cd src/redmuffin.Blazor.StaticWeb.Api; dotnet run`, because the Functions host resolves its output path against the shell's working directory and refuses to start from the repo root. It listens on `http://localhost:7071`.
- [ ] Start the frontend with `dotnet run --project src/redmuffin.Blazor.StaticWeb --launch-profile https`, and wait for `http://localhost:5233` to answer. That origin fakes the Function calls, because `Program.cs` selects the synthetic modules when the base address holds `localhost:5233`.
- [ ] Start the SWA proxy with `swa start http://localhost:5233 --api-location http://localhost:7071/api`. It serves the real API at `http://localhost:4280`. `src/SwaLauncher/Program.cs` runs that command for Visual Studio, and `scripts/Start.ps1` runs all three processes. Drive a lane that needs real API data on `http://localhost:4280`.
- [ ] Deliver input only through `agent-browser` commands from `rm-agent-browser-companion`, one session name per lane. Read-only diagnostics are the Functions host log, `curl` against `http://localhost:7071/api/<Function>`, and the debug pages.
- [ ] Save every screenshot under `$env:TEMP/swarm`, in one folder per unit and lane, and return the full paths with the report.

## Record the fetch verdict and remove the probe (PR 1)

**Depends on.** None.

**Files.**

- [ ] Read `src/redmuffin.Blazor.StaticWeb.Api/Functions/CoverFetchProbeFunction.cs` and `CoverFetchProbeFunction.Logging.cs`, then delete both.
- [ ] Delete `src/redmuffin.Blazor.StaticWeb.Pages/Debug/FetchProbe/FetchProbe.razor`, `FetchProbe.razor.cs`, and `FetchProbe.Logging.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Pages/Debug/DebugIndex.razor` to drop the Fetch Probe card.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Pages/Debug/Components/DebugNavigation.razor` to drop the Fetch Probe entry.
- [ ] Edit `docs/specs/2026-10-17-cover-thumbnail-rehosting-spec.md` to record the verdict, close open item 1, and bump `version` with `last_updated`.

**Build.**

- [ ] Confirm open item 1 of the spec holds the recorded verdict with its JSON, date, and deployed SHA. The probe page is removed in this unit, so do not re-run it. A missing or ambiguous verdict stops the unit.
- [ ] Delete the probe files and drop the card and the nav entry.
- [ ] The recorded verdict is 200, so PR 2 fetches from the Function. Do not add a Worker.

**You see.**

- [ ] `/debug` lists two cards. Fetch Probe is absent from the index and from the nav.
- [ ] No `fetchprobe` or `CoverFetchProbe` string survives outside `docs/`.
- [ ] `curl -s -o /dev/null -w "%{http_code}" https://redmuffin.net/api/CoverFetchProbe` prints 404 after the operator lands the unit.
- [ ] The spec's open item 1 holds the recorded verdict with its date and the deployed SHA.

**Verify, unit.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] Confirm no test names the probe. Run `dotnet build --verbosity quiet`, then `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Tests` and `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Api.Tests`. Both pass.

**Verify, live.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked. Ten lanes on `OpenCode-Go/DeepSeek-V4.1-Flash` at the PR head, per the boot recipe.

- [ ] Lane 1. Regression lane against trunk. Save `pr1-lane1-helloworld.png`. Pass when `https://redmuffin.net/api/HelloWorld` prints 200 at trunk and at head.
- [ ] Lane 2. The probe route is gone. Save `pr1-lane2-probe-404.png`. Pass when `https://redmuffin.net/api/CoverFetchProbe` prints 404 at the deployed head.
- [ ] Lane 3. The sweep is empty. Save `pr1-lane3-sweep.png`. Pass when no `fetchprobe` or `CoverFetchProbe` string survives outside `docs/`.
- [ ] Lane 4. The index lost the card. Save `pr1-lane4-index.png`. Pass when `DebugIndex.razor` has no Fetch Probe link.
- [ ] Lane 5. The nav lost the entry. Save `pr1-lane5-nav.png`. Pass when `DebugNavigation.razor` has no Fetch Probe link.
- [ ] Lane 6. The function file is gone. Save `pr1-lane6-function-gone.png`. Pass when `CoverFetchProbeFunction.cs` is absent.
- [ ] Lane 7. The page file is gone. Save `pr1-lane7-page-gone.png`. Pass when `FetchProbe.razor` is absent.
- [ ] Lane 8. The host tests pass. Save `pr1-lane8-host-tests.png`. Pass when `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Tests` exits 0.
- [ ] Lane 9. The API tests pass. Save `pr1-lane9-api-tests.png`. Pass when `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Api.Tests` exits 0.
- [ ] Lane 10. The deployed app still serves. Save `pr1-lane10-deployed.png`. Pass when HelloWorld prints 200 and CoverFetchProbe prints 404. No R2 call.

**Verify, perf.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] Metric. HTTP status of HelloWorld and of CoverFetchProbe at the deployed head.
- [ ] Probe. One curl of each URL after the operator lands the unit.
- [ ] Baseline. Record the trunk HelloWorld status first.
- [ ] Rule. Head HelloWorld stays 200. Head CoverFetchProbe is 404. The unit makes no R2 call.

**Review gate.** None. PR 1 is not review-gated.

**Merge.**

- [ ] Root's clean verdict at the exact head SHA.
- [ ] Bugbot triage done.
- [ ] Rebased onto `master` after the verdict, patch id unchanged.
- [ ] Merged into `master` by the operator with a merge commit after the clean verdict.

## Store every cover in R2 and serve the cached URL (PR 2)

**Depends on.** PR 1's recorded verdict.

**Files.**

- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/ThumbnailKey.cs`.
- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/CoverFetchPolicy.cs`.
- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/R2ThumbnailStore.cs`.
- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/ThumbnailResolution.cs`.
- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/ThumbnailEnricher.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Core/RaindropListFetcher.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Core/Settings.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Program.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Functions/RaindropListVideos.cs` and `RaindropListArticles.cs`.
- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Functions/ThumbnailStatusFunction.cs` and its `.Logging.cs`.
- [ ] Create `src/redmuffin.Blazor.StaticWeb.Pages/Debug/Thumbnails/Thumbnails.razor`, `Thumbnails.razor.cs`, and `Thumbnails.Logging.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Pages/Debug/DebugIndex.razor` and `Components/DebugNavigation.razor` to add the page.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb/staticwebapp.config.json` to add an `X-Robots-Tag: noindex, nofollow` header for `/debug/*`.
- [ ] Edit `Directory.Packages.props` and `src/redmuffin.Blazor.StaticWeb.Api/redmuffin.Blazor.StaticWeb.Api.csproj` to add `AWSSDK.S3`.
- [ ] Edit `tests/redmuffin.Blazor.StaticWeb.Api.Tests/Core/RaindropListFetcher_Tests.cs`, and create the new test files beside it.

**Build.**

- [ ] Model the per-item resolution as one closed set in `ThumbnailResolution.cs`. The states are `Tagged`, `Stored`, `FailedVerdict`, `FailedTransient`, and `Untagged`. Encode the retry curve as data, a verdict-class schedule of one day and a transient-class schedule of one hour, six hours, one day, and three days, rather than as branching.
- [ ] Derive the object key as `covers/<sha256-of-cover-url>` with no extension in `ThumbnailKey.cs`, and the tombstone key as `negative/<sha256>.json`. A tagged item has no stored extension and the source URL carries none, so the key must be buildable from the hash alone. Store the validated type as the object's `Content-Type`.
- [ ] Write the object before the tag write. A failed tag write leaves the item untagged, so the next request finds the object and tags it again.
- [ ] Write the `thumbnail-cached` tag only on success, and only when `ThumbnailStore` is `R2`. `Memory` never writes a tag. A failed item stays untagged and is found through its tombstone, so PR 5's lever needs no tag removal.
- [ ] Skip the origin fetch while a tombstone is active, and retry through the curve once its next attempt time has passed.
- [ ] Bound the whole pass with a total budget of eight seconds and a per-item fetch timeout of five seconds, inside the 45-second limit on one SWA API request.
- [ ] Bound parallel origin fetches to six.
- [ ] Validate the cover URL in `CoverFetchPolicy.cs` before the request and at connect time. Accept HTTPS on port 443 only, with no user info and no fragment. Reject an IP-literal host, including decimal, octal, hexadecimal, and IPv4-mapped IPv6 forms. Reject loopback, private, link-local, carrier-grade NAT, multicast, unspecified, and cloud-metadata addresses, including `169.254.169.254` and Azure's `168.63.129.16`. Resolve the host once over IPv4 only, validate the address in `SocketsHttpHandler.ConnectCallback`, and connect to that validated address, with `AllowAutoRedirect` off and `UseProxy` off. Follow at most three redirects by hand and revalidate every hop. Refuse an HTTP downgrade. Send no cookies, no authorization header, and no Raindrop token to the origin. Keep the platform's certificate validation and install no permissive validation callback.
- [ ] Validate the response. Cap the body at 5 MB through a bounded stream and the fetch at five seconds. Send `Accept-Encoding: identity` and turn automatic decompression off, so a compressed body cannot expand past the cap. Accept only `image/png`, `image/jpeg`, `image/webp`, `image/gif`, or `image/avif`, and check the magic bytes against the declared type. Reject SVG, HTML, and every other type regardless of the file extension. Set the validated type as the object's `Content-Type` on upload.
- [ ] Bound every store call with the pass's cancellation token and a timeout below the five-second fetch budget. Configure the S3 client with one retry, and count that retry in the guard's worst-case projection in PR 4, so one logical upload cannot spend an unbounded number of Class A operations or outlive the pass.
- [ ] Record a tombstone as the failure class, the attempt count, and the next attempt time only. Store no response body, no header, and no credential.
- [ ] Keep the list contract at the boundary. Any R2 or origin error degrades that item to no cached URL, and the response still returns every item with its original `Cover` value.
- [ ] Serve `CachedThumbUrl` only when the object exists, or when the item carries the tag.
- [ ] Fetch from the Function. The PR 1 verdict was 200, so this unit adds no Worker.
- [ ] Read `ThumbnailStore` from `Settings.cs`. Absent selects the memory store. Any value other than `R2` selects the memory store and logs one misconfiguration line. Register the enricher only when `ThumbnailStore` is `R2` and the storage set is present, which is `R2AccountId`, `R2AccessKeyId`, `R2SecretAccessKey`, `R2Bucket`, and `R2PublicBaseUrl`. A missing storage value under `R2` logs one loud line and is reported by the status Function, and the list still returns.
- [ ] Inject `Settings` directly in the list Functions and the status Function, so the singleton that `Program.cs` validates is the one the Functions read. Remove the `IOptions<Settings>` injection. Align the environment-variable names to the configured spelling (`RainDropClientId`, `RainDropClientSecret`, `RainDropTestToken`) and use the same spelling for every R2 name, because Linux lookup is case-sensitive.
- [ ] Expose the status Function behind `AuthorizationLevel.Function`, so it rides the existing SWA proxy path, and report the settings' presence without printing a value. Build a response type with booleans and counts, and never return the `Settings` instance, which serializes every configured value.
- [ ] Do not add a production R2 key to `local.settings.json`, to source, to a workflow, or to chat. Test values for the test R2 live in gitignored `local.settings.json` locally and in GitHub secrets for CI, mirroring `RainDropTestToken`. Local lanes and CI run with no `ThumbnailStore` setting, so the memory store is selected. `Settings` holds no fallback literal, because a fallback would ship a test key to Azure and hide a missing app setting.
- [ ] The operator sets `ThumbnailStore` to `R2` in the Azure Function application settings, the same place as `RainDropTestToken`, only when the feature should go live. The spec records that place. The repository holds no secret.

**You see.**

- [ ] A test with fixture items and the memory store returns `CachedThumbUrl` for every cover the store accepted.
- [ ] The memory store records `covers/<hash>` with the header `Cache-Control: public, max-age=31536000, immutable`.
- [ ] The fake Raindrop client records `thumbnail-cached`, and the cover field still holds the original value. The live Raindrop account is not written.
- [ ] `/debug/thumbnails` lists each item from the last list pass observed on this instance, with its resolution state, its key, and its tombstone state, and labels the snapshot with its observation time. A recycled instance may have no snapshot.
- [ ] The Functions log holds one decision line per item and one line per R2 operation.
- [ ] With R2 unreachable, the list still returns every item and the page still renders.
- [ ] A fixture item whose cover is an HTTP URL or a private address renders the placeholder. The log names the rejected URL, and no origin request is made.
- [ ] A fixture item whose cover answers with HTML, SVG, a body over 5 MB, or bytes that disagree with the declared type renders the placeholder and is tombstoned under the verdict class.

**Verify, unit.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] `tests/redmuffin.Blazor.StaticWeb.Api.Tests` gains cases for the key derivation (a stable hash with no extension, and a query string on the cover), the state machine (each state to its next state), the retry curve (a verdict-class failure retries once after a day, a transient-class failure follows its four-step curve, and the fourth transient failure tombstones), the write order (the object lands before the tag), a refused tag write that leaves the item untagged and still serves on the next pass, and the degrade path (an R2 failure leaves `CachedThumbUrl` null and keeps `Cover`).
- [ ] Add validation cases that fetch nothing and return no `CachedThumbUrl`. The cases cover an HTTP URL, a loopback URL, a private address, a metadata address, a decimal IP literal, an octal IP literal, a hexadecimal IP literal, a redirect to a private address, a fourth redirect, an oversized stream, a compressed body that expands past 5 MB, an HTML body, an SVG body, and a PNG body whose declared type is HTML.
- [ ] Add one dedicated integration proof test that reads the test R2 values directly, puts one fixture object under a fixed test key, reads it back, and deletes it. The test skips with a visible reason when the values are absent, so a fork pull-request run reports the skip instead of passing silently. The test never reads `Settings` and never writes a Raindrop tag.
- [ ] Add a status response case that serializes the response and asserts it holds booleans and counts only, with no configured value anywhere in the body.
- [ ] Run `dotnet build --verbosity quiet`, then `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Api.Tests`.

**Verify, live.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked. Ten lanes on `OpenCode-Go/DeepSeek-V4.1-Flash` at the PR head, per the boot recipe.

- [ ] Lane 1. Regression lane against trunk. Load `/videos` at trunk and at head and compare the item count and the cover URLs. Save `pr2-lane1-list-parity.png`. Pass when the item count matches and every head item keeps its original `Cover` value.
- [ ] Lane 2. First pass over fixture covers in the test. Save `pr2-lane2-first-fetch.png`. Pass when the log shows one origin fetch and one memory-store put per uncached cover, and the run makes no R2 call.
- [ ] Lane 3. Second pass over the same fixtures. Save `pr2-lane3-second-load.png`. Pass when the log shows no origin fetch and no store write.
- [ ] Lane 4. The tag landed on the fake Raindrop client. Save `pr2-lane4-tag.png`. Pass when `thumbnail-cached` is present and `cover` is unchanged. The test does not write the live Raindrop account.
- [ ] Lane 5. The stored object carries a public URL and the immutable cache header. Save `pr2-lane5-header.png`. Pass when the header is `Cache-Control: public, max-age=31536000, immutable`. A browser fetch of a real object uses the test account's public URL when the test values are loaded locally.
- [ ] Lane 6. A refused cover in the fixture set. Save `pr2-lane6-tombstone.png`. Pass when the memory store holds one tombstone under `negative/`, the second pass makes no origin request for that item, and the item returns no `CachedThumbUrl`.
- [ ] Lane 7. The store throws. Save `pr2-lane7-degrade.png`. Pass when every item still returns with its `Cover` value and `CachedThumbUrl` is null. No real endpoint is contacted.
- [ ] Lane 8. The time budget holds on 30 fixture covers in the test. Save `pr2-lane8-budget.png`. Pass when the pass stops at the budget and answers inside 40 seconds. No live list call.
- [ ] Lane 9. `/debug/thumbnails` reports state. Save `pr2-lane9-debug-status.png`. Pass when every row shows a resolution state and a key.
- [ ] Lane 10. The deployed check after the operator lands the unit. Save `pr2-lane10-deployed.png`. Pass when `https://redmuffin.net/api/RaindropListVideos` answers 200 and the body keeps each original `Cover`. `CachedThumbUrl` appears only after the operator sets `ThumbnailStore` to `R2` in Azure.

**Verify, perf.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] Metric. Wall time of `GET /api/RaindropListVideos` at trunk and at head, and the count of store writes one request logs.
- [ ] Probe. Ten `curl -w "%{time_total}"` calls at trunk and ten at head against the local API host. With no `ThumbnailStore` setting, the host must make zero R2 calls. Read that count from the Functions log, not from the Cloudflare API.
- [ ] Baseline. Record the trunk median wall time and the trunk R2 operation count of zero first.
- [ ] Rule. In the steady state, where every fixture item carries the tag, the head median must not exceed the trunk median by more than 100 ms and one request must consume zero store writes. The first pass over 30 fixture covers must finish inside 40 seconds.

**Review gate.** The operator reviews before merge.

- [ ] Copy the lane 1, lane 9, and lane 10 screenshots into the review folder as `pr2-review-list-parity.png`, `pr2-review-debug-status.png`, and `pr2-review-deployed.png`.
- [ ] Record a 30 to 60 second video of `/debug/thumbnails` showing whether each setting is present and showing no setting value. Save it as `pr2-review.mp4`.
- [ ] Post the screenshots and the video in chat. Stop at merge-ready. Wait for the operator's click.

**Merge.**

- [ ] Root's clean verdict at the exact head SHA.
- [ ] Bugbot triage done.
- [ ] Rebased onto the current `master` at merge prep, patch id unchanged.
- [ ] Merged into `master` by the operator with a merge commit after the clean verdict.

## Show the cached thumbnail to visitors (PR 3)

**Depends on.** PR 2.

**Files.**

- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Common/Raindrop/RaindropItem.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Modules/Raindrop/Models/PrunedRaindropItem.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Modules/Raindrop/Extensions/RaindropItemExtensions.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Modules/Raindrop/Cache/RaindropItemsCache.cs`, `IRaindropItemsCache.cs`, and `RaindropItemsStorageAdapter.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Modules/Raindrop/Models/RaindropCacheMetadata.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Modules/Raindrop.Contracts/IRaindropItemsStorage.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Modules/Raindrop/RaindropItemsUseCases.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb/Core/ImagePlaceholder/Services/ImagePlaceholderService.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Components/Raindrop/RaindropItemList.razor.cs`.
- [ ] Edit `tests/redmuffin.Blazor.StaticWeb.Modules/Raindrop.Tests`, `tests/redmuffin.Blazor.StaticWeb.Tests`, and the `Videos.Tests` and `Articles.Tests` page test projects.

**Build.**

- [ ] Add `CachedThumbUrl` to `RaindropItem` in Common. The source-generated context `RaindropJsonSerializerContext` picks the property up, so no context edit is needed.
- [ ] Add the field to `PrunedRaindropItem` as `[JsonPropertyName("u")]` with `WhenWritingDefault`, validate it as an absolute URI beside `Cover`, and copy it in both directions in `RaindropItemExtensions`.
- [ ] Compare `RaindropCacheMetadata.Version` against the current version on read in `RaindropItemsCache`, and treat a mismatch as a miss. Bump the version string to `2.0`.
- [ ] Prefer `CachedThumbUrl` over `Cover` in `ImagePlaceholderService.GetImageUrl`, and fall back to `Cover` when the field is null. Key the failure cache by the displayed URL in `RaindropItemList.razor.cs`, so a failure recorded for the old cover cannot mask a new `CachedThumbUrl`, and a failed thumbnail is remembered under its own URL.
- [ ] Derive the pending count in `RaindropItemsUseCases.FetchAndCacheAsync` from the fetched items, `CachedThumbUrl is null`, so the HTTP list body stays the bare array. Pass a cache lifetime into the storage port. Write a ten-minute lifetime while the count is above zero, and the four-week lifetime when it is zero.
- [ ] Leave the placeholder path unchanged for an item with no thumbnail and a failed image load.

**You see.**

- [ ] A fixture item with `CachedThumbUrl` renders that URL. A fixture item without it renders `Cover`. The live site keeps today's images until the operator sets `ThumbnailStore` to `R2` in Azure.
- [ ] A browser profile that held a version 1.0 cache entry re-fetches the list once, then shows the cached thumbnails.
- [ ] An item whose thumbnail is missing renders its placeholder and never a broken image.
- [ ] While any item lacks a thumbnail, the stored cache entry carries a ten-minute lifetime.

**Verify, unit.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] `tests/redmuffin.Blazor.StaticWeb.Modules/Raindrop.Tests` gains cases for the prune round trip with the new field, a version mismatch treated as a miss, and the lifetime chosen from the pending count.
- [ ] `tests/redmuffin.Blazor.StaticWeb.Tests` gains cases for `GetImageUrl` preferring the cached URL, falling back to the cover, and ignoring a failure recorded for the old cover when a new `CachedThumbUrl` arrives.
- [ ] `tests/redmuffin.Blazor.StaticWeb.Pages/Videos.Tests` and `tests/redmuffin.Blazor.StaticWeb.Pages/Articles.Tests` assert the rendered `img` source.
- [ ] Run `dotnet build --verbosity quiet`, then `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Tests`, `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Modules/Raindrop.Tests`, `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Pages/Videos.Tests`, and `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Pages/Articles.Tests`.

**Verify, live.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked. Ten lanes on `OpenCode-Go/DeepSeek-V4.1-Flash` at the PR head, per the boot recipe.

- [ ] Lane 1. Regression lane against trunk. Load `/videos` at trunk and at head and compare the rendered grid. Save `pr3-lane1-grid-parity.png`. Pass when the same items render. Image hosts stay as they are while `ThumbnailStore` is absent.
- [ ] Lane 2. A stale cache from before the change. Seed a version 1.0 cache entry and load `/videos`. Save `pr3-lane2-version-miss.png`. Pass when the app treats the old entry as a miss and loads the list again.
- [ ] Lane 3. The cached URL wins in the component test. Save `pr3-lane3-videos-thumbs.png`. Pass when a fixture with `CachedThumbUrl` renders that URL.
- [ ] Lane 4. `/articles` does the same. Save `pr3-lane4-articles-thumbs.png`. Pass when a fixture with `CachedThumbUrl` renders that URL, and a fixture without it renders `Cover`.
- [ ] Lane 5. No R2 request on the live page. Load `/videos` and read the network log. Save `pr3-lane5-network.png`. Pass when the page makes no request to R2.
- [ ] Lane 6. A missing thumbnail. Load a list that holds an item with no cached URL. Save `pr3-lane6-placeholder.png`. Pass when the placeholder renders and no broken image appears.
- [ ] Lane 7. Repeat visits. Load `/videos` five times in the same profile. Save `pr3-lane7-repeat.png`. Pass when only the first load fetches an image over the network.
- [ ] Lane 8. The pending path in the storage test. Save `pr3-lane8-pending-heal.png`. Pass when the stored entry carries the ten-minute lifetime while the pending count is above zero.
- [ ] Lane 9. The browser caches the image. Save `pr3-lane9-immutable.png`. Pass when the second load of the same image makes no network request.
- [ ] Lane 10. The deployed check after the operator lands the unit. Save `pr3-lane10-deployed.png`. Pass when `https://redmuffin.net/videos` renders the same grid. Thumbnails move to the cached host only after the operator sets `ThumbnailStore` to `R2` in Azure.

**Verify, perf.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] Metric. Time to first thumbnail paint on `/videos` at trunk and at head, and the number of origin-host image requests one load makes.
- [ ] Probe. Five cold-profile loads at trunk and five at head, interleaved, with the paint time read from the browser performance entries.
- [ ] Baseline. Record the trunk median paint time and the trunk origin-request count first.
- [ ] Rule. While `ThumbnailStore` is absent, the head median paint time must not exceed the trunk median by more than 500 ms, and the page must make zero requests to R2.

**Review gate.** The operator reviews before merge.

- [ ] Copy the lane 3, lane 6, and lane 7 screenshots into the review folder as `pr3-review-videos.png`, `pr3-review-placeholder.png`, and `pr3-review-repeat.png`.
- [ ] Record a 30 to 60 second video of a first load and a repeat load. Save it as `pr3-review.mp4`.
- [ ] Post the screenshots and the video in chat. Stop at merge-ready. Wait for the operator's click.

**Merge.**

- [ ] Root's clean verdict at the exact head SHA.
- [ ] Bugbot triage done.
- [ ] Rebased onto the current `master` at merge prep, patch id unchanged.
- [ ] Merged into `master` by the operator with a merge commit after the clean verdict.

## Guard the free tier for the billing cycle (PR 4)

**Depends on.** PR 2, and open verification item 5 closed, where the analytics token carries Account Analytics Read and Billing Read and the operator has set it in Azure.

**Files.**

- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/R2UsageReader.cs`.
- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/ThumbnailUsageGuard.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/ThumbnailEnricher.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Core/Settings.cs` and `Program.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Functions/ThumbnailStatusFunction.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Pages/Debug/Thumbnails/Thumbnails.razor` and its code-behind.
- [ ] Edit `tests/redmuffin.Blazor.StaticWeb.Api.Tests` with the new cases.

**Build.**

- [ ] Read the cycle window from `GET /accounts/<account_id>/subscriptions` and take `current_period_start` and `current_period_end`. Cache the window for six hours, because a cycle boundary does not move.
- [ ] Read storage and operations from the Cloudflare GraphQL API over that window, with `r2StorageAdaptiveGroups` for storage and `r2OperationsAdaptiveGroups` for operations. R2 has no REST metrics endpoint. Map each `actionType` to Class A or Class B, sum only the two classes, clamp the window to the 31-day maximum, and cache the reading for five minutes. An action type outside the mapping fails closed with one loud line, because an unclassified operation must not read as free headroom.
- [ ] Use `R2AnalyticsToken` for the account reads. It carries Account Analytics Read and Billing Read. Use `R2AccessKeyId` and `R2SecretAccessKey` for object reads and writes. They are bucket-scoped Object Read & Write. The storage token never reads account data, and the analytics token never writes an object.
- [ ] Decide with headroom. Allow while the used count stays under 70 percent of the free-tier limit for that resource, and stay strictly under the rounded-up billing unit, because R2 bills a partial unit as a full one.
- [ ] Fail closed on a failed read. Log the failure loudly, deny new R2 work, and keep serving the tagged items, which need no R2 access.
- [ ] Gate only the untagged path. A tagged item derives its URL with no R2 access and no guard call.
- [ ] Leave no mark on a denial. Write no object, no tombstone, and no tag, so the item stays untagged and the next cycle processes it with no repair step.
- [ ] Report the untagged items that a denial skipped in the pending count, so the client's short cache lifetime covers the denial.
- [ ] Show the cycle window, the used counts, the headroom, and the last read time on `/debug/thumbnails`.

**You see.**

- [ ] `/debug/thumbnails` shows the cycle window, the used Class A and Class B counts, the storage figure, and the remaining headroom.
- [ ] With the guard tripped by hand, a fixture list writes nothing to the memory store and returns no `CachedThumbUrl` for untagged items.
- [ ] With the guard tripped by hand, tagged items still return their `CachedThumbUrl`.
- [ ] With the guard's read failing, the log holds the failure line and the tagged items still serve.

**Verify, unit.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] `tests/redmuffin.Blazor.StaticWeb.Api.Tests` gains cases for the headroom decision at the boundary, the rounded-up unit rule, the closed path on a failed read, and the no-mark property of a denial.
- [ ] Add a fixture row for each known `actionType` and assert its class, and add an unknown action type that must fail closed with one loud line.
- [ ] Run `dotnet build --verbosity quiet`, then `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Api.Tests`.

**Verify, live.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked. Ten lanes on `OpenCode-Go/DeepSeek-V4.1-Flash` at the PR head, per the boot recipe.

- [ ] Lane 1. Regression lane against trunk. Load `/videos` at trunk and at head with the guard allowing. Save `pr4-lane1-allow.png`. Pass when the same thumbnails render at both heads.
- [ ] Lane 2. The reading matches the fake. Save `pr4-lane2-usage.png`. Pass when the reported used counts match the fake usage reader for the same window. No live Cloudflare call.
- [ ] Lane 3. The cycle window matches the fixture. Save `pr4-lane3-cycle.png`. Pass when the shown start and end equal the fake subscription payload. No live subscription call.
- [ ] Lane 4. A tripped guard writes nothing. Save `pr4-lane4-denied-write.png`. Pass when the memory-store object count is unchanged and the fake Class A count is unchanged.
- [ ] Lane 5. A tripped guard still serves tagged items. Save `pr4-lane5-tagged-serve.png`. Pass when every tagged item still returns its cached URL.
- [ ] Lane 6. A tripped guard leaves no tombstone. Save `pr4-lane6-no-mark.png`. Pass when the memory store's `negative/` prefix gains no object.
- [ ] Lane 7. The client heals in the test. Save `pr4-lane7-heal.png`. Pass when a denied item stays untagged, the next allowed pass returns `CachedThumbUrl`, and no manual cache clear is required.
- [ ] Lane 8. A failed read fails closed. Save `pr4-lane8-fail-closed.png`. Pass when the log holds the failure line and the memory store gains no object.
- [ ] Lane 9. A failed read keeps the site working. Save `pr4-lane9-site-alive.png`. Pass when `/videos` renders every item.
- [ ] Lane 10. The deployed check after the operator lands the unit. Save `pr4-lane10-deployed.png`. Pass when the deployed `/debug/thumbnails` loads and prints no setting value. A live cycle window appears only after the operator sets the analytics token in Azure.

**Verify, perf.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] Metric. Added wall time on `GET /api/RaindropListVideos` from the guard, and the count of reads the fake usage reader records.
- [ ] Probe. Ten `curl -w "%{time_total}"` calls with a warm guard cache and ten with a cold one, against the local API host, with the call count read from the Functions log.
- [ ] Baseline. Record PR 2's head median, measured with no guard in place.
- [ ] Rule. A warm guard must add under 5 ms to the median. The fake usage reader records at most one read on a warm cache and at most three reads on a cold cache. No live Cloudflare call.

**Review gate.** The operator reviews before merge.

- [ ] Copy the lane 4, lane 5, and lane 7 screenshots into the review folder as `pr4-review-denied.png`, `pr4-review-tagged.png`, and `pr4-review-heal.png`.
- [ ] Record a 30 to 60 second video of the tripped state and the healed state. Save it as `pr4-review.mp4`.
- [ ] Post the screenshots and the video in chat. Stop at merge-ready. Wait for the operator's click.

**Merge.**

- [ ] Root's clean verdict at the exact head SHA.
- [ ] Bugbot triage done.
- [ ] Rebased onto the current `master` at merge prep, patch id unchanged.
- [ ] Merged into `master` by the operator with a merge commit after the clean verdict.

## Clear the tombstones from the debug page (PR 5)

**Depends on.** PR 2.

**Files.**

- [ ] Create `src/redmuffin.Blazor.StaticWeb.Api/Functions/ThumbnailTombstoneResetFunction.cs` and its `.Logging.cs`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Core/Settings.cs` to add `R2ResetToken`.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Api/Core/Thumbnails/R2ThumbnailStore.cs` to list and delete by prefix.
- [ ] Edit `src/redmuffin.Blazor.StaticWeb.Pages/Debug/Thumbnails/Thumbnails.razor` and its code-behind to add the button.
- [ ] Edit `tests/redmuffin.Blazor.StaticWeb.Api.Tests` with the new cases.

**Build.**

- [ ] Add a list and a delete-by-prefix operation to the store, and delete every object under `negative/` in one call path.
- [ ] Expose the reset as a Function behind `AuthorizationLevel.Function`, and return the number of deleted objects.
- [ ] Require a second operator gate. Read `R2ResetToken` from the environment; when it is absent or shorter than 32 random bytes, return 503 and delete nothing. Compare the `X-Operator-Token` header in constant time with `CryptographicOperations.FixedTimeEquals`, and return 401 without deleting anything when the header is missing or wrong. The Debug page asks the operator for the token at press time in a password input with autocomplete off, keeps it only in component memory, and clears the field after the call.
- [ ] Page the list at 1000 keys and keep the whole reset inside the 45-second SWA request limit. Report the deleted count, and log one line when the count exceeds 1000 so a second press is expected.
- [ ] Add the button to `/debug/thumbnails` and show the deleted count.
- [ ] Leave the `covers/` prefix untouched, so the lever never deletes a working thumbnail.

**You see.**

- [ ] The button reports the number of tombstone objects the memory store deleted.
- [ ] After a reset, the fake client retries a previously failed item, and its log line shows the retry. The test does not call the live Raindrop list.
- [ ] The memory store's `covers/` count is unchanged after a reset.
- [ ] A reset call with no operator token or a wrong token returns 401 and leaves the `negative/` prefix unchanged.

**Verify, unit.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] `tests/redmuffin.Blazor.StaticWeb.Api.Tests` gains cases for the prefix delete (it removes only `negative/` objects), the returned count, and the operator gate (a missing header, a wrong header, and a correct header; only the correct header deletes). Add a case where `R2ResetToken` is configured with fewer than 32 bytes and the reset returns 503 without deleting.
- [ ] Run `dotnet build --verbosity quiet`, then `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Api.Tests`.

**Verify, live.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked. Ten lanes on `OpenCode-Go/DeepSeek-V4.1-Flash` at the PR head, per the boot recipe.

- [ ] Lane 1. Regression lane against trunk. Load `/videos` at trunk and at head and compare the grid. Save `pr5-lane1-grid-parity.png`. Pass when the same items render.
- [ ] Lane 2. The page renders the button. Save `pr5-lane2-button.png`. Pass when the button is present with its label.
- [ ] Lane 3. The reset reports a count. Save `pr5-lane3-reset-count.png`. Pass when the count matches the memory store's tombstone count before the press.
- [ ] Lane 4. The tombstones are gone. Save `pr5-lane4-prefix-empty.png`. Pass when the memory store's `negative/` prefix lists no object.
- [ ] Lane 5. The covers survive. Save `pr5-lane5-covers-intact.png`. Pass when the memory store's `covers/` count is unchanged.
- [ ] Lane 6. A retry follows in the test. Save `pr5-lane6-retry.png`. Pass when the fake client log shows a retry for a previously tombstoned item. The test does not call the live Raindrop list.
- [ ] Lane 7. A repeat failure is tombstoned again. Save `pr5-lane7-retombstone.png`. Pass when the memory store gains one new tombstone for that item.
- [ ] Lane 8. The lever has two gates. Save `pr5-lane8-auth.png`. Pass when a call through the SWA path without the operator header returns 401 and deletes nothing, and a call with the header returns the count.
- [ ] Lane 9. The other debug pages still work. Save `pr5-lane9-debug-pages.png`. Pass when `/debug`, `/debug/localstorage`, and `/debug/resetcache` render.
- [ ] Lane 10. The deployed check after the operator lands the unit. Save `pr5-lane10-deployed.png`. Pass when the deployed page shows the button, prints no secret, and a reset without the operator token deletes nothing.

**Verify, perf.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] Metric. Wall time of the reset call at head, and the number of objects it deletes.
- [ ] Probe. Time the reset in the test with the memory store seeded to 0, 1, and 30 tombstones. Do not call a host that could hold an R2 key.
- [ ] Baseline. Record the head time with 0 tombstone objects first.
- [ ] Rule. The reset must answer inside 10 seconds with 30 tombstone objects present.

**Review gate.** The operator reviews before merge.

- [ ] Copy the lane 3, lane 5, and lane 6 screenshots into the review folder as `pr5-review-count.png`, `pr5-review-covers-intact.png`, and `pr5-review-retry.png`.
- [ ] Record a 30 to 60 second video of the press and the following retry. Save it as `pr5-review.mp4`.
- [ ] Post the screenshots and the video in chat. Stop at merge-ready. Wait for the operator's click.

**Merge.**

- [ ] Root's clean verdict at the exact head SHA.
- [ ] Bugbot triage done.
- [ ] Rebased onto the current `master` at merge prep, patch id unchanged.
- [ ] Merged into `master` by the operator with a merge commit after the clean verdict.

## Serve the thumbnails from a custom domain (PR 6)

**Depends on.** PR 4's usage reading. Run PR 6 only when the operator has set `ThumbnailStore` to `R2` and that account's reading shows Class B reads above 30 percent of the free tier, or when the operator asks for the domain. CI never runs PR 6.

**Files.**

- [ ] Edit `docs/specs/2026-10-17-cover-thumbnail-rehosting-spec.md` with the DNS inventory and the cutover record.
- [ ] No source change. `R2PublicBaseUrl` already exists from PR 2; the operator changes its value in Azure app settings.

**Build.**

- [ ] Inventory every record in the Porkbun zone for `redmuffin.net`, including MX, TXT, and CAA records, and record the DNSSEC state. Write the list into the spec with each record's type, name, and target. Lower the TTLs one day before the switch.
- [ ] Create the Cloudflare zone for `redmuffin.net` and recreate every inventoried record, including the apex record that points at the Azure Static Web App through a DNS-only CNAME that uses Cloudflare's CNAME flattening. Keep the apex and `www` records DNS-only, so Cloudflare does not proxy the SWA hostname and break its certificate validation.
- [ ] Add `covers.redmuffin.net` as an R2 custom domain in the same Cloudflare account. Add a response header transform for `X-Content-Type-Options: nosniff`, enable hotlink protection, and add a Cache Rule for the host with Cache eligibility `Eligible for cache` and Edge TTL `Use cache-control header if present`. The object key has no extension, so without this rule Cloudflare's default cache does not cover it and every browser read reaches R2.
- [ ] Add a Cache Response Rule in the `http_response_cache_settings` phase that matches `http.response.code ne 200` and applies `set_cache_control` with a zero or `no-store` directive, so a missing key is not kept at the edge. Confirm the rule covers a `404` from the R2 custom domain.
- [ ] Confirm the site's own image requests pass hotlink protection. The site sends `https://redmuffin.net/` as the Referer under `strict-origin-when-cross-origin`, which includes the zone domain.
- [ ] Keep the `r2.dev` public URL enabled for at least four weeks after `R2PublicBaseUrl` changes, so a client holding the four-week list cache still resolves its images.
- [ ] Switch the nameservers at Porkbun, and keep the Porkbun records in place until the cutover verifies.
- [ ] Set `R2PublicBaseUrl` in Azure app settings to `https://covers.redmuffin.net`.
- [ ] Record the rollback in the spec. Restoring the Porkbun nameservers returns the zone to its prior state.

**You see.**

- [ ] `https://covers.redmuffin.net/<key>` serves the object with the immutable cache header.
- [ ] `https://redmuffin.net/videos` still serves the app after the nameserver switch.
- [ ] A second request for the same object is served from the Cloudflare edge, and the Class B count does not move.
- [ ] Every inventoried record resolves to the same target as before the switch.

**Verify, unit.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] The API tests still pass, because the base URL is a setting and not logic. Run `dotnet build --verbosity quiet`, then `dotnet run --project tests/redmuffin.Blazor.StaticWeb.Api.Tests`.

**Verify, live.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked. Ten lanes on `OpenCode-Go/DeepSeek-V4.1-Flash` at the PR head, per the boot recipe.

- [ ] Lane 1. Regression lane against trunk. Load `https://redmuffin.net/videos` and `/articles` before and after the switch. Save `pr6-lane1-site-parity.png`. Pass when both pages render the same items at both times.
- [ ] Lane 2. The apex still serves the app. Save `pr6-lane2-apex.png`. Pass when the home page renders, the response comes from the Azure Static Web App, and the apex record is DNS-only.
- [ ] Lane 3. Every record resolves. Save `pr6-lane3-records.png`. Pass when each inventoried record matches its recorded target.
- [ ] Lane 4. The covers domain serves. Save `pr6-lane4-covers.png`. Pass when a thumbnail loads from `covers.redmuffin.net`.
- [ ] Lane 5. The cache header is present. Save `pr6-lane5-cache-header.png`. Pass when the response carries the header `Cache-Control: public, max-age=31536000, immutable`.
- [ ] Lane 6. The edge caches. Save `pr6-lane6-edge-hit.png`. Pass when the second request reports an `cf-cache-status` value of `HIT`.
- [ ] Lane 7. The Class B count holds still. Save `pr6-lane7-classb.png`. Pass when the count does not move after ten repeated requests.
- [ ] Lane 8. A missing key is not kept. Save `pr6-lane8-missing.png`. Pass when a missing key returns 404 with a zero or `no-store` Cache-Control directive, a second request is not served from the edge cache, and the report names the Cache Response Rule that sets the directive.
- [ ] Lane 9. The old host still answers. Save `pr6-lane9-r2dev.png`. Pass when the `r2.dev` host still serves the same object, so a rollback needs no code change.
- [ ] Lane 10. A full first visit. Save `pr6-lane10-first-visit.png`. Pass when a fresh profile renders every thumbnail from `covers.redmuffin.net`.

**Verify, perf.** Tests alone are not sufficient verification. A PR is verified only when its unit, live, and perf boxes are all checked.

- [ ] Metric. Time to first thumbnail paint on `/videos` from a fresh profile, and the Class B count consumed by 100 repeated image requests.
- [ ] Probe. Five cold-profile loads against the `r2.dev` host and five against the custom domain, interleaved. Read the Class B count from the guard's own cached reading. Do not add a second Cloudflare client in CI.
- [ ] Baseline. Record the `r2.dev` median paint time and its Class B count for the same 100 requests first.
- [ ] Rule. The custom domain must cut the Class B count for 100 repeated requests to 10 or fewer, and its median time to first thumbnail paint must not exceed the `r2.dev` median.

**Review gate.** The operator reviews before merge.

- [ ] Copy the lane 2, lane 3, and lane 10 screenshots into the review folder as `pr6-review-apex.png`, `pr6-review-records.png`, and `pr6-review-first-visit.png`.
- [ ] Record a 30 to 60 second video of the apex and the covers loading after the switch. Save it as `pr6-review.mp4`.
- [ ] Post the screenshots and the video in chat. Stop at merge-ready. Wait for the operator's click.

**Merge.**

- [ ] Root's clean verdict at the exact head SHA.
- [ ] Bugbot triage done.
- [ ] Rebased onto the current `master` at merge prep, patch id unchanged.
- [ ] Merged into `master` by the operator with a merge commit after the clean verdict.

## Close the program

- [ ] Every box above is checked with its evidence.
- [ ] Reply to the operator with the report the execution playbook names.

## Appendix A. Prototype evidence

- [ ] PR 1's probe verdict, with the JSON body, the deployed SHA, and the date. Unproven until that box is checked. The probe is the prototype for the one open question, which is whether the Functions host can fetch an origin cover at all.
- [ ] The Cloudflare API answer `10000: Authentication error`, read on 2026-10-18 when this session asked for buckets, metrics, and subscriptions. The guard's token needs account-level read for analytics and subscriptions, and the current bucket-scoped token does not carry it.
- [ ] Live R2 consumption figures. Unproven, because the read above failed.
- [ ] The real size of the cover set. The spec's 20 MB is an input, not a measurement.
- [ ] Whether SWA managed-Function responses count against the SWA bandwidth quota. Unproven. Read it in the Azure portal before PR 4 sets its margin.

## Appendix B. Alternatives rejected

- [ ] A pass-through proxy that streams origin bytes on every request. It keeps the origin host in the path and cannot cache.
- [ ] A one-time ingest script, and a committed `wwwroot/` cover set. Both need a human step, and the spec requires zero human interaction.
- [ ] Azure Blob. There is no free tier on the existing pay-as-you-go subscription.
- [ ] A Cloudflare Worker as the fetch host for the normal path. A Worker adds a second deployment for a fetch the Function already performs. The PR 1 verdict was 200, so PR 2 adds no Worker.
- [ ] Storage in Workers KV. Its free read ceiling is lower than the R2 one, and it is not a blob store.
- [ ] A hand-written SigV4 signer instead of `AWSSDK.S3`. It is more code and more risk than the SDK for the same three operations.
- [ ] WebP conversion. Deferred. Version 1 stores the original bytes, and the trigger for revisiting is a storage figure above 5 GB.

## Appendix C. Risks

- [ ] The tag write needs a write-scoped Raindrop token. A failed tag write leaves the item untagged, so the exists check still serves it. Watch in PR 2.
- [ ] Cloudflare caches a 404 response by default, and deleting an object does not purge the cache. A cover that fails once and succeeds later could keep serving a cached 404 from the edge. PR 6 adds a Cache Response Rule in the response phase that matches `http.response.code ne 200` and sets a zero or `no-store` Cache-Control directive, and lane 8 verifies the returned headers. The rule needs the Free plan's Cache Response Rules, which allow ten rules.
- [ ] The extensionless key is not in Cloudflare's default cached file types. Without a Cache Rule that makes `covers.redmuffin.net` eligible for cache, every browser read reaches R2 and spends a Class B operation. PR 6 adds the rule and lane 6 measures `cf-cache-status`.
- [ ] The nameserver move carries the live apex. PR 6 inventories every record first and keeps the Porkbun zone as the rollback.
- [ ] The enrichment runs inside the 45-second SWA request limit. PR 2 bounds the pass, and its lane 8 gates the bound.
- [ ] The R2 free tier bills a partial unit as a full one. PR 4 keeps the guard strictly under the limit, with a 30 percent margin.
- [ ] Cloudflare has no hard spending cap for R2. Budget alerts notify; Spend Management hard limits cover Workers and Durable Objects only. The 70 percent guard protects the app's own path. A leaked token or a direct caller is outside the guard. The operator chooses posture A, B, or C in the spec before PR 4 lands.
- [ ] A fallback literal in `Settings` would ship a test key to Azure and hide a missing app setting. The Api project copies `local.settings.json` to output but never to publish. Review both on every PR that touches settings.
- [ ] The `r2.dev` host is rate-limited and marked non-production. It carries the first five units, and PR 6 replaces it when the measurement calls for it. Keep it enabled for at least four weeks after the base URL changes, because a client holding the four-week list cache still points at the old host.
- [ ] Hotlink protection denies a request whose Referer lacks the zone domain. The site sends `https://redmuffin.net/`, so its own images pass. PR 6 lane 4 and lane 10 catch a block.
- [ ] The S3 client retries a failed upload by default, so one logical upload can spend several Class A operations and outlive the pass. PR 2 caps the client at one retry and a timeout below the fetch budget, and PR 4 includes the retry in the guard's worst-case projection.
- [ ] The API runs on the SWA-managed Functions backend, which the Free plan includes, so a public caller cannot create a separate per-execution Functions bill. A caller can still force the eight-second pass on a cold list and consume the plan's API capacity. Set an Azure budget alert and keep the pass cap. Watch in PR 4.
- [ ] The test project copies `local.settings.json` to its output. Tests never log configuration, and CI uploads no test output, so a test value cannot leave the machine through a log or an artifact.
- [ ] `Program.cs` registers `Settings` as a singleton while the list Functions inject `IOptions<Settings>`. Both read the same variables today. PR 2 removes the second path.
- [ ] The environment variable `RainDropClientID` differs in case from the configured `RainDropClientId`. Windows hides the mismatch; Linux does not. PR 2 aligns the names.
- [ ] A missing storage value under `ThumbnailStore=R2` would silently select the memory store. PR 2 logs the misconfiguration and reports it on the status page.
- [ ] The debug page snapshot is per instance. A recycled instance shows an empty snapshot, so the page labels the observation time.
- [ ] The stored cover set grows when a cover URL changes, because the old object stays. At 10 GB-month and about 30 covers, the headroom is large. Revisit above 5 GB.
- [ ] Public objects can be hotlinked. Hotlink protection on `covers.redmuffin.net` limits it; `r2.dev` offers no such control.

## Appendix D. Links and reading list

- [ ] `docs/specs/2026-10-17-cover-thumbnail-rehosting-spec.md` holds the decided design and the requirement history.
- [ ] `https://developers.cloudflare.com/billing/manage/budget-alerts/` and `https://developers.cloudflare.com/billing/manage/spend-management/` record that R2 has no hard spending cap and that Spend Management limits cover Workers and Durable Objects only.
- [ ] `https://developers.cloudflare.com/r2/pricing/` records the free tier, and `https://developers.cloudflare.com/r2/api/tokens/` records bucket-scoped Object Read & Write tokens.
- [ ] `https://developers.cloudflare.com/r2/platform/metrics-analytics/` records that R2 metrics are GraphQL only, with a 31-day maximum range.
- [ ] `https://developers.cloudflare.com/cache/interaction-cloudflare-products/r2/` records that only a custom domain supports caching, that `r2.dev` does not, and that an extensionless key needs a Cache Rule.
- [ ] `https://developers.cloudflare.com/cache/how-to/cache-response-rules/` records the response-phase Cache Response Rule, its Free-plan availability, and its actions. `https://developers.cloudflare.com/cache/how-to/cache-rules/settings/` records the directive that stops a non-200 response from being kept.
- [ ] `https://developers.cloudflare.com/waf/tools/scrape-shield/hotlink-protection/` records that hotlink protection denies a request whose Referer lacks the zone domain.
- [ ] `https://learn.microsoft.com/en-us/azure/static-web-apps/plans` records that the Free plan's API is Managed, so the Functions backend carries no separate per-execution bill.
- [ ] `https://developer.raindrop.io/v1/raindrops/multiple` records that the bulk update appends tags and clears them only on an empty array.
- [ ] `https://developers.cloudflare.com/billing/understand/billing-permissions/` records that the subscriptions endpoint needs Billing Read.
- [ ] `docs/solutions/architecture-patterns/url-unfurling-image-proxy-platform-pattern.md` holds the platform rule and the 2026-10-09 evidence.
- [ ] `.agents/skills/redmuffin/rm-dev-environment/SKILL.md` and `.agents/skills/redmuffin/rm-agent-browser-companion/SKILL.md` hold the local host rules and the browser commands.
- [ ] `.agents/skills/redmuffin/rm-coding-build-repo-config-companion/SKILL.md` holds the build and test commands.
- [ ] PR 2 gets the vendor `how` and `interrogate` skills before its design freezes, because the resolution state machine and the guard both cross a function boundary.
