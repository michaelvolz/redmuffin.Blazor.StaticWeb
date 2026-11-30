---
date: 2026-10-17
version: 2.3.6
last_updated: 2026-11-30
purpose: >
  Governs the re-hosting of third-party Raindrop cover thumbnails in
  Cloudflare R2, with the full requirement history in order, the decided
  design, the secret and store rules, and the open verification items.
scope:
  - Cover storage home, fetch policy, negative-result policy, and serving path for Raindrop covers
  - Where thumbnail keys live, which store local runs and CI use, and how a test account stays off the production free tier
exclude:
  - Publish-side og:image unfurling
  - Raindrop item caching and persistence
tags:
  - r2
  - cloudflare
  - thumbnails
  - azure-functions
  - caching
canonical_for:
  - cover-thumbnail-rehosting
---

# Cover thumbnail re-hosting in Cloudflare R2

**Paused 2026-11-30.** The operator paused this task and every open decision
in this spec. No thumbnail work starts until the operator resumes the task.

This spec governs how Raindrop cover images are fetched once, stored in
Cloudflare R2, and served as immutable cached URLs. It records every
requirement change from the 2026-10-17 and 2026-10-18 sessions in message
order, so no future session needs the chat history.

The operator wants every visitor to see those thumbnails. A visitor who
returns many times still sees the same picture. The site stays on free
tiers.

The API stops new R2 work before a free-tier limit. The next billing
cycle finishes a skipped cover with no repair step.

## Design Constraints

- **Viewpoint**: agent sessions that resume after compaction, and
  maintainers of the image pipeline.
- **What belongs**: the requirement history in order, the decided design
  with dates, the secret and store rules, the work order, verified
  pricing and evidence, and open verification items.
- **What does NOT belong**: publish-side unfurling design, Raindrop item
  cache mechanics, and chat narration or process recaps.

## Requirement history, in order

1. **Proxy or cache the thumbnails so users stop seeing authorization
   errors.** X covers on `/videos` refuse visitors with `403` while the
   page's own fetches succeed. Cost constraint: the site runs on the Azure
   Static Web Apps free tier; no added recurring cost. Traffic is
   demo-scale.
2. **Find a free tier for saving thumbnails and blobs.** Resolved to
   Cloudflare R2 Standard; Azure Blob Storage was ruled out (facts below).
3. **Analyze the Cloudflare solution and prepare it.** Added requirements:
   images reached from the origin as rarely as possible, cached at the
   Cloudflare edge, and served with optimal caching. The R2 subscription
   was accepted with a card on file; the bucket, the `r2.dev` public URL,
   and a bucket-scoped account API token exist; the keys are stored
   outside the repo and never enter it.
4. **Full automation replaced the ingest-script design.** New requirements:
   Raindrop links are added dynamically, so covers must appear as soon as
   possible with zero human interaction, forever. A one-time ingest script
   was rejected as a wasted second code path. The origin hosts and
   Cloudflare must never be hammered.
5. **The per-request Function extension was judged and adopted.** The
   existing `RaindropListVideos` / `RaindropListArticles` Functions now
   own the whole flow, so the script, the JSON mapping file, and the
   resolver wiring from the earlier design were all dropped.
6. **The negative-result policy was hardened.** A fixed 24-hour retry
   still hammers a refusing host, so a spaced retry curve that ends in a
   permanent tombstone replaced it (see next section).
7. **A manual retry lever was added.** A helper on the support page
   removes all tombstones at once, so the maintainer can re-trigger
   fetching after a month or so. Removal needs no other effect: with the
   tombstones gone, the next user request retries each cover through the
   normal curve from attempt one.
8. **The helper delegates to a new API Function.** The page sends one
   HTTP call to a new endpoint in the Api project, and the endpoint
   performs the R2 deletion. The page itself holds no R2 access.
9. **Request-time R2 access was eliminated.** The user required that a
   page load never consults R2 to check whether covers exist already.
   The marker moved into Raindrop itself: a processed item carries an
   additive tag, and untagged items are the only ones that touch R2 at
   request time. Original Raindrop values are never modified — the
   marker is an addition only — and the custom response DTO carries the
   cached URL as its own field, with the original `Cover` intact.
10. **The free-tier ceiling became a code requirement (2026-10-18).** The
    API must read its own consumption for the billing cycle and refuse new
    work before it can pass a free-tier limit, instead of leaving that
    judgement to the dashboard.
11. **The next cycle must repair the skipped work by itself
    (2026-10-18).** A refusal must leave no mark on the item, so the item
    stays untagged and the next cycle processes it with no repair step.
    The same rule covers the client cache, which must not hold a degraded
    list for its full lifetime.
12. **Keys stay out of tracked files, CI, and chat (2026-10-18,
    refined 2026-11-29).** The operator required the current settings
    pattern. `Settings` reads environment variables only and holds no
    fallback value. Azure Function application settings supply those
    variables in the deployed environment. Gitignored
    `local.settings.json` supplies local and test values on a developer
    machine. Test keys for a test R2 may live in that file. The
    harness, the tracked source, the tests, CI, and chat hold no
    production key and no test key. The deployed package contains no
    `local.settings.json`, so no test value ships to Azure. Nobody
    pastes a key into chat. The default store is in-memory. A missing
    R2 setting selects that store, and the list still returns.
13. **A real R2 proof must not spend the production free tier
    (2026-10-18, refined 2026-11-29).** The operator may create a test
    R2 in a second Cloudflare account, with that account's own keys. A
    second bucket in the production account shares that account's free
    tier, so the second bucket does not isolate cost. The test account
    is a long-lived fixture with the same role `RainDropTestToken`
    plays for the Raindrop API, so a proof can run at any time for the
    feature's lifetime. One dedicated integration test is the only code
    that reads the test R2 values directly. It puts one fixture object
    under a fixed test key, reads it back, and deletes it, so a run
    costs a few operations on that account's own free tier and the
    storage never grows. Wrangler's local R2 simulation can prove the
    store client against an S3-compatible local endpoint with no
    account and no real credential. It cannot prove the real Cloudflare
    endpoint or a public URL, which stays the test account's job. The
    app's consumption guard does not see the
    proof test's calls, so the test account carries its own budget
    alert. The test storage token carries Object Read & Write on that
    one bucket and no account permission.
14. **Each environment supplies its own values, and no test value is
    compiled in (2026-11-29).** The operator confirmed the existing
    Raindrop pattern and will use it for R2. Test values live in
    gitignored `local.settings.json` on a developer machine. Production
    values live in Azure Function application settings. The deployed
    package contains no `local.settings.json`, because the Api project
    sets `CopyToPublishDirectory` to `Never` for that file. The
    deployed app reads the Azure values directly, so no file is
    overwritten. A fallback literal in `Settings` would ship a test key
    to production and would hide a missing Azure setting, so `Settings`
    holds no literal and no default. Each R2 setting name must match
    the exact spelling that `Settings` reads, because
    environment-variable lookup is case-sensitive on Linux.
15. **The fetch path and the reset lever carry a security baseline
    (2026-11-29).** The Function fetches a third-party URL, so it
    validates the URL before every request and after every redirect.
    The reset endpoint deletes objects, so it requires a second
    operator secret. The controls are in "Security baseline" below.

## Decided design

- **Storage.** Bucket `redmuffin-blazor-thumbnails`. Object key:
  `covers/<sha256-of-cover-url>` with no extension — deterministic, so
  no mapping state exists, and a tagged item can build the key with no
  R2 lookup. The validated image type is stored as the object's
  `Content-Type` metadata. Uploaded with
  `Cache-Control: public, max-age=31536000, immutable`. Positive and
  negative results never change the key, so browser caches hold forever.
  (Corrected 2026-11-29. The earlier `.<ext>` form could not be built
  for a tagged item, because neither the tag nor the source URL carries
  the extension.)
- **Fetch policy.** These steps run only when `ThumbnailStore` is `R2`
  and the storage set is present. `Memory` returns the original `Cover`
  and skips these steps. The hash comes from the cover URL, so a stored
  object keeps one URL. The list response carries each item's tags, and
  Raindrop holds the processing state.
  - A tagged item (`thumbnail-cached`) needs no state lookups at all. The
    Function computes the hash from the unchanged original cover,
    builds `covers/<hash>`, and fills the DTO's additive
    `CachedThumbUrl` field; the item's `Cover` passes through
    untouched in both Raindrop and the response. Zero R2 access, zero
    origin access, on every instance including fresh, recycled, and
    scaled-out ones.
  - An untagged item gets one targeted marker check for its own hash
    only, never a bucket scan: an active tombstone answers the
    placeholder URL; a due tombstone retries through the curve; without
    a tombstone an exists-check answers hit or fetch. A miss triggers
    one origin fetch, bounded parallel (4–6 concurrent) under a
    per-hash in-process lock, then store and serve the R2 URL.
  - On success the upload lands first, then the tag write. A failed
    tag write leaves the item untagged, and the next request self-heals
    by finding the object and retagging — ordering never produces a
    lying tag. The tag is written on success only, so the tombstone
    prefix stays the one failure ledger and the reset endpoint needs no
    Raindrop write.
  - A brand-new cover is therefore fetched once per unique cover, ever.
  - Accepted limitation: changing an item's cover URL after tagging
    leaves a lying tag whose hash has no object, so the frontend's
    existing failed-image path renders the placeholder and the
    maintainer removes the tag manually in Raindrop.
    Automatic detection would require the per-request existence checks
    this policy exists to avoid.
- **Stateless reality.** Azure Functions are stateless: instances
  recycle and scale out without warning. With the Raindrop-tag marker,
  the processing state travels with the items themselves, so no
  rehydration step exists and no request depends on memory. R2 keeps
  only the bytes and the tombstone markers with the retry clocks.
- **Negative policy with a stop condition.** Verdict-class failures
  (`403`, `404`, non-image content, a body over the 5 MB cap, a
  declared type outside the accepted set, a magic-byte mismatch, and a
  URL the fetch policy rejects) retry once after one day, then write
  a tombstone. Transient-class failures (timeouts, `5xx`) retry after
  1 h, 6 h, 1 d, and 3 d, then write a tombstone. A tombstone is a
  permanent marker: the origin receives zero requests for that cover
  afterwards, and the item serves the Image Placeholder. Worst-case
  origin traffic for a permanently refusing cover is four requests in
  roughly 31 hours, then silence. Deleting the tombstone in the
  dashboard re-opens the key from attempt one. Tombstones live under
  their own key prefix (for example `negative/<hash>.json`), so the
  full set is listable and deletable. A tombstone holds the failure
  class, the attempt count, and the next attempt time. It holds no
  response body, no header, and no credential.
- **Tombstone reset endpoint.** A new Function HTTP endpoint deletes
  every object under the tombstone prefix and reports the deleted
  count. Tombstoned items were never tagged, so no Raindrop cleanup
  happens. A button on a Debug-family sub-page calls the endpoint;
  the page holds no R2 access and needs no further interaction — the
  next user request retries the covers through the normal curve from
  attempt one.
- **Consumption guard, per billing cycle (2026-10-18).** Every path that
  would spend R2 operations or storage asks a guard first. The guard reads
  the account's subscription window once
  (`GET /accounts/{account_id}/subscriptions`, cached six hours) and the
  current consumption through the Cloudflare GraphQL API
  (`r2OperationsAdaptiveGroups` and `r2StorageAdaptiveGroups`, cached five
  minutes, window clamped to the cycle's 31-day maximum). R2 publishes no
  REST metrics endpoint (corrected 2026-11-29). The analytics token carries
  Account Analytics Read and Billing Read, because the subscriptions
  endpoint is a billing endpoint. The guard refuses new work once
  projected use would pass 70 percent of a free-tier limit, where
  projected use adds the worst-case cost of the work about to run to the
  last reading, including the store client's one-retry budget. Every
  store call carries the pass's cancellation token and a timeout below
  the five-second fetch budget, so a hung upload cannot pass the pass
  budget. A refusal fails closed and logs one loud line. A denied
  item writes no object, no tombstone, and no tag, so the item stays
  untagged and the next billing cycle processes the item with no repair
  step. Tagged items never call the guard, so a denial or a Cloudflare
  outage can only stop new work; it can never break a cover that already
  serves.
- **Client cache and the pending count (2026-10-18).** The load use case
  derives the count from the fetched items, `CachedThumbUrl is null`, so
  the HTTP list body stays the bare array and no transport field is added
  (clarified 2026-11-29). A tombstoned item counts as pending, which keeps
  the shorter lifetime while a permanent failure exists. The client cache
  entry lives ten minutes while the count is above zero, and four weeks
  once the count reaches zero. Because the item shape gains
  `CachedThumbUrl`, the stored entry compares
  `RaindropCacheMetadata.Version` on read and discards any entry written
  by an older version (bumped to `2.0`).
- **Secrets and the two stores (2026-10-18, refined 2026-11-29).**
  `Settings` reads environment variables only. The names are
  `ThumbnailStore`, `R2AccountId`, `R2AccessKeyId`,
  `R2SecretAccessKey`, `R2Bucket`, `R2PublicBaseUrl`,
  `R2AnalyticsToken`, and `R2ResetToken`. Each name matches the exact
  spelling that `Settings` reads. `Settings` holds no fallback literal
  and no default value.
  - `ThumbnailStore` is `Memory` or `R2`. An absent value selects
    `Memory`. Any other non-empty value selects `Memory` and logs one
    misconfiguration line, so a typo cannot pass as a deliberate choice.
  - `Memory` keeps bytes in the process. `Memory` never opens a
    connection to Cloudflare. `Memory` never writes a Raindrop tag.
    Local runs, tests, and CI use `Memory`.
  - The list Functions wire the enricher only when `ThumbnailStore` is
    `R2` and the storage set is present, which is `R2AccountId`,
    `R2AccessKeyId`, `R2SecretAccessKey`, `R2Bucket`, and
    `R2PublicBaseUrl`. Otherwise the list returns the original `Cover`
    and calls no R2. The guard needs `R2AnalyticsToken` from PR 4, and
    the reset needs `R2ResetToken` from PR 5; neither gates the enricher.
    A missing storage value under `R2` logs one loud misconfiguration
    line and is reported by the status Function, so the site stays up
    and the fault stays visible. A missing thumbnail setting does not
    throw at startup. `RainDropTestToken` stays required. Thumbnail
    settings do not.
  - Unit tests construct the memory store and a fake Raindrop client and
    ignore R2 values, even when a developer machine has
    `local.settings.json`. One dedicated integration test is the
    exception that reads the test R2 values and exercises the real
    store path. The API tests already load that file when it exists, so
    the ignore rule is mandatory. The test project copies
    `local.settings.json` to its output, so tests never log
    configuration values and CI uploads no test output folder.
  - CI defines no production R2 value and no `ThumbnailStore` setting,
    so the deploy workflow, the health check, and every unit test use
    the memory store. CI passes the test R2 values from GitHub secrets,
    the same pattern as the three Raindrop secrets, and only the
    dedicated proof test consumes them. A pull-request run can spend
    only the test account's own free tier. A fork pull-request run
    receives no secrets, and the proof test reports a visible skip.
  - Production values live only in Azure Function application settings,
    the same place as `RainDropTestToken`. The operator sets
    `ThumbnailStore` to `R2` there when the feature should go live.
    Until that setting exists, production keeps today's behavior.
  - Test values for the test R2 live in gitignored
    `local.settings.json` locally and in GitHub secrets for CI, the
    same lifecycle as `RainDropTestToken`. They never enter the tracked
    source, the tracked template, a test fixture, a log, or chat. The
    deployed package contains no `local.settings.json`, so a test value
    cannot ship to Azure.
  - The Api project sets `CopyToPublishDirectory` to `Never` for
    `local.settings.json`. A change to that setting is a security
    regression and fails review.
  - Logs and the status Function may say that a setting is present or
    missing. Logs and the status Function never print a value.
  - The frontend never receives a key. The frontend receives
    `CachedThumbUrl` only. On `localhost:5233` the host selects
    Synthetic data and does not call the API.
  - `Memory` is not a production serving mode. Azure receives
    `ThumbnailStore=R2` or no thumbnail settings at all.
- **Test R2 safety (2026-11-29).** The test account exists to prove the
  code for the feature's lifetime, the same role `RainDropTestToken`
  plays for the Raindrop API. The controls are:
  - Use a separate Cloudflare account with a unique email address, a
    strong unique password, and 2FA. Do not reuse the production
    account's email or password.
  - Create one test bucket. Do not add a second production bucket.
  - Create one R2 API token scoped to that account and that bucket, with
    Object Read & Write only. Do not grant account-level permissions,
    bucket listing across the account, or R2 admin.
  - If the guard proof needs analytics, create a second account-scoped
    token with Account Analytics Read and Billing Read. The
    subscriptions endpoint needs Billing Read. Keep it out of the app's
    normal test run, and delete it after the proof. The storage token
    never reads account data.
  - Rotate the storage token on a calendar cadence, quarterly. Account
    API tokens stay valid until they are revoked or reach a configured
    lifetime, so an expiry that matches the cadence works too. A failed
    CI proof run is the visible signal that a rotation is due.
  - Put the test values in gitignored `local.settings.json` locally and
    in GitHub secrets for CI, the same lifecycle as
    `RainDropTestToken`. Never paste or log them, and never put a
    production value in their place.
  - Set a budget alert on the test account. A budget alert notifies. It
    does not stop spend. Use a low-limit card if the account requires
    one.
  - Keep the account, the bucket, and the token for the feature's
    lifetime, the same lifecycle as the Raindrop test token. The proof
    test writes under one fixed test key and deletes its fixture object
    on every run, so the bucket's storage never grows.
  - Blast radius: a leaked test token can read and write objects in the
    test bucket and can consume that account's free allowance. It
    cannot reach the production account or the production bucket.
    GitHub withholds secrets from fork pull-request runs, and the
    workflow never uses `pull_request_target`. The operator revokes the
    token in the Cloudflare dashboard. The app's 70 percent guard does
    not protect against a direct caller that holds the token, so the
    token scope and the separate account carry that job.
- **Security baseline (2026-11-29).** The Function fetches a URL that
  Raindrop supplies, and the reset endpoint deletes objects. Both paths
  carry explicit controls, and each control has a unit test.
  - The fetch accepts HTTPS only, on port 443, with no user info and no
    fragment. It rejects an IP-literal host.
  - It resolves the host and rejects loopback, private, link-local,
    carrier-grade NAT, multicast, unspecified, and cloud-metadata
    addresses, including `169.254.169.254` and Azure's `168.63.129.16`.
    It resolves the host once, validates the address in
    `SocketsHttpHandler.ConnectCallback`, and connects to that validated
    address, with `AllowAutoRedirect` off and `UseProxy` off, so a second
    DNS answer or a proxy cannot change the target after validation. It
    resolves over IPv4 only and rejects IPv4-mapped IPv6 and decimal,
    octal, or hexadecimal IPv4 literals.
  - It follows at most three redirects by hand, revalidates the host and
    the resolved address on every hop, and refuses an HTTP downgrade.
  - It caps the body at 5 MB through a bounded stream and the whole
    fetch at five seconds inside the eight-second pass budget. It sends
    `Accept-Encoding: identity` and turns automatic decompression off,
    so a compressed body cannot expand past
    the cap. It accepts only `image/png`, `image/jpeg`, `image/webp`,
    `image/gif`, or `image/avif`, and it checks the magic bytes against
    the declared type. It rejects SVG, HTML, and every other type
    regardless of the file extension. It stores the validated type as the
    object's `Content-Type`.
  - It sends no cookies, no authorization header, and no Raindrop token
    to the origin. It uses a fixed user agent. It keeps the platform's
    certificate validation and installs no permissive validation
    callback.
  - The frontend never supplies the cover URL to the fetch path. The
    URL comes from the Raindrop list response, and the Function
    revalidates it.
  - The storage token is bucket-scoped Object Read & Write. The
    analytics token is account-scoped with Account Analytics Read and
    Billing Read. The reset token is at least 32 random bytes, compared
    in constant time; when it is absent or shorter than 32 bytes, the
    reset returns 503 and deletes nothing.
  - The reset Function still carries `AuthorizationLevel.Function`, so
    the SWA proxy injects the host key. It also requires the operator
    token in an `X-Operator-Token` header. A missing or wrong token
    returns 401 and deletes nothing. The Debug page asks the operator
    for the token at press time and holds it only in component memory.
  - Every Debug route carries `X-Robots-Tag: noindex, nofollow` in
    `staticwebapp.config.json`, so the new page and the existing debug
    pages stay out of search indexes.
  - A denial writes no object, no tombstone, and no tag, and logs the
    reason once.
- **Serving path.** The `r2.dev` public URL serves today. The end state
  is a custom domain `covers.redmuffin.net` after the DNS move: registrar
  stays Porkbun, DNS hosting moves to Cloudflare, every existing record
  is copied before the nameserver switch, and the apex keeps pointing at
  the Azure SWA through a DNS-only CNAME that uses Cloudflare's CNAME
  flattening. The apex and `www` records stay DNS-only, so Cloudflare
  does not proxy the SWA hostname and break its certificate validation.
  MX, TXT, and CAA records are inventoried with the rest, the DNSSEC
  state is recorded, and TTLs drop one day before the switch. On the
  custom domain, a response header transform
  adds `X-Content-Type-Options: nosniff`, a Cache Rule makes the
  extensionless 200 responses eligible for the edge cache and respects the
  object's `Cache-Control`, and hotlink protection is enabled. The site's
  own image requests carry `https://redmuffin.net/` as their Referer
  under the existing `strict-origin-when-cross-origin` policy, which
  includes the zone domain, so hotlink protection allows them; PR 6 lane
  4 and lane 10 catch a block. A Cache Response Rule matches
  `http.response.code ne 200` and sets a zero or `no-store` Cache-Control
  directive, so a missing key is not kept at the edge. Cache Response
  Rules run after the origin response and are available on the Free plan
  with ten rules (verified 2026-11-29). The bucket needs no CORS rule,
  because the frontend loads the images with `<img>`. Without the 200
  rule, the key has no file extension, Cloudflare's default cache does
  not cover it, and every browser read reaches R2 (verified 2026-11-29).
  Keep the `r2.dev` public URL enabled for at least four weeks after
  `R2PublicBaseUrl` changes, so a client holding the four-week list cache
  still resolves its images.
- **Rejected alternatives, with reasons.** A one-time ingest script
  (separate path, useless after the first run). A committed `wwwroot/`
  cover set (needs a human step per new cover). Azure Blob (no free
  tier on the existing subscription). A pass-through proxy that streams
  origin bytes (concentrates traffic, spends Function bandwidth). A
  Cloudflare Grok plugin (setup convenience only; the runtime path never
  calls Cloudflare tooling). Writing resolution state back into
  Raindrop items was rejected in its full form (overwriting `cover`
  with the cached URL destroys the original address the hash derives
  from, mutates the user's bookmarks display, and couples a future
  `r2.dev`-to-custom-domain migration to a Raindrop rewrite). Under the
  zero-request-time-R2 requirement it was adopted in additive-only tag
  form (clarified 2026-10-17: original Raindrop values are never
  touched — the marker is an addition only): the `thumbnail-cached` tag
  marks processed items while `cover` keeps the original URL on both
  the Raindrop item and the response DTO, so the hash stays derivable
  and retries stay possible. The response DTO gains its own
  `CachedThumbUrl` field and passes `Cover` through unchanged.
  Tombstones stay in R2, so tagged and untagged items share one failure
  ledger and the reset endpoint needs no Raindrop access. The marker
  holds a boolean, and the hash itself is stored nowhere: deriving it
  from the preserved `cover` per request is pure CPU and cannot drift.
  Storing the hash was examined and rejected on field-semantics: a hash
  is data, and Raindrop has no custom data field — the only writable
  data slot is `note`, whose machine line user note edits would clobber
  and whose re-appending would fight the user. A boolean state is a
  label, which fits the tag field exactly. (`PUT /raindrops/{collection}`
  even appends tags atomically in bulk, and the existing `RaindropItem`
  DTO already maps `tags` out of the list responses the pipeline
  consumes.)

## Work order

The plan executes this order. Local steps and CI use the memory store.

1. Keep the fetch verdict recorded. The Functions host can fetch an X cover.
2. Add the memory store, the key, the enricher, and the tests. No network call leaves the test process.
3. Show `CachedThumbUrl` in the SPA. Bump the client cache version so a repeat visit paints the cached picture.
4. Add the consumption guard. A refusal writes no object, no tombstone, and no tag.
5. Add the tombstone reset on a Debug page. The page holds no R2 access.
6. Move DNS and the custom domain only after the guard shows Class B pressure, or when the operator asks. When the operator sets `ThumbnailStore` to `R2`, either finish the custom domain and its Cache Rule in the same change or accept that browser reads on `r2.dev` spend Class B until PR 6 runs.
7. Create the test R2 account when the real store path needs a standing proof, and keep it for the feature's lifetime. The dedicated proof test puts one fixture object under a fixed test key, reads it back, and deletes it on every run. The account, the bucket, and the token stay, the same lifecycle as the Raindrop test token.

## Verified facts, 2026-10-17

- R2 free tier: 10 GB storage, 1M Class A writes, 10M Class B reads per
  month, zero egress fees, no time limit. A payment method on file is
  required to enable R2. Projected use: about 30 covers at 20 MB
  unconverted — orders of magnitude inside the free tier.
- Azure Blob Storage: no free tier on an existing pay-as-you-go
  subscription; free grants cover only brand-new free accounts.
- Origin-refusal evidence, 2026-10-09 production: one
  `jf.x.com/images/media-preview/<tweetId>` URL returned `200` (661 KB
  PNG) to a non-browser fetch and `403` to a visitor's `<img>` request
  minutes apart. The refusal travels with the request context.
- Upload tooling: `bunx wrangler r2 object put` supports `--cache-control`
  and works with an R2 API token; bun 1.4.3 is installed.
- The S3 endpoint shape is
  `https://<account-id>.r2.cloudflarestorage.com` (verified 2026-10-17).
  The test account's access keys live in gitignored
  `local.settings.json` and in GitHub secrets, and are never committed
  (refined 2026-11-29). Daily local work and every unit test use the
  memory store. The test keys apply only to the dedicated proof test.

## Verified facts, 2026-10-18

- The R2 billing cycle follows the account's first purchase date, and not
  the calendar month. `GET /accounts/{account_id}/subscriptions` returns
  `current_period_start` and `current_period_end`, so the guard can name
  the exact window it protects.
- The Functions host reaches X covers. The probe answered `reached: true`
  with status `200`, content type `image/png`, and 661727 bytes read in
  full, against the deployed build `de4e682a`. The payload sits in open
  verification item 1, which this evidence closes.
- Usage bills in rounded-up units, so a guard must stay strictly under a
  limit. The 70 percent headroom covers the rounding.
- An R2 custom domain requires the hostname to be a zone in the same
  Cloudflare account. A CNAME or partial setup on a zone hosted elsewhere
  is Business or Enterprise only, so the custom-domain step must move DNS
  hosting to Cloudflare first.
- The SWA managed-Functions proxy caps one API request at 45 seconds. The
  enricher budget of 8 seconds sits far inside that bound.
- The consumption read failed on 2026-10-18 with `10000: Authentication
error` against the bucket-scoped token. The read needs an account-scoped
  token with Account Analytics Read and Billing Read (open verification
  item 5).
- Projected use stays far inside every free-tier limit: about 30 covers at
  20 MB each against 10 GB-month of storage, one Class A write per new
  cover against 1M, and list-time Class B reads only for untagged items.
  On `r2.dev`, every browser image request is a Class B read until that
  browser has the object cached, so browser reads are the Class B driver.
  On `covers.redmuffin.net`, the cache rule makes a 200 response
  edge-cacheable, so a repeat read is an edge hit and R2 sees one read per
  object per edge location (verified 2026-11-29).
- `Settings` reads `RainDropClientID`, `RainDropClientSecret`, and
  `RainDropTestToken` from environment variables only.
- `src/redmuffin.Blazor.StaticWeb.Api/.gitignore` ignores
  `local.settings.json`.
- The frontend selects Synthetic data when the base address contains
  `localhost:5233`. `localhost:4280` and production use the real HTTP
  implementation.
- The R2 free tier is per Cloudflare account. A second bucket in the
  same account shares the 10 GB-month, the 1M Class A writes, and the
  10M Class B reads.

## Verified facts, 2026-11-29

- `Settings.cs` reads `RainDropClientID`, `RainDropClientSecret`, and
  `RainDropTestToken` from environment variables only. It holds no
  fallback literal.
- The Api project copies `local.settings.json` to the output directory
  but sets `CopyToPublishDirectory` to `Never`, so the deployed package
  contains no local settings file.
- The CI workflow passes `Values__RainDropClientId`,
  `Values__RainDropClientSecret`, and `Values__RainDropTestToken` from
  GitHub secrets to the test job (verified 2026-11-29, before the
  thumbnail work). The long-lived model adds the test R2 values to the
  same secret pattern, and no production R2 value ever enters CI.
- The production Azure environment variable page lists the three
  RainDrop settings with their values hidden (screenshot, 2026-11-29
  18:38). This confirms that production values live in Azure
  application settings, beside the names in `Settings.cs`.
- `Settings.cs` reads `RainDropClientID` with a capital `ID`, while
  `local.settings.json` uses `RainDropClientId`. Windows
  environment-variable lookup is case-insensitive, so local runs work.
  Linux lookup is case-sensitive, so the new R2 names must match the
  exact spelling that `Settings` reads. The existing Raindrop mismatch
  is a latent portability risk.
- Cloudflare has no hard spending cap for R2. A budget alert notifies,
  and it does not block usage. Spend Management hard limits cover
  Workers and Durable Objects only, and a Workers limit does not cover
  R2. Sources:
  `https://developers.cloudflare.com/billing/manage/budget-alerts/`,
  `https://developers.cloudflare.com/billing/manage/spend-management/`,
  and `https://developers.cloudflare.com/r2/pricing/`.
- An R2 API token can be scoped to one bucket with Object Read & Write
  permission. Account analytics requires a separate account-scoped
  token with Account Analytics Read, and the subscription read needs
  Billing Read on the same token. The dashboard scopes object
  permissions to buckets and offers no prefix-level scoping, so the
  bucket is the smallest storage boundary a token can carry. Sources:
  `https://developers.cloudflare.com/r2/api/tokens/` and
  `https://developers.cloudflare.com/billing/understand/billing-permissions/`.
- R2 metrics are GraphQL only. The datasets are
  `r2OperationsAdaptiveGroups`, `r2StorageAdaptiveGroups`, and
  `r2BandwidthUsageAdaptiveGroups`, and the maximum query range is 31
  days. There is no REST metrics endpoint. Source:
  `https://developers.cloudflare.com/r2/platform/metrics-analytics/`.
- Cloudflare's default cache is keyed on file type, so an extensionless
  key such as `covers/<hash>` is not cached without a Cache Rule. Only a
  custom domain supports caching, and `r2.dev` does not. Source:
  `https://developers.cloudflare.com/cache/interaction-cloudflare-products/r2/`.
- The bulk update `PUT /raindrops/{collectionId}` appends the `tags`
  array it receives and clears all tags only on an empty array, so the
  `thumbnail-cached` write adds a tag without touching the user's tags.
  Source: `https://developer.raindrop.io/v1/raindrops/multiple`.
- Cache Response Rules exist in the `http_response_cache_settings`
  phase, run after the origin response with request and response fields
  available, and are available on the Free plan with ten rules. Actions
  are `set_cache_settings`, `set_cache_tags`, and `set_cache_control`.
  Source:
  `https://developers.cloudflare.com/cache/how-to/cache-response-rules/`.
- Hotlink Protection denies a request whose Referer does not include the
  zone domain and is not blank. The site sends
  `https://redmuffin.net/` under its `strict-origin-when-cross-origin`
  policy. Source:
  `https://developers.cloudflare.com/waf/tools/scrape-shield/hotlink-protection/`.
- The SWA plans table lists Free plan APIs as Managed, so the Functions
  backend ships with the plan. Source:
  `https://learn.microsoft.com/en-us/azure/static-web-apps/plans`.
- Wrangler and the Cloudflare Vite plugin run local R2 simulations
  through Miniflare. Local buckets start empty, hold data separately
  from deployed buckets, and their operations touch no data and no
  billing in the account. A local bucket can also serve an
  S3-compatible endpoint for clients outside Workers, opt-in through
  `local_dev.experimental_s3_credentials` with credentials the operator
  writes into the Wrangler config, at an endpoint such as
  `http://localhost:8787/cdn-cgi/local/r2/s3`. The AWS SDKs and the
  AWS CLI can point at it, so the store client can be proven with no
  account and no real credential. The S3 credentials feature carries
  an experimental flag, and a remote binding keeps charging normally.
  Source: `https://developers.cloudflare.com/r2/local-development/`.

## Open verification items

1. **The one-fetch experiment. Answered on 2026-10-18.** Fetch one X cover
   from the Azure Functions host and record the status. `200` green-lights
   the design; a `403` moves the fetch step to a Cloudflare Worker
   (Cloudflare IPs), with the storage and serving design unchanged.
   **Verdict.** The Functions host fetched
   `https://jf.x.com/images/media-preview/2103396779496464638`, reached the
   origin, and read the whole body. The deployed build was `de4e682a`, the
   last commit whose deploy run finished with the publish, deploy, and
   health-check steps all green. The probe call ran through
   `https://redmuffin.net/debug/fetchprobe` on 2026-10-18 at 13:28 local
   time, and the endpoint answered with this payload.

   ```json
   {
     "reached": true,
     "statusCode": 200,
     "contentType": "image/png",
     "contentLength": 661727,
     "bodyRead": true,
     "byteCount": 661727,
     "reason": null
   }
   ```

   The probe created the client through `IHttpClientFactory` and set no
   user-agent header, so the host's default `HttpClient` user agent
   reached the origin. The Azure Function fetch path is selected for PR 2,
   so the Worker alternative is dropped. The earlier visitor-side `403`
   evidence stands unchanged. The probe endpoint and the probe page were
   removed in the same change that recorded this verdict.
   Historical note, kept for the record. The probe endpoint lived at
   `src/redmuffin.Blazor.StaticWeb.Api/Functions/CoverFetchProbeFunction.cs`,
   locked to absolute-https URLs on `jf.x.com` only, with a 5 MB cap and a 20-second bound covering fetch and body read.
   The site-side entry point was `/debug/fetchprobe`: the call went through
   the standard SWA `/api` proxy exactly like every other Function call
   (`AuthorizationLevel.Function`, host key injected by the proxy, no key in
   any URL — `docs/solutions/conventions/api-calls-reuse-configured-swa-auth-path.md`).
   The frontend-only dev host does not serve the API, so the
   experiment produced its verdict only against a deployed build. On
   2026-10-18 that host returned the SPA document for `/api/*`. The
   Synthetic selection is the rule that matters.

2. **`r2.dev` is rate-limited and marked non-production**; edge caching
   is unavailable on it. The custom-domain move is the production end
   state.
3. **Whether SWA managed-Function responses count against the SWA
   bandwidth quota** — check in the Azure portal during implementation.
   This design keeps Function responses small by serving bytes from R2.
4. **WebP conversion is deferred.** V1 stores original bytes; conversion
   that shrinks fresh-view traffic roughly tenfold comes later.
5. **The guard's token scope.** A bucket-scoped R2 token cannot read the
   account metrics or the subscription list, so the guard needs an
   account-scoped token with Account Analytics Read and Billing Read.
   Confirm both permissions on one token before the guard PR lands. The
   metrics come from the GraphQL datasets `r2OperationsAdaptiveGroups`
   and `r2StorageAdaptiveGroups`, not from a REST endpoint. That token
   lives only in Azure Function application settings. CI never receives
   the token.
6. **The 404 edge cache. Answered on 2026-11-29.** Cloudflare caches a
   `404` response by default, and deleting an object does not purge the
   cache. A Cache Response Rule in the `http_response_cache_settings`
   phase matches `http.response.code ne 200` and applies
   `set_cache_control` with a zero or `no-store` directive, so a missing
   key is not kept. Cache Response Rules run after the origin response
   and are available on the Free plan with ten rules. PR 6 lane 8
   verifies the returned headers. Sources:
   `https://developers.cloudflare.com/cache/how-to/cache-response-rules/`
   and `https://developers.cloudflare.com/cache/how-to/cache-rules/settings/`.
7. **The second Cloudflare account is optional.** The memory store proves
   the code, and the dedicated proof test runs only when the test R2
   secrets are present. The design does not wait on that account.
8. **The Azure cost exposure. Answered on 2026-11-29.** The API runs on
   the SWA-managed Functions backend, which the Free plan includes, so a
   public caller cannot create a separate per-execution Functions bill.
   A caller can force the eight-second pass budget on a cold list and
   consume the plan's API capacity. The cover set bounds the work, because
   the caller cannot invent a cover URL, and an Azure budget alert is
   still required. Confirm the alert before PR 4 lands. Source:
   `https://learn.microsoft.com/en-us/azure/static-web-apps/plans`.
9. **The `Settings` resolution path.** `Program.cs` registers
   `AddSingleton<Settings>()` while the list Functions inject
   `IOptions<Settings>`. Both paths read the same environment variables
   today, so the values agree. PR 2 injects `Settings` directly and keeps
   one resolution path.
10. **The tag-write permission.** The `thumbnail-cached` write uses
    `RainDropTestToken` against `PUT /raindrops/{collectionId}`. The API
    reference says the `tags` array appends and only an empty array clears
    all tags, so the open question is permission, not semantics. Prove the
    token can write the tag, and prove the untagged fallback still serves
    when the write is refused. Watch in PR 2. Source:
    `https://developer.raindrop.io/v1/raindrops/multiple`.
11. **The covers host headers.** `r2.dev` cannot add response headers. On
    `covers.redmuffin.net`, a response header transform adds
    `X-Content-Type-Options: nosniff` and hotlink protection is
    available. Hotlink protection denies a request whose Referer does
    not include the zone domain, and the site's own referer includes
    `redmuffin.net`, so hotlink protection allows it. Confirm both
    before PR 6 closes. Source:
    `https://developers.cloudflare.com/waf/tools/scrape-shield/hotlink-protection/`.
12. **The client cache while enrichment is off.** PR 3 shortens the list
    cache to ten minutes whenever any item has a null `CachedThumbUrl`.
    With `ThumbnailStore` absent, every item is null, so a deployment that
    carries PR 3 but not the Azure setting refreshes every ten minutes
    where today it refreshes every four weeks. The server sends no signal
    that tells the client whether enrichment is on. Either accept the
    shorter lifetime, or add a response header such as
    `X-Thumbnail-Store: R2` and shorten the lifetime only when it is
    present. Decide before PR 3.

## Open decisions, 2026-11-29

1. **Cost posture.** The operator has not chosen how the thumbnail path
   answers the hard cost requirement. The three postures are:
   - **A. No R2.** Zero Cloudflare cost. Visitors keep the broken
     covers.
   - **B. Direct R2 with the 70 percent guard and a budget alert.** The
     guard protects new list-time work. On `r2.dev`, browser image reads
     are Class B reads for every object a browser does not have cached,
     and the guard does not see them. After PR 6, the custom-domain cache
     rule turns repeat reads into edge hits, so the public read path stops
     reaching R2. With 30 covers and roughly 300 Cloudflare locations, a
     full cache fill is about 9,000 Class B reads, far under the 10M
     free-tier limit. A leaked token or a direct caller is outside the guard,
     and Cloudflare has no hard cap for R2. Cached covers keep serving
     during a guard stop.
   - **C. A private R2 bucket behind a Cloudflare Worker with a Workers
     hard spending limit.** The Worker is the only public read path. At
     the cap, all reads stop, including cached covers. This is the only
     posture that gives a hard cost ceiling on the public read path
     while keeping thumbnails. A leaked storage token can still reach
     the bucket through the S3 API, so token scope and rotation carry
     that tail. It adds a Worker deployment. The earlier no-Worker
     decision applied to a Worker as the fetch host, so this posture does
     not reverse the fetch verdict.

   The review on 2026-11-29 found that B leaves browser reads outside the
   guard on `r2.dev` and the custom-domain cache rule removes most of
   them, while C caps the read path. The choice stays with the operator.

2. **Security baseline confirmation.** The URL validation, the
   two-token split, and the operator gate are encoded as requirements.
   The operator confirms them before PR 2 and PR 5 start.

## Related

- `docs/solutions/architecture-patterns/render-and-observe-image-url-resolution.md` - the no-proxy resolve-and-render decision this design extends to a fetch-once re-host.
- `docs/solutions/architecture-patterns/url-unfurling-image-proxy-platform-pattern.md` - the platform-standard re-hosting pattern and the earlier under-$0 review that preceded this decision.
- `docs/solutions/architecture-patterns/raindrop-module-io-extraction-client-only.md` - the Api-project deployment boundary the extended Functions respect.
- `docs/plans/2026-10-18-001-feat-cover-thumbnail-rehosting-plan.md` - the six-PR program plan that executes this design, with per-PR unit, live, and perf verification lanes.
