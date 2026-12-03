# Kanban board

Task details are in `backlog.md`; rules for agents are in `AGENTS.md`. Cards in **Ready** and **Backlog** are in priority order, top first.
Card line format: `- [ID] Title · milestone · deps: … · (owner, date)` (owner and date only while In Progress, Review or Blocked).

WIP limit: In Progress ≤ 3 cards (parallel agents), one card per agent.

## Ready
<!-- Every dependency is in Review or Done. Agents take the top card. -->

## In Progress

## Review
- [AC-07] Real email in development · M1 · deps: AC-02 · (claude-opus-5.5, 2026-10-22)
- [BRD-03] Design refresh and dark theme · M8 · deps: BRD-02 · (claude-opus-5.5, 2026-10-22)
- [BRD-04] Full-width hero and question search · M8 · deps: BRD-03 · (claude-opus-5.5, 2026-10-22)
- [BRD-05] ASCII art landing hero · M8 · deps: BRD-04 · (claude-opus-5.5, 2026-10-22)
- [PAY-04] DOKU client · M3 · deps: PAY-01 · (claude-opus-5.5, 2026-10-23)
- [MEM-04] Flashcards: pick the answer · M2 · deps: MEM-03 · (claude-opus-5.5, 2026-10-24)
- [PAY-12] Checkout that fits the screen · M3 · deps: PAY-03 · (claude-opus-5.5, 2026-10-24)
- [BRD-07] Less scrolling on key pages · M8 · deps: BRD-03 · (claude-opus-5.5, 2026-11-04)
- [BRD-08] Side-by-side sign-up and sign-in · M8 · deps: BRD-07 · (claude-opus-5.5, 2026-11-04)
- [BRD-09] Landing page rebuild and antislop audit fixes · M8 · deps: BRD-08 · (claude-opus-5.5, 2026-11-06)
- [BRD-10] Book-pillar logo · M8 · deps: BRD-09 · (claude-opus-5.5, 2026-11-07)
- [BRD-11] Copy: master questions fast, practise consistently · M8 · deps: BRD-09, PLN-01 · (claude-opus-5.5, 2026-11-09)
- [BRD-12] Landing copy update · M8 · deps: BRD-11 · (claude-sonnet-5.5, 2026-11-16)
- [PLN-01] Exam goal and countdown · M9 · deps: SRS-03, ENT-02 · (claude-opus-5.5, 2026-11-07)
- [PLN-02] Daily plan · M9 · deps: PLN-01 · (claude-opus-5.5, 2026-11-07)
- [PLN-03] Card reviews before the exam date · M9 · deps: PLN-02 · (claude-opus-5.5, 2026-11-07)
- [PLN-04] Mastery and progress per topic · M9 · deps: PLN-02 · (claude-opus-5.5, 2026-11-07)
- [PLN-05] Daily plan reminder · M9 · deps: PLN-02 · (claude-opus-5.5, 2026-11-07)
- [PLN-06] Scheduled simulations · M9 · deps: PLN-02 (subtest scores need TRY-02) · (claude-opus-5.5, 2026-11-07)
- [ADM-T8] Question origin and source link · M2 · deps: ADM-T7 · (claude-opus-5.5, 2026-11-08)
- [TRY-02] Subtest scoring (TWK/TIU/TKP) · M8 · deps: TRY-01 · (claude-opus-5.5, 2026-11-09) · Built as CPNS-03 with the KepmenPAN-RB 321/2024 rules (D-130, Assumed); the owner confirms or gives the 2026 rules.
- [CPNS-01] Upcoming tests · M10 · deps: CAT-01 · (claude-opus-5.5, 2026-11-09)
- [CPNS-02] Test page with its package · M10 · deps: CPNS-01, CAT-02, PLN-01 · (claude-opus-5.5, 2026-11-09)
- [CPNS-03] SKD scoring · M10 · deps: TRY-01 · (claude-opus-5.5, 2026-11-09)
- [CPNS-04] SKD tryout composition · M10 · deps: CPNS-03 · (claude-opus-5.5, 2026-11-09)
- [CPNS-05] Session analysis · M10 · deps: SES-07, MEM-01 · (claude-opus-5.5, 2026-11-09)
- [CPNS-06] CPNS 2026 package content · M10 · deps: CPNS-03, ADM-T8 · (claude-opus-5.5, 2026-11-09)
- [GST-01] One guest trial, then register · M11 · deps: ENT-02, SES-01 · (claude-opus-5.5, 2026-11-13)
- [GST-02] Guest trial result and carrying it over · M11 · deps: GST-01, SHR-04, MEM-01 · (claude-opus-5.5, 2026-11-13)
- [ANL-01] Learning analysis page · M11 · deps: GST-02, PLN-01, CPNS-03 · (claude-opus-5.5, 2026-11-13)
- [ANL-02] Analysis on the goal page · M11 · deps: ANL-01, PLN-04 · (claude-opus-5.5, 2026-11-13)
- [SES-12] Section and topic on each question · M11 · deps: SES-03, SES-08, TRY-01, MEM-03, CPNS-03 · (claude-opus-5.5, 2026-11-14)
- [FIX-02] Guests can't retake · M11 · deps: SES-09, GST-01 · (claude-opus-5.5, 2026-11-14)
- [FIX-03] Counts missing from localized labels · M11 · deps: SES-08, SES-10, GAM-01 · (claude-opus-5.5, 2026-11-14)
- [SES-13] Correct answers in the review · M11 · deps: SES-08 · (claude-opus-5.5, 2026-11-14)
- [DIF-01] Measured difficulty on each question · M11 · deps: SES-06, SES-12 · (claude-opus-5.5, 2026-11-14)
- [PAY-13] Subscription prices and the device limit · M11 · deps: PAY-02, PAY-03, PAY-06, CAT-03 · (claude-opus-5.5, 2026-11-14)
- [CPNS-07] CPNS package update with 10 tryout sets · M11 · deps: CPNS-04, CPNS-06 · (claude-opus-5.5, 2026-11-14)
- [FIX-04] Latihan shows each answer in the CPNS package · M11 · deps: SES-05, CPNS-06 · (claude-opus-5.5, 2026-11-14)
- [CF-01] SQLite database and jobs without Hangfire · M12 · deps: none · (claude-opus-5.5, 2026-12-04)
- [CF-02] Cloudflare D1 through the Worker's gateway · M12 · deps: CF-01 · (claude-opus-5.5, 2026-12-04)
- [CF-03] Worker, container and deploys · M12 · deps: CF-02 · (claude-opus-5.5, 2026-12-04) · The first real deploy is the owner's step (docs/deployment.md); loading the CPNS package into production D1 needs the owner's choice (docs/deployment.md, section 7).

## Blocked
<!-- Add the reason and what is needed from the owner. -->
- [AC-05] Legal pages · M1 · deps: F-06, AC-01 · (claude-opus-5.5, 2026-10-19) · Needs from the owner: the Terms of Service and Privacy Policy text (Indonesian and English), the business name and contact to show in them, and confirmation that the "proposed" refund policy in the stories doc is final. The stories doc has no Terms or Privacy text, and legal text must not be guessed.
- [PAY-09] Refund requests · M3 · deps: PAY-06 · (claude-opus-5.5, 2026-10-19) · Needs from the owner: confirmation that the "proposed" refund policy in the stories doc is final (windows, the 20% usage rule, one first-payment refund per account, the review rules), ideally as part of the AC-05 legal text. Payment rules must not be guessed. PAY-04 (DOKU refunds) is also still blocked.
- [OPS-02] Production deployment · M4 · deps: F-08, PAY-04 · (claude-opus-5.5, 2026-10-20) · Superseded by CF-01 to CF-03 (D-145: Cloudflare instead of a VPS); close it when CF-03 is done.
- [BRD-13] Rebrand to Pilar Pintar · M8 · deps: none · (claude-opus-5.5, 2026-12-04) · Needs from the owner: the exact spelling (PilarPintar, Pilar Pintar or Pilarpintar), the domain bought, the Instagram handle and support email, and whether the legal pages name a business.
- [PAY-11] Manual transfer confirmed on WhatsApp · M3 · deps: PAY-04, PAY-10 · (claude-opus-5.5, 2026-10-23) · Needs from the owner: the bank, account number and account name to show, the WhatsApp number for confirmations, the transfer time limit, whether amounts get a unique code, and who may confirm. Payment rules must not be guessed.

## Done
- [F-01] Solution skeleton · M1 · deps: none
- [F-06] Localization and Rupiah · M1 · deps: F-01
- [F-02] Database and dev infrastructure · M1 · deps: F-01
- [F-03] Content and access schema · M1 · deps: F-02
- [F-04] Session and memorization schema · M1 · deps: F-03
- [F-05] Test infrastructure · M1 · deps: F-03
- [F-07] Seed data · M1 · deps: F-03
- [AC-01] Register and sign in with email · M1 · deps: F-03, F-06
- [ENT-01] EntitlementPolicy (domain) · M1 · deps: F-03
- [F-08] CI pipeline · M1 · deps: F-05
- [AC-06] Authorization policies · M1 · deps: AC-01
- [ADM-T1] Admin shell, subjects and topics · M1 · deps: AC-06, F-03
- [ADM-T2] Question editor · M1 · deps: ADM-T1
- [ADM-T3] Exam editor · M1 · deps: ADM-T2
- [ADM-T4] Exam question picker and trial set · M1 · deps: ADM-T3
- [ADM-T5] Rule presets · M1 · deps: ADM-T1
- [ADM-T6] Publish and unpublish · M1 · deps: ADM-T4
- [ENT-02] Entitlement query and guard · M1 · deps: ENT-01, AC-01
- [CAT-01] Exam catalog · M1 · deps: ADM-T6, F-06
- [CAT-02] Exam detail with access CTA · M1 · deps: CAT-01, ENT-02
- [ENT-03] Admin grants, extends and ends access · M1 · deps: ENT-02, AC-06
- [SES-01] Start attempt service · M1 · deps: ENT-02, F-04
- [ENT-04] My access page · M1 · deps: ENT-02
- [AC-02] Email confirmation and password reset · M1 · deps: AC-01
- [AC-04] Profile, password and role · M1 · deps: AC-01
- [AC-03] Google sign-in · M1 · deps: AC-01
- [MEM-02] Sm2Scheduler (domain) · M2 · deps: F-04
- [ADM-T7] Bulk question import · M2 · deps: ADM-T2
- [PAY-01] Payment schema and gateway abstraction · M3 · deps: F-03
- [PAY-02] Plans and prices admin · M3 · deps: ADM-T1, F-07
- [USR-01] User search · M4 · deps: AC-06
- [SES-02] Session setup page · M1 · deps: SES-01
- [SES-03] Quiz player · M1 · deps: SES-01
- [CAT-03] Pricing comparison · M3 · deps: PAY-02
- [PAY-03] Checkout · M3 · deps: PAY-01, PAY-02, CAT-02, AC-02
- [OWN-01] Plan limits admin · M5 · deps: PAY-02
- [USR-02] Create user · M4 · deps: USR-01, AC-02
- [USR-03] Deactivate and reactivate · M4 · deps: USR-01
- [SES-04] Autosave and resume · M1 · deps: SES-03
- [OPS-01] Performance budget · M4 · deps: SES-03, CAT-01
- [PAY-06] Webhook processing and fulfillment · M3 · deps: PAY-01, PAY-03
- [PAY-05] Payment instructions and pending payments · M3 · deps: PAY-03, PAY-01
- [OWN-02] AllowancePolicy · M5 · deps: OWN-01, ENT-02
- [SES-06] Submit, scoring and timeout · M1 · deps: SES-04
- [SES-05] Practice-mode feedback and hints · M1 · deps: SES-04
- [PAY-07] Receipt email · M3 · deps: PAY-06, AC-02
- [PAY-10] Admin transactions · M3 · deps: PAY-06
- [OWN-03] Own question editor · M5 · deps: OWN-02, ADM-T2
- [OWN-05] Allowance widget · M5 · deps: OWN-02
- [SES-07] Result page and trial CTA · M1 · deps: SES-06
- [SES-08] Answer review · M1 · deps: SES-06
- [SES-10] Session history · M2 · deps: SES-06
- [MEM-01] Wrong answers become review cards · M2 · deps: SES-06
- [PAY-08] Expiry jobs and reminders · M3 · deps: PAY-06, PAY-07
- [OWN-04] Own exam · M5 · deps: OWN-03
- [SES-09] Retake wrong answers · M2 · deps: SES-08
- [SES-11] Report a question and admin queue · M2 · deps: SES-08, ADM-T2
- [MEM-03] Flashcard mode · M2 · deps: MEM-01, MEM-02, ENT-02
- [OWN-06] Private mixed practice set · M5 · deps: OWN-04, SES-01
- [SHR-01] Share, stop sharing and reset link · M6 · deps: OWN-04
- [SRS-01] Own questions in review · M7 · deps: MEM-03, OWN-03
- [SRS-02] Scheduled reviews · M7 · deps: MEM-02, MEM-03
- [SHR-02] Report shared exam and admin takedown · M6 · deps: SHR-01, SES-11
- [SRS-03] Daily due list · M7 · deps: SRS-02
- [SHR-03] Guest takes a shared exam · M6 · deps: SHR-02, SES-03
- [SHR-04] Shared result and register invitation · M6 · deps: SHR-03
- [SHR-05] Enable sharing · M6 · deps: SHR-01, SHR-02, SHR-03, SHR-04
- [BRD-01] Rebrand to LatihanSoal and blue redesign · M8 · deps: SHR-05
- [GAM-01] Leaderboards, teacher classes and learning journey · M8 · deps: SES-07, OWN-04, MEM-03
- [DRL-01] Daily drill with points and streak · M8 · deps: SRS-03, SES-06
- [TRY-01] CAT tryout screen · M8 · deps: SES-06, SES-07
- [DRL-02] Leaderboard management: weekly reset and badges per exam · M8 · deps: DRL-01
- [BRD-02] Pillar logo · M8 · deps: BRD-01

## Backlog

### M1 Access to owner content (Release 1, priority)

**M1 exit check**: An admin creates and publishes a paid exam and a free exam. A guest finds the paid exam in the catalog, takes the 30-question trial with explanations and sees the buy CTA. A registered user takes the free exam. The admin grants the paid exam to that user, who then takes the full exam in Simulation mode; it auto-submits at the time limit.

### M2 Learning loop (Release 1)

### M3 Payments (Release 1)

### M4 Admin ops and launch (Release 1)

**Release 1 exit check**: In the DOKU sandbox, a guest completes trial → register → QRIS payment → full exam → review → flashcards. The receipt email arrives. A refund within 7 days is auto-approved and access ends.

### M5 Own content (Release 2)

### M6 Sharing (Release 2)

### M7 Spaced repetition (Release 2)

**Release 2 exit check**: A free learner writes 50 questions, builds 1 exam and shares it. A guest takes it by entering a name, sees the explanations and is invited to register. The admin takes the exam down and the link stops working. The daily due list shows wrong answers scheduled by SM-2.

### M8 Exam positioning (Release 2+)

### M9 Study plan to exam day (Release 2+)
