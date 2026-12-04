# Pilar Pintar: exam practice app (code name Akusiap)

[![CI](https://github.com/hafielyr/akusiap/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/hafielyr/akusiap/actions/workflows/ci.yml)

Exam practice web app for Indonesian learners. Requirements: `Quiz Practice App — User Stories.docx` and `schema.sql` (database schema; `ERD.jpg` is an older diagram). Technical design: `docs/architecture.md`. Work tracking: `docs/kanban.md`. Agents: read `AGENTS.md` first.

## Prerequisites

- .NET SDK 10.0.401+ (pinned in `global.json`)
- Nothing else to run the app and its tests: the database is a SQLite file (D-146). The Tailwind CLI is downloaded on first use.
- Node 20+ only for the Cloudflare parts: the D1 test run (`tools/d1-test.sh`) and deploying (`cloudflare/`).

## Run locally

The database is SQLite, the engine behind Cloudflare D1, which production uses (D-146). Development uses the file `src/Akusiap.Web/App_Data/akusiap.db` (git-ignored), set in `appsettings.Development.json`; delete it to start over.

```
dotnet run --project src/Akusiap.Web --launch-profile http   # http://localhost:5240
```

If you set a Neon connection string in user-secrets before, remove it; the app stops with a message naming it:
`dotnet user-secrets remove "ConnectionStrings:Default" --project src/Akusiap.Web`.

In Development the app applies pending migrations at startup and seeds roles, plans, the default rule preset and sample content (a paid exam with 40 questions, 30 of them trial, and a free exam). To also get an admin account, store its credentials once:

```
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com" --project src/Akusiap.Web
dotnet user-secrets set "Seed:AdminPassword" "<at least 8 characters>" --project src/Akusiap.Web
```

Sign up at `/akun/daftar` and sign in at `/akun/masuk`; the seeded admin signs in there too.

`schema.sql` is the design reference (written for PostgreSQL). Never run it against the app database: EF migrations build the database, and a database created from `schema.sql` cannot be migrated (D-30).

Outside development, set the environment variable `ConnectionStrings__Default` instead (`Data Source=<file>.db`, or `D1 Gateway=<url>` for Cloudflare D1, which the Worker sets in production). Without the setting the app stops at startup with a message naming it.

`/health` returns `{"status":"Healthy","checks":{"database":"Healthy"}}` when the app is up and the database answers (503 otherwise).

Emails in development: without SMTP settings, each email is written as an `.eml` file to `src/Akusiap.Web/.dev-mail/` (git-ignored) instead of being sent; open it with any mail client. To receive real emails while running locally, set an SMTP relay in user-secrets (never commit these). For example, Brevo:

```
dotnet user-secrets set "Email:Smtp:Host" "smtp-relay.brevo.com" --project src/Akusiap.Web
dotnet user-secrets set "Email:Smtp:UserName" "<SMTP login>" --project src/Akusiap.Web
dotnet user-secrets set "Email:Smtp:Password" "<SMTP key>" --project src/Akusiap.Web
dotnet user-secrets set "Email:From" "Pilar Pintar <a sender address verified with the relay>" --project src/Akusiap.Web
```

Port 587 with STARTTLS is the default (`Email:Smtp:Port`, `Email:Smtp:EnableSsl`). A Gmail account with an app password also works (`smtp.gmail.com`). Remove `Email:Smtp:Host` to go back to `.eml` files. Tests always use an in-memory fake sender.


EF Core tools are pinned in `dotnet-tools.json`:

```
dotnet tool restore
dotnet ef database update -p src/Akusiap.Infrastructure -s src/Akusiap.Web                # apply migrations to your dev database
dotnet ef migrations add <ID>_<Change> -p src/Akusiap.Infrastructure -s src/Akusiap.Web   # e.g. CF04_Something; lands next to the existing ones
tools/d1-migrations.sh                                                                     # then: the matching D1 migration file (D-149)
```

A migration must work on D1: let the app make ids and don't add database defaults (D-146, `D1SafeModelTests`).

## Styles

CSS comes from `src/Akusiap.Web/Styles/app.css` through the Tailwind standalone CLI. The compiled `wwwroot/css/app.css` is committed so the app runs without the CLI. Rebuild it after changing classes in Razor views:

```
tools/tailwind.sh            # Git Bash / Linux / macOS
pwsh tools/tailwind.ps1      # PowerShell
tools/tailwind.sh --watch    # rebuild on change
```

## Test

Database tests use a throwaway SQLite file (`akusiap_test_<guid>.db` in the temp folder) per run and delete it afterwards. E2E tests drive a headless Chromium at 360×640 against the app on a real port; install the browser once:

```
tools/playwright-install.sh                                       # Git Bash / Linux / macOS
powershell -ExecutionPolicy Bypass -File tools/playwright-install.ps1   # Windows PowerShell
dotnet build -warnaserror
dotnet test
```

To run the integration tests against a local Cloudflare D1 (through the same gateway as production; needs Node):

```
tools/d1-test.sh                      # extra arguments go to dotnet test, e.g. --filter FullyQualifiedName~Catalog
```

CI runs the same commands on every pull request and on `main`, plus the D1 run and a Docker build of the image: see [`docs/ci.md`](docs/ci.md).

## Deployment

Production runs on Cloudflare (D-145): a Worker runs the app image as a Cloudflare Container, with D1 as the database, KV as the cache and R2 for storage. The Worker is in `cloudflare/`, the image in `Dockerfile`. The one-time setup, deploys, schema changes, rollback and backups are in [`docs/deployment.md`](docs/deployment.md).

## Front-end libraries

Vendored in `src/Akusiap.Web/wwwroot/lib` (no CDN at runtime): htmx 2.0.11 (0BSD) and Alpine.js 3.17.4 (MIT).
