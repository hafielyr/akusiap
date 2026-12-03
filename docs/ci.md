# CI pipeline

Every change is built and tested on GitHub before it reaches `main`. The workflow is `.github/workflows/ci.yml` (card F-08).

## When it runs

| Trigger | Runs on |
|---|---|
| Pull request (opened, new commits pushed) | The PR's merge result |
| Push to `main` (after a merge) | `main` |
| Manual: **Actions → CI → Run workflow** | The branch you pick |

If you push again while a run for the same branch or PR is still going, the older run is cancelled.

## What it does

One job, **Build and test**, on `ubuntu-24.04`, with a 45-minute limit. Its steps mirror the local commands in README:

| # | Step | Local equivalent | Fails when |
|---|---|---|---|
| 1 | Check out, set up .NET from `global.json` and Node 24, cache NuGet and npm packages | – | – |
| 2 | `dotnet restore` | `dotnet restore` | A package can't be resolved |
| 3 | `dotnet build -warnaserror` | `dotnet build -warnaserror` | Any compiler or analyzer warning |
| 4 | Rebuild CSS and compare with `wwwroot/css/app.css` | `tools/tailwind.sh` | Razor classes changed but the compiled CSS wasn't rebuilt and committed |
| 5 | `tools/d1-migrations.sh --check` | `tools/d1-migrations.sh` | An EF migration has no D1 file in `cloudflare/migrations`, or a file differs from EF's script (D-149) |
| 6 | `npm ci` and `npm run check` in `cloudflare/` | the same | The Worker doesn't type-check, or `wrangler.jsonc` is invalid |
| 7 | `tools/playwright-install.sh --with-deps` | `tools/playwright-install.sh` (once) | – |
| 8 | `dotnet test` (unit, integration, E2E) on SQLite files | `dotnet test` | Any test fails |
| 9 | `tools/d1-test.sh`: the integration tests again, on a local D1 behind the gateway Worker | `tools/d1-test.sh` | A test fails on D1's rules (no interactive transactions, at most 100 parameters, D-148) |
| 10 | `docker build` of the app image | – (Docker) | The `Dockerfile` no longer builds |
| 11 | Upload test results (`.trx`) | – | Always uploaded |
| 12 | Upload Playwright traces | – | Uploaded only when the job failed |

### The database in CI
No database server. Each test run makes its own SQLite file in the temp folder and deletes it afterwards (D-29, D-146), exactly as on a dev machine. Step 9 starts the gateway test Worker (`cloudflare/test`) with `wrangler dev` on a fresh local D1, applies `cloudflare/migrations` with wrangler and points the shared test database at it (`AKUSIAP_TEST_D1`). The workflow needs no repository secrets.

### Permissions
The workflow token is read-only (`contents: read`). CI can't push, publish or deploy. Deployment is the separate, manual **Deploy** workflow (`docs/deployment.md`).

## Reading the results
- **On the PR:** the **CI / Build and test** check shows ✅ or ❌. Click **Details** for the log of each step.
- **Artifacts** (bottom of the run summary page, kept for 14 days):
  - `test-results`: one `.trx` file per test project. Open it in Visual Studio, or read the failing test's message in the step log.
  - `playwright-traces` (failed runs only): one `.zip` per E2E test. Replay it step by step, with screenshots, DOM and network:
    ```
    powershell -ExecutionPolicy Bypass -File tests/Akusiap.E2E/bin/Debug/net10.0/playwright.ps1 show-trace <file>.zip
    ```
    Or drag the file onto https://trace.playwright.dev (it runs in your browser; the trace isn't uploaded).

To record traces locally too, set `PLAYWRIGHT_TRACES_DIR` before `dotnet test`:
```
PLAYWRIGHT_TRACES_DIR=TestResults/playwright dotnet test tests/Akusiap.E2E
```

## Common failures

| Symptom | Fix |
|---|---|
| Build step: `error CA…` or `IDE…` | A warning that's treated as an error. Fix it locally with `dotnet build -warnaserror`. |
| "wwwroot/css/app.css is stale" | Run `tools/tailwind.sh` and commit `src/Akusiap.Web/wwwroot/css/app.css`. |
| A DB test fails only in CI | The test may rely on rows it didn't create; tests may only use rows they create (AGENTS.md). |
| A test fails only on D1 (step 9) | Usually a read of rows written earlier in the same transaction (D1 sees them only after commit), a database default or generated value, or more than 100 parameters. Run `tools/d1-test.sh --filter <test>` locally (needs Node). |
| "cloudflare/migrations/… is missing" | Run `tools/d1-migrations.sh` after `dotnet ef migrations add` and commit the new file. |
| E2E test fails only in CI | Download `playwright-traces` and replay the trace. CI runs headless Chromium on Linux, so check fonts, timing and the 360×640 layout. |
| Run cancelled | A newer push to the same branch replaced it. |

## Keeping `main` green
Recommended setting (repository owner, one time): **Settings → Branches → Add branch ruleset** for `main` → *Require status checks to pass* → add **Build and test**. PRs then can't be merged until CI passes.

## Changing the pipeline
- Validate the workflow before pushing: `tools/bin/actionlint/actionlint.exe .github/workflows/ci.yml` (download it from https://github.com/rhysd/actionlint/releases; `tools/bin` is git-ignored).
- Keep the steps aligned with the README commands, so "works locally" means "works in CI".
- Action versions are pinned to major tags (`actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/setup-node@v6`, `actions/cache@v6`, `actions/upload-artifact@v7`).
