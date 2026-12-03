# Architecture

Source of truth for requirements: `Quiz Practice App — User Stories.docx` (story IDs such as G-01 and ADM-07) and `schema.sql` (tables, columns, constraints; D-26). `ERD.jpg` is an older diagram kept for reference; where they differ, `schema.sql` wins. This file holds the technical decisions that agents must follow.

## Stack

| Layer | Choice |
|---|---|
| Runtime | .NET 10 (LTS), ASP.NET Core |
| UI | Razor Pages + htmx + Alpine.js, Tailwind CSS via the standalone CLI (no Node toolchain). htmx and Alpine are vendored in `wwwroot/lib` |
| Data | SQLite through EF Core 10's SQLite provider, code-first migrations (D-146): a local file in development and tests, **Cloudflare D1** in production through the Worker's gateway (`Persistence/D1`, D-148). JSON columns (`payload`, `rules_snapshot`, `option_order`, `changes`) are TEXT; query them with `json_extract`. D1 migrations are generated from the EF ones (`tools/d1-migrations.sh`, D-149) |
| Auth | ASP.NET Core Identity (`User` : `IdentityUser<Guid>`), Google login. Roles: `Learner`, `Teacher`, `Admin` |
| Jobs | In-process `JobRunner` with UTC cron schedules (D-147). Production: the Worker's cron calls `POST /internal/jobs/tick` every 5 minutes; development: a clock in the app |
| Payments | DOKU behind `IPaymentGateway` (D-10); Xendit added later for international payments through the same interface. `FakePaymentGateway` for dev and tests |
| Email | `IEmailSender` → Brevo or SES in production; `.eml` files in `.dev-mail/` during development unless an SMTP host is set (D-15, D-101) |
| i18n | `.resx` localization. `id-ID` is the default culture, `en` is optional. Money is formatted as `Rp49.000` |
| Import | ClosedXML (xlsx) + CsvHelper |
| Tests | xUnit, WebApplicationFactory, a per-run SQLite file (and, in CI, the integration tests again on a local D1: `tools/d1-test.sh`), Playwright for .NET (360×640 viewport) |
| Hosting | Cloudflare Workers Paid (D-145, D-150): a Worker (`cloudflare/`) runs the app's Docker image as a Cloudflare Container and gives it D1 (database), KV (distributed cache) and R2 (data-protection keys) through gateways (D-151). Deploys from GitHub Actions or `wrangler deploy` (`docs/deployment.md`) |

All libraries are open source. Do not add commercial libraries (for example Duende IdentityServer or Telerik) without a decision record.

## Solution layout

```
Akusiap.slnx
src/
  Akusiap.Domain/          entities, enums, pure domain services (EntitlementPolicy, Scoring, SkdScoring, Sm2Scheduler, RefundPolicy, AllowancePolicy)
  Akusiap.Application/     use cases grouped by feature folder; interfaces (IAppDbContext, IPaymentGateway, IEmailSender, IClock)
  Akusiap.Infrastructure/  AppDbContext, EF configurations, migrations, D1 provider (Persistence/D1), KV cache and R2 key store (Cloudflare/), DOKU client, email, jobs, importers
  Akusiap.Web/             Razor Pages (Areas: Admin, Account, Learn), htmx partials, Alpine components, webhook endpoints
tests/
  Akusiap.UnitTests/         domain and application tests (no DB)
  Akusiap.IntegrationTests/  per-run test database + WebApplicationFactory
  Akusiap.E2E/               Playwright, mobile viewport (360×640)
  Akusiap.TestSupport/       shared test code: TestDatabase, DatabaseFixture, AppFactory, TestClock, FakeEmailSender, TestData (D-29)
cloudflare/                  Worker, AppContainer Durable Object, D1/KV/R2 gateways, wrangler.jsonc, D1 migrations, gateway test Worker
Dockerfile                   the app image the container runs
```

Rules:
- Domain references nothing. Application references Domain. Infrastructure references Application. Web references Application and Infrastructure (Infrastructure only for composition).
- Use one feature folder per area, for example `Application/Sessions/StartAttempt.cs` with a request record, a handler and a validator. Do not add MediatR; handlers are plain classes registered in DI.
- Read time through `IClock` only, never `DateTime.UtcNow`, so tests can control expiry.
- Store all datetimes in UTC (SQLite text, read back as UTC; D-146) and convert to `Asia/Jakarta` for display.
- Let the app make every `long` id (`AppIdGenerator`) and give no column a database default: a save reaches D1 as one batch and can't read anything back (D-146, D-148). `D1SafeModelTests` checks this.
- Store money as `long` Rupiah (column suffix `Idr`), tax-inclusive. Never use `decimal` for prices.
- Get every access decision from `EntitlementPolicy` (below). Pages and handlers never check purchases directly.

## Enums (from schema.sql)

| Entity.Field | Values |
|---|---|
| Exam.OwnerKind | App, Teacher, Learner |
| Exam.Status | Draft, Published, Unpublished, TakenDown |
| Exam.ScoringScheme | Standard, Skd (CPNS-03; D-130) |
| UpcomingTest.Category | Cpns, Pppk, Kedinasan, Bumn, TniPolri, Banking, Other (CPNS-01; D-129) |
| UpcomingTest.ScheduleStatus | Official, Estimated, NotAnnounced (CPNS-01; D-129) |
| Question.QuestionType | SingleChoice, MultiSelect, TrueFalse |
| Question.Status | Draft, Active, Retired |
| Question.Origin | Original, ThirdParty (nullable, ADM-T8; D-128) |
| RulePreset.ShowAnswers | AfterEach, AfterSubmit, Never |
| ExamPurchase.Status | AwaitingPayment, Active, Expired, Abandoned, Refunded |
| Subscription.Status | AwaitingPayment, Active, Expired, Abandoned, Refunded |
| Subscription.RenewalMode | Manual, AutoDebit |
| SavedPaymentMethod.Type | CreditCard, DirectDebit |
| Attempt.Source | Exam, Trial, Shared, WrongOnly, Review, CustomMix |
| Attempt.Mode | Practice, Simulation, Flashcard |
| Attempt.Status | InProgress, Submitted, Expired |
| Payment.Gateway | DOKU (Xendit later) |
| Payment.Status | Pending, Paid, Expired, Canceled, Failed, Refunded |
| Payment.Method | QRIS, VirtualAccount, EWallet, CreditCard |
| Refund.Status | Requested, Approved, Rejected, AwaitingDetails, SentToDoku, Completed, Failed |
| Refund.RefundRoute | DirectToPayerApp, RefundLink |
| ReviewCard.State | New, Learning, Review, Memorized |
| ReviewLog.Rating | Forgot, Hard, Good, Easy |
| ContentReport.Status | Open, Fixed, TakenDown, Rejected |
| Notification.Channel | Email, InApp |
| Notification.TemplateCode | Receipt, Renewal7d, Renewal1d, RefundLink, ReviewDue |
| Notification.Status | Queued, Sent, Delivered, Read, Failed |
| Plan.Code | Free, Learner, Teacher, Combined |

## Entitlement rules (priority: access to owner-created exams)

`EntitlementPolicy.Evaluate(ViewerContext viewer, ExamAccessFacts exam, string? shareToken, DateTime now) → AccessDecision { Level, Reason, Scope, RequiresGuestName, CanStart }` (`src/Akusiap.Domain/Access/EntitlementPolicy.cs`, D-32)

`Level`: `None`, `Trial`, `Full`, `Owner`, `Admin`, `Shared`. `Scope`: `TrialOnly` or `All` (`None` when Level is None). `Reason` (`AccessReason`) tells pages which message or call to action to show.

Evaluate in this order; the first match wins:

1. The viewer is an Admin → `Admin`, all questions.
2. The viewer owns the exam (`Exam.OwnerUserId == viewer.UserId`) → `Owner`, all questions, at any status except TakenDown (TakenDown: view only, cannot start).
3. `Exam.Status == TakenDown` → `None` ("taken down").
4. A share token is supplied, `Exam.IsShared`, the token matches `ShareToken` and `OwnerKind == Learner` → `Shared`, all questions. Guests must enter a name.
   4b. The viewer is a current member (not removed) of a class with an assignment of this exam that is open now (`opens_at ≤ now < closes_at`) → `Full`, all questions, reason `ClassAssignment` (GAM-01, D-96). It comes before rule 5 so a teacher's own exam opens for the class.
5. `Exam.Status != Published`, or the exam is a learner's (`OwnerKind == Learner`, where Published only means "ready to share", D-79) → `None` (not in catalog).
6. `Exam.IsFree`: registered → `Full`; guest → `None` with reason `RegisterToUnlock`.
7. The viewer has an `ExamPurchase` for this exam with `Status == Active && AccessExpiresAt > now` → `Full`.
8. The viewer has a `Subscription` with `Status == Active && CurrentPeriodEnd > now` whose `Plan.IncludesAllExams` → `Full`.
9. A paid app exam with trial questions → `Trial`, `TrialOnly` for registered users (no attempt limit). A guest gets it once in all: after their browser's guest token has started any Trial attempt, a guest gets `None` with reason `GuestTrialUsed` ("register free to keep practising", GST-01, D-134).
10. Otherwise → `None`.

Deactivated users (`IsActive == false`) cannot sign in, so they never reach evaluation. Teacher class assignments are rule 4b (GAM-01).

## Assumptions (change via `docs/decisions.md`)

See `docs/decisions.md`. Agents follow the recorded default unless a later decision overrides it.
