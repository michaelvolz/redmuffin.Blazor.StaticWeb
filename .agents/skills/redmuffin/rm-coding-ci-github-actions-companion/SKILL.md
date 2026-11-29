---
name: rm-coding-ci-github-actions-companion
description: redmuffin.Blazor.StaticWeb CI pipelines, deploy method, and step ordering. Load when editing this repo's .github/workflows/. General workflow method lives in rm-coding-ci-github-actions.
purpose: Repo-specific CI pipeline facts for redmuffin.Blazor.StaticWeb.
---

# rm-coding-ci-github-actions-companion

This skill is the companion to `rm-coding-ci-github-actions`. The global skill owns the classification method, the shared-pattern mechanism, and the output schema; this one owns only this repo's pipelines. Where the two conflict, this skill wins for this repo.

## Workflows

- `.github/workflows/azure-static-web-apps-lively-cliff-0945be603.yml` runs the test, build, publish, and deploy pipeline.
- `.github/workflows/codeql.yml` runs a weekly CodeQL scan (`cron: "32 7 * * 3"`), and it always executes, because a pipeline-neutral codebase is not a vulnerability-free one.

## Deploy method

`shibayan/swa-deploy@v1` is the only accepted deploy method. It wraps the same `StaticSitesClient` binary that `swa deploy` uses internally, adds no npm dependency, caches the `~/.swa/deploy` binary automatically, and avoids Docker. Never go back to the `swa deploy` CLI or `Azure/static-web-apps-deploy@v1`: the Azure action downloads a 2GB Docker image on every run, where the cached binary is about 40MB, and Oryx rebuilds from source, which discards the Brotli compression and the WASM trimming. Build once with `dotnet publish`, then deploy the artifacts.

`app-location` must point straight at the directory that holds `index.html`, which is `bin/Release/publish/wwwroot`, never the publish root. When custom routing is needed, `staticwebapp.config.json` must sit in the published `wwwroot` directory. This action has no equivalent of the SWA CLI `--output-location` parameter.

Never use snake_case parameter names with `shibayan/swa-deploy@v1`, because the action reads kebab-case and silently ignores snake_case keys. The parameters are `app-location`, `api-location`, `api-language`, `environment-name`, and `deployment-token`. Outputs follow the same convention: read `steps.deploy.outputs.deployment-url`, never `deployment_url`.

The sole exception is the `close_pull_request_job` teardown step, which uses `Azure/static-web-apps-deploy@v1` with `action: "close"`. That step makes a preview teardown API call and performs no deployment. Azure's automatic preview cleanup is unreliable: a preview is orphaned when the deploy finishes after the close job runs (Issue #898), so never skip this job.

`api-version` sets the Azure Functions runtime version for the managed API. The API project targets `net10.0`, so `10.0` is the matching value.

```yaml
- name: Deploy to Azure Static Web Apps
  id: deploy
  uses: shibayan/swa-deploy@v1
  with:
    app-location: ${{ env.APP_LOCATION }}/bin/Release/publish/wwwroot
    api-location: ${{ env.API_LOCATION }}/bin/Release/publish
    api-language: dotnetisolated
    api-version: 10.0
    environment-name: production
    deployment-token: ${{ secrets.AZURE_STATIC_WEB_APPS_API_TOKEN }}
```

## Step ordering

The main job, `Test, Build and Deploy`, runs these steps in this order, with no deviations:

1. Check out the repo shallowly with `fetch-depth: 1`.
2. Check for the WASM workload, and install it when it is missing.
3. Restore the NuGet cache.
4. Run `dotnet restore`.
5. Run `dotnet build` once for both the tests and the publish. Never split the test and deploy work into separate jobs, because the duplicate checkout and restore cost about 30 seconds.
6. Run the tests with `dotnet run --project tests/...` as the fail-fast gate; when a test fails, stop here. Never use `dotnet test` for TUnit, and never skip the tests for SCSS-only changes, because bUnit DOM assertions depend on the CSS output.
7. **Gate on push**: run `dotnet publish` for Blazor and the API in parallel, through the full pipeline. Never pass `--no-build`, which breaks .NET 10 asset fingerprinting; see `docs/research/blazor-wasm-trimming-gotchas.md` §Gotcha 3.
8. **Gate on push**: verify the trimming left no more than 60 assemblies.
9. **Gate on push**: deploy with `shibayan/swa-deploy@v1`.

Never run deploy-only steps on a PR event. Gate them on `github.event_name == 'push'`, because the health checks curl production URLs and add about 15 seconds of noise to every PR.

## Cache strategy

| Cache         | Key                                                          | Why                                                                  |
| ------------- | ------------------------------------------------------------ | -------------------------------------------------------------------- |
| NuGet         | `nuget-${{ hashFiles('**/Directory.Packages.props') }}`      | `Directory.Packages.props` is the single source of package versions. |
| WASM workload | Skip install if `dotnet workload list \| grep -q wasm-tools` | The workload is present on 95%+ of runs (ubuntu-24.04 ships it).     |
| Deploy binary | Handled automatically by `shibayan/swa-deploy@v1`            | The action caches `~/.swa/deploy` internally.                        |

Never cache on `packages.lock.json`, because the lock files were removed from the repo. Never use `setup-dotnet` or `setup-node`, because the Ubuntu 24.04 runner ships .NET SDK 10.0.201 and Node.js 24.

## Requirements

Every workflow change in this repo must satisfy every requirement in this table.

| ID  | Requirement                                                     | Verification                                                                           |
| --- | --------------------------------------------------------------- | -------------------------------------------------------------------------------------- |
| R1  | Tests pass before deploy — fail-fast                            | `dotnet run --project tests/...` exit code                                             |
| R2  | Blazor publish trimmed — wasm count ≤60                         | `find publish/wwwroot/_framework -name '*.wasm' -not -name 'dotnet.native.*' \| wc -l` |
| R3  | Brotli-compressed assets survive deploy                         | `curl -I \| grep content-encoding: br` (post-deploy)                                   |
| R4  | Single `dotnet build` per run                                   | Grep workflow for `dotnet build` — must appear exactly once                            |
| R5  | TUnit via `dotnet run`, never `dotnet test`                     | Grep workflow for `dotnet test` — must be absent                                       |
| R6  | `Directory.Packages.props` is single source of package versions | `dotnet restore` succeeds without lock file                                            |
| R7  | WASM workload present for Blazor publish                        | `dotnet workload list \| grep -q wasm-tools`                                           |
| R8  | Pipeline-neutral changes skip deploy, NOT tests                 | `check_changes` gate job with `if: should_skip != 'true'`                              |
| R9  | `close_pull_request_job` always present                         | Grep workflow for `action: "close"`                                                    |
| R10 | `fetch-depth: 0` in `check_changes` job                         | Read workflow checkout step                                                            |

## Repo never rules

Never introduce npm into the CI pipeline: the repo has zero `package.json` files. Never hash `package.json` for caching, and never run a background npm install without a `timeout` wrapper, because postinstall scripts once hung CI for 6 hours.

Never leave one workflow with stale skip logic while the other is current. Two inline copies drifted within 3 commits: `.editorconfig` was in one but not the other.

`.npmrc` is pipeline-relevant here even though `shibayan/swa-deploy@v1` never reads it. It enforces local supply-chain hardening that must never drift silently.

`.editorconfig` is pipeline-neutral here, because every setting in this project's file controls analyzer severity and formatting only. `swa-cli.config.json` is pipeline-neutral as local serve config. `tools/**` and `scripts/**` are pipeline-neutral by policy: local development tooling and scripts that CI never calls.

## Local testing

You can run the pipeline locally with `act` (nektos/act); pushing goes through the GitHub pipeline only. Build this Docker image once, and never commit a `Dockerfile`:

```bash
cat <<'DOCKERFILE' > /tmp/Dockerfile.dotnet-node
FROM mcr.microsoft.com/dotnet/sdk:10.0
RUN apt-get update && apt-get install -y --no-install-recommends nodejs npm
DOCKERFILE
docker build -t dotnet-sdk-node:10.0 -f /tmp/Dockerfile.dotnet-node /tmp
```

```powershell
act push \
  -W .github/workflows/azure-static-web-apps-lively-cliff-0945be603.yml \
  -P ubuntu-latest=dotnet-sdk-node:10.0 \
  --pull=false
```

To run the single job for build and tests only, add `-j test_and_build_job`. For a dry run, add `-n`. The deploy step then fails because there is no Azure token, and the health check is skipped because there is no production URL; both outcomes are expected. The API integration tests need RainDrop secrets that exist only on GitHub, so locally they fail with `AssertionException: RainDropTestToken is null`. Never treat a local API test failure as a workflow bug. Never use `wrkflw` on Windows, because its bash emulation cannot handle the multi-line `if/then` blocks in the deploy workflow.
