# Deployment: Cloudflare

Production runs entirely on Cloudflare's Workers Paid plan (D-145): a Worker runs the app's Docker image as a
Cloudflare Container, with **D1** as the database, **KV** as the cache and **R2** for storage. This guide covers the
one-time setup, deploys, schema changes, rollback and backups. The design is in D-146 to D-151.

> **Status (2026-12-04):** built and tested locally and in CI (CF-01 to CF-03); not yet deployed. Names use the
> Pilar Pintar brand and the domain `pilarpintar.com` (BRD-13, D-152).

## 1. How it runs

```
Visitor ──HTTPS──▶ Cloudflare ──▶ Worker "pilarpintar"            cloudflare/src/index.ts
                                   │  /internal/* answers 404
                                   ▼
                         Durable Object AppContainer (one)       starts the container, forwards requests
                                   │
                                   ▼
                         Container: ASP.NET Core app (:8080)     Dockerfile
                           │ http://d1.internal  http://kv.internal  http://r2.internal
                           ▼ (the Worker intercepts these; the container holds no Cloudflare credentials)
          D1 "pilarpintar"            KV "CACHE"                    R2 "pilarpintar-storage"
          the database                import previews (D-151)       sign-in keys (D-151)

Cron */5 ──▶ Worker ──▶ AppContainer.tick() ──▶ POST /internal/jobs/tick (a key only the Worker knows, D-147)
```

- **One container** (`max_instances: 1`, instance `basic`: 1/4 vCPU, 1 GiB RAM), placed in Asia-Pacific next to D1.
- It **sleeps** after 30 minutes without requests; the 5-minute job cron keeps it warm in practice. A cold start
  takes a few seconds.
- Its **disk is wiped** on every restart. Nothing is kept there: data is in D1, the sign-in keys are in R2.
- When a deploy or a secret **changes the settings**, the next request restarts it with the new ones.
- It has **internet access** for email (SMTP), DOKU and Google sign-in.

**Cost estimate**, from Cloudflare's pricing page on 2026-12-04, for a 30-day month with the container always warm:
$5 for Workers Paid, about $6.30 memory, $0.70 disk and $0.85 CPU (10% busy), so about **$13 a month**. D1, KV and R2
stay within the included amounts at launch. `standard-1` (1/2 vCPU, 4 GiB) costs about $34 a month; change
`instance_type` in `cloudflare/wrangler.jsonc` if the app feels slow.

## 2. One-time setup

You need a Cloudflare account on **Workers Paid**, `pilarpintar.com` added to it (Add a domain, then point the
registrar's nameservers to the two Cloudflare gives you), and Node 20 or later.
Docker is needed only to deploy from your own machine; the GitHub **Deploy** workflow builds the image itself.

1. **Sign in with wrangler.**
   ```
   cd cloudflare
   npm ci
   npx wrangler login
   ```
2. **Create the resources in Asia-Pacific** (D1 can't move after it is created):
   ```
   npx wrangler d1 create pilarpintar --location apac
   npx wrangler kv namespace create CACHE
   npx wrangler r2 bucket create pilarpintar-storage --location apac
   ```
   Paste the D1 `database_id` and the KV `id` into `cloudflare/wrangler.jsonc` (replace `REPLACE_WITH_…`) and commit.
3. **Settings that aren't secret** are in `vars` in `cloudflare/wrangler.jsonc`: `Site__BaseUrl` is
   `https://pilarpintar.com` and `Email__From` is `Pilar Pintar <no-reply@pilarpintar.com>`; set the SMTP host for
   your provider. `routes` serve `pilarpintar.com` and `www.pilarpintar.com`, so the deploy fails until the domain is
   on the account.
4. **Create the schema**:
   ```
   npx wrangler d1 migrations apply DB --remote
   ```
5. **Secrets**, one at a time with `npx wrangler secret put <Name>` (wrangler offers to create the Worker the first
   time). Every variable or secret whose name contains `__` reaches the app as that ASP.NET Core setting.

   | Secret | Value |
   |---|---|
   | `Seed__AdminEmail`, `Seed__AdminPassword` | First admin account (created on the first start) |
   | `Support__WhatsAppNumber` | Support number, `62…` |
   | `Email__Smtp__UserName`, `Email__Smtp__Password` | SMTP login (Brevo or SES). Without SMTP the app drops emails with a warning |
   | `Doku__ClientId`, `Doku__SecretKey` | Live DOKU keys (PAY-04) |
   | `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret` | Optional Google sign-in (AC-03) |

6. **Deploy**: `npx wrangler deploy` (with Docker running), or run the GitHub workflow (section 4).
7. **Outside the app**:
   - Cloudflare dashboard → your domain → **SSL/TLS → Edge Certificates → Always Use HTTPS**: on.
   - DOKU Back Office: notification URL `https://<domain>/webhooks/doku`; activate QRIS, the VA banks, e-wallets, cards.
   - Google Cloud Console: authorized redirect URI `https://<domain>/signin-google`.
   - Email: verify your domain with the SMTP provider (SPF, DKIM), so account emails don't land in spam.
8. **First checks**:
   - `https://<domain>/health` answers `{"status":"Healthy","checks":{"database":"Healthy"}}`.
   - Sign in as the admin and **change its password**.
   - **Set the plan prices** in Admin → Paket (`/admin/paket`). A new database has plans but no prices; D-141 decided the
     Learner plan at Rp20.000 a month and Rp110.000 a year (shown as a discount from Rp200.000).
   - Make one small real payment and check that the receipt email arrives.

## 3. Settings

The Worker passes these to the app on every start; never set them yourself:

| Setting | Value |
|---|---|
| `ConnectionStrings__Default` | `D1 Gateway=http://d1.internal/` (D-148) |
| `Cache__Gateway`, `Storage__Gateway` | `http://kv.internal/`, `http://r2.internal/` (D-151) |
| `Jobs__TickKey`, `Jobs__TickMinutes` | A random key kept in the Durable Object, and 5 (D-147) |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true`: the app trusts the scheme and client IP the Worker sends |

Other optional settings work as before, as variables or secrets: `Features__Sharing`, `Payments__Channels__…`,
`Doku__ReturnUrl`, `Doku__VirtualAccountMinutes`, `Email__Smtp__Port`, `Email__Smtp__EnableSsl`.

## 4. Deploying

**From GitHub** (no Docker needed on your machine):
1. One time, in **Settings → Environments → New environment `production`**: add yourself as a required reviewer, and
   add the secrets `CLOUDFLARE_ACCOUNT_ID` and `CLOUDFLARE_API_TOKEN`. Create the token under My Profile → API Tokens
   from the "Edit Cloudflare Workers" template, and add D1 Edit and, when the token page lists it, Containers Edit.
2. Merge to `main` and wait for CI.
3. **Actions → Deploy → Run workflow** on `main`. It applies new D1 migrations, then runs `wrangler deploy`, which
   builds the image, pushes it to Cloudflare's registry and rolls the container over to it.

**From your machine**: `cd cloudflare && npx wrangler d1 migrations apply DB --remote && npx wrangler deploy`.

**Cloudflare Workers Builds** (the dashboard's Git integration): a Worker named `latihansoal` is already connected to
this repository, and its check shows on pull requests. The Worker is now named `pilarpintar` (BRD-13), so that build
fails until it changes. Pick one deploy path, or both will deploy every merge:
- either disconnect it (Workers → latihansoal → Settings → Builds), deploy with the GitHub workflow above, and delete
  the old `latihansoal` Worker if nothing else uses it;
- or connect the repository to the `pilarpintar` Worker instead and set the root directory to `cloudflare`, the build
  command to `npm ci`, and the deploy command to `npx wrangler d1 migrations apply DB --remote && npx wrangler deploy`, so migrations run first. It deploys every
  push to `main` with no approval step, and it must be able to build the container image.

The Worker goes live first, then the container: the old one gets SIGTERM and may take up to 15 minutes to stop.

## 5. Schema changes

1. `dotnet ef migrations add <ID>_<Change> -p src/Akusiap.Infrastructure -s src/Akusiap.Web`
2. `tools/d1-migrations.sh`: writes the matching `cloudflare/migrations/NNNN_<ID>_<Change>.sql`. Commit both.
   CI fails if they don't match.
3. The Deploy workflow applies it before the new code runs, so the old code must still work with it: add columns
   and tables first, and drop them in a later release.

Rules (D-149): never edit an applied file. D1 ignores `PRAGMA foreign_keys`, so review any migration that rebuilds a
table and use `PRAGMA defer_foreign_keys = true`. D1 stops a statement or batch after 30 seconds: change large tables
in chunks.

## 6. Rollback and backups

- **Code**: revert the bad commit on `main` and run Deploy again. `npx wrangler rollback` returns the Worker to its
  previous version, but redeploying is the reliable way to get the previous container image too.
- **Database**: D1 Time Travel can restore any minute of the last 30 days:
  ```
  npx wrangler d1 time-travel info pilarpintar
  npx wrangler d1 time-travel restore pilarpintar --timestamp=<ISO time or unix seconds>
  ```
  A restore overwrites the database in place. For a copy to keep: `npx wrangler d1 export pilarpintar --remote --output backup.sql`.
- **Sign-in keys**: never delete `data-protection/` in the R2 bucket; that signs everyone out and breaks reset links.

## 7. Operating

- **Logs**: `npx wrangler tail` for the Worker; the container's console output is under Workers → pilarpintar →
  Containers in the dashboard.
- **Jobs**: each tick's result is in the Worker log ("Jobs ran …"). A failing job is logged and the others still run.
- **Health**: `/health` checks D1 with a real query.

### Not possible yet: loading the CPNS package into production
`load-cpns-pack <folder>` builds the CPNS package and its 10 tryout sets from the bank-soal files on your machine.
It writes through the app's own connection string, and production D1 is reachable only from inside the container, so
it can't run against production yet. Options for the owner to choose from:
1. An operator route on the Worker (`/__ops/d1/`) that answers only while an `OPS_TOKEN` secret is set and only to that
   token, so the command can run from your machine for the load. The secret is then deleted. Small change, but it
   opens direct database access while the secret exists.
2. An admin page that takes the bank-soal files as an upload and runs the same loader inside the app.
3. Load into a local SQLite file and import the content tables into D1 with `wrangler d1 execute --file`.

## 8. Checklist before going live
- [ ] D1, KV and R2 created in APAC; ids in `wrangler.jsonc`; migrations applied
- [ ] Secrets set; `vars` and `routes` use the real domain
- [ ] Always Use HTTPS on; DOKU notification URL and Google redirect URI registered
- [ ] `/health` is Healthy; admin password changed; plan prices set
- [ ] A real payment completed and its receipt email received
- [ ] GitHub `production` environment with the Cloudflare token and a required reviewer
