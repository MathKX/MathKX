# Implementation Plan: Profiles, Recovery, and Persistence

**Branch**: `claude/profiles-plan` (the Spec Kit setup script reports `007-profiles-and-persistence` from the feature directory) | **Date**: 2026-12-05 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/007-profiles-and-persistence/spec.md`

## Summary

F9 adds a profile that keeps a learner's work on the server, with no personal details, as the accepted design and ADRs 0006, 0008, 0009, 0012, and 0013 decide. Four parts:

- **Accounts** (new project `MathKX.Profiles`, EF Core on PostgreSQL):
  - **Identity's core** with the learner ID as the user name. Identity is proven first, as ADR 0012 requires (R1).
  - **Hashing**: PBKDF2-HMAC-SHA512 at OWASP's current 220,000 iterations (R2).
  - **Codes**: ten one-time recovery codes, and six-digit email codes (R3).
  - **Sessions and throttling**: server-side sessions behind a small authentication handler (R4), and failure throttling by ID and by address, held in memory (R5).
- **The record**: the signed-in record lives in tables keyed by the internal ID.
  - Every write carries a write ID applied once (FR-022).
  - Submissions are validated and recorded in one request (FR-023).
  - The question in progress keeps its resume state with a sequence number (FR-024).
  - Guest work is imported as untrusted: the service re-resolves, re-validates, and re-derives it, and merges unfinished work by tested domain rules (R12).
- **The learner app**: one store, as today. A guest's record stays in `mathkx.guest.v1`. A signed-in learner's record is loaded from the service and changed through an ordered write queue, and nothing about the profile is kept in the browser (R10, R11). New screens: setup, sign-in, recovery, settings, and the privacy notice.
- **Operations**:
  - **Migrations** run at start (R6).
  - **Expiry** is enforced when read, and an hourly sweep deletes what has expired (R9).
  - **Email** goes through an EU provider behind an interface (R8).
  - **Bicep** describes the database and Key Vault (R15).
  - **Profiles stay off** until a database and a mailer are configured, so each slice can merge and deploy safely (R6).

Generation, validation, outcome derivation, and the identity rule do not change. The guest experience does not change, apart from the new "Create a profile" and "Sign in".

## Technical Context

**Language/Version**: C# on .NET 10 for the service; TypeScript 5.9 with React 19 for the learner app; Node 22 for tooling

**Primary Dependencies** (new):
- **Service**:
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (Identity's core and stores);
  - `Npgsql.EntityFrameworkCore.PostgreSQL` and `Microsoft.EntityFrameworkCore.Design` (EF Core, migrations).
- **Tests**:
  - `Testcontainers.PostgreSql`;
  - `Microsoft.Extensions.TimeProvider.Testing`.
- **App**: none.

**Storage**: PostgreSQL 17 (Azure Database for PostgreSQL flexible server in Norway East in production; a container locally and in CI). The tables are in [data-model.md](data-model.md). The guest record is unchanged; two small per-browser keys are added (R10).

**Testing**:
- **`MathKX.Profiles.Tests`** (new):
  - **Pure rules**: learner ID, password policy, codes, session lifetime, retention, import merge, and throttle.
  - **Against PostgreSQL in a container**: the Identity proof, the stores, the transactions, and the cascade delete.
- **`MathKX.Api.Tests`**:
  - **Contract tests** for every route in [api.md](contracts/api.md);
  - **SC-002**: rejection tests;
  - **SC-006**: throttle tests with a fake clock;
  - **FR-035**: log-privacy tests;
  - **SC-003, SC-004**: write-ID retry tests and import tests.
- **Web (`npm test`)**:
  - `writesFor` against the reducer, action by action;
  - the queue's order, batching, and retry, and a refused write that does not hold up the rest;
  - resume saves, their order, and a 409 from a second device;
  - sign-out waiting for the queue, and clearing every storage area in every tab;
  - the guest-only "this browser" rule;
  - the new screens' focus and errors;
  - dictionary parity and literals.
- **Playwright**: `e2e/profiles.spec.ts` on the desktop and iPad projects, in both languages, against the service with a database.
- **Not automatable**: SC-009, the three-person observation, recorded as findings ("The setup observation", below).

**Target Platform**: As specs 002 to 006: modern browsers, iPad Safari, and Azure App Service (Linux) in Norway East

**Project Type**: Web application (the existing service and learner app; one deployable)

**Performance Goals**:
- **Saving**: a queued write is sent within 100 ms of the action when online. A draft save follows 1 second after the last keystroke (R11).
- **Loading**: `GET /api/profile/record` answers within 500 ms for a record of 5,000 deliveries on the smallest tier.
- **Sign-in**: one PBKDF2 hash, about 0.1 to 0.3 seconds (R2).

**Constraints**:
- **Data**: no learner ID, email, code, password, or answer in a URL or a log (FR-035).
- **Place**: learner data and backups in Norway East; the email provider within the EU/EEA (ADR 0009, ADR 0013).
- **Guests**: a guest's record is never sent whole, except as an import the learner chooses (FR-027).
- **Ordering**: every write is applied once, in order; results are the service's own.
- **CI**: under 10 minutes (SC-007).

**Scale/Scope**:
- **Load**: one App Service instance, and profiles in the thousands.
- **Size**: about 20 routes, 9 tables, and 5 new screens.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Gate (constitution section) | Evaluation before research | After design |
| --- | --- | --- |
| I Mastery over activity | The record keeps observations; "My work" and the summaries read them unchanged; no new score, percentage, or count of activity | Pass; the record's shape is the guest record's ([data-model.md](data-model.md)) |
| II Mathematics independent of curricula | Profiles carry no grade, school, or curriculum | Pass |
| III Content configures; tested code computes | Results, operands, and reveals come from the domain, never from the app (FR-023, R12); the profile rules are pure, tested C# | Pass; [api.md](contracts/api.md) "Write" |
| IV Reproducibility and honest results | Every delivery keeps definition, version, and seed as indexed columns, with the resolved generator and validator versions (FR-026, ADR 0008); imported results are recomputed | Pass |
| V Help before failure; accommodation is not help | Support events are recorded as today; language, keyboard, and screen reader are never recorded | Pass |
| VI Accessible, bilingual, private | No personal detail; email optional and equal; data in Norway East, email in the EU/EEA; every screen in both languages, by keyboard and screen reader, with 44-pixel targets; a privacy notice | Pass; [app.md](contracts/app.md) |
| VII Calm and credible | Honest loss said at setup and in recovery; no urgency, no nagging, and no "support can find it" | Pass |
| Additional constraints | ASP.NET Core Identity, PostgreSQL on Azure flexible server, App Service in Norway East, an EU/EEA mail provider: as the constitution lists them for profiles | Pass |
| Development workflow and specification rules | Every behaviour tested, against real PostgreSQL where it depends on it; docs change with the code; no ADR changed. One new project (`MathKX.Profiles`), justified below; a new test project beside it | Pass, with the new project justified |

## Project Structure

### Documentation (this feature)

```text
specs/007-profiles-and-persistence/
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R16
├── data-model.md        # Phase 1: tables, pure rules, the record's shape
├── quickstart.md        # Phase 1: run, test, and walk through
├── contracts/
│   ├── api.md           # session, setup, recovery, settings, record, writes, imports, messages
│   └── app.md           # modes, routes, screens, the write queue's visible behaviour, texts
├── checklists/requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/backend/
├── MathKX.Profiles/                                 # NEW: profile rules and storage
│   ├── Rules/LearnerId.cs, PasswordPolicy.cs, RecoveryCodes.cs, EmailCode.cs,
│   │   SessionLifetime.cs, RetentionRules.cs, ImportMerge.cs, FailureThrottle.cs     # pure, no I/O
│   ├── Storage/ProfilesDbContext.cs, Profile.cs, *Row.cs, Migrations/
│   ├── Record/RecordWriter.cs, RecordReader.cs, GuestImporter.cs   # writes, the record, the import (uses MathKX.Domain)
│   ├── Mail/IProfileMailer.cs, ScalewayMailer.cs, OutboxMailer.cs, Templates/
│   ├── Retention/RetentionSweep.cs, RetentionSweeper.cs   # one sweep; the hosted service
│   └── Resources/common-passwords.txt               # SecLists, MIT, filtered (R13)
├── MathKX.Profiles.Tests/                           # NEW: rules, and stores against PostgreSQL
├── MathKX.Api/
│   ├── Program.cs                                   # CHANGED: profiles only when configured (R6)
│   ├── Auth/SessionAuthentication.cs                # NEW (R4)
│   ├── Endpoints/SessionEndpoints.cs, SetupEndpoints.cs, RecoveryEndpoints.cs,
│   │   ProfileSettingsEndpoints.cs, RecordEndpoints.cs                          # NEW
│   └── appsettings.json                             # CHANGED: Identity log level (R14)
├── MathKX.Api.Tests/                                # CHANGED: profile contract, rejection, throttle, log, import tests
└── MathKX.slnx                                      # CHANGED

src/web/
├── src/api/types.ts, client.ts                      # CHANGED: session, setup, recovery, settings, record, writes
├── src/state/store.tsx                              # CHANGED: mode; record from the service; writes to the queue
├── src/state/writes.ts                              # NEW: writesFor(action, before, after) (pure)
├── src/state/queue.ts                               # NEW: ordered write queue with retry and keepalive
├── src/state/storage.ts                             # CHANGED: language and device keys
├── src/state/observations.ts                        # CHANGED: provenance "own" | "guest-import"
├── src/pages/SetupPage.tsx, SignInPage.tsx, RecoverPage.tsx, SettingsPage.tsx, PrivacyPage.tsx   # NEW
├── src/components/ImportPrompt.tsx, AccountBar.tsx  # NEW
├── src/pages/RecordPage.tsx and the "this browser" texts' users                 # CHANGED: guest-only wording
├── src/router.tsx, App.tsx                          # CHANGED: routes, footer link
├── src/i18n/nb.ts, en.ts                            # CHANGED: profile, signIn, recover, settings, privacy, profileErrors
├── tests/writes.test.ts, queue.test.ts, profile-mode.test.tsx, setup.test.tsx, ...   # NEW
└── e2e/profiles.spec.ts                             # NEW

infra/main.bicep                                     # NEW: App Service settings, PostgreSQL, Key Vault (R15)
.github/workflows/build-and-test.yml                 # CHANGED: e2e job gets a PostgreSQL service
docs/architecture/architecture.md                    # CHANGED: the profile store and its boundary
CONTRIBUTING.md                                      # CHANGED: Docker for the profile tests
```

**Structure Decision**: one new project, `MathKX.Profiles`, with its test project. Profiles are not mathematics, so they stay out of `MathKX.Domain`. The service stays one deployable. `MathKX.Profiles` uses `MathKX.Domain` to resolve and validate, so the record and the import share the guest path's code, and nothing is duplicated. The app keeps one store, and only where the record is kept changes.

## Delivery in slices

Each slice is one pull request with its tests, reviewed and merged on its own. Production keeps profiles off until slice 9 (R6).

| # | Slice | Spec | Done when |
| --- | --- | --- | --- |
| 1 | **Foundation and the Identity proof**: `MathKX.Profiles`, EF Core, the first migration (profiles, sessions), Testcontainers in CI, profiles off without a database | R1, R6, R7 | The proof passes in CI against PostgreSQL. The guest API tests and the smoke test are unchanged |
| 2 | **Setup and sign-in**: pending setups, the password policy, recovery codes made at setup, confirm, sessions, sign-in, sign-out, throttling, anti-forgery; screens for setup (steps 1, 2, 4) and sign-in | US1 (without email and import), US2 scenarios 1 to 4 and 7; FR-001 to FR-012 | SC-002 for ID, password, and session; SC-006 |
| 3 | **The signed-in record**: writes, submissions, the record, resume state; the app's profile mode, queue, and guest-only wording | US2 scenarios 5, 6, 8; FR-021 to FR-026 | SC-003; SC-005 |
| 4 | **Guest work**: the import at setup and at sign-in, re-validation, the merge rules, the prompt | US4; FR-027 to FR-030 | SC-004 |
| 5 | **Recovery codes and account safety**: reset by code, new codes, password change, sign out everywhere, the device count | US3 scenarios 1, 5, 6; US5 scenarios 3 to 5; FR-011 to FR-013, FR-016, FR-017 | SC-002 for codes |
| 6 | **Email**: the mailer, verification, change and removal, reset by email code, forgotten ID, the reset notice; setup's step 3 | US1 scenario 6; US3 scenarios 2 to 4; US5 scenarios 1, 2; FR-014, FR-015, FR-018 to FR-020 | SC-002 for email codes |
| 7 | **Deletion, export, retention**: delete with grace, export, the hourly sweep, the inactivity notice | US5 scenarios 6, 7; FR-031 to FR-033 | Retention tests with a fake clock; cascade test |
| 8 | **Privacy and polish**: the privacy notice, the log-privacy test, keyboard and screen-reader passes, `e2e/profiles.spec.ts` in both languages | US6; FR-034 to FR-038 | SC-001 and SC-008 by e2e; the log test |
| 9 | **Production** (the owner's steps): confirm the mail provider's agreement and create its account; deploy `infra/main.bicep`; confirm Always On and the tier; set the Key Vault references; turn profiles on | R8, R9, R15 | Health and a production walkthrough recorded |

**The setup observation**: the spec leaves Draft only after the three-person observation (SC-009; design §11). It was to come before slice 2's screens. On 2026-12-16 the owner approved the prototype's setup, so the screens are built first and the iPad part is held in production; the findings can still change setup's wording. The owner arranges it, since it involves people, and the findings are recorded in `docs/reviews/walkthroughs/`.

The release gates stay as the milestone-two close-out lists them. In particular, the owner's legal check of the privacy notice and of what applies to learners under 13 (DL-042 (8)) comes before release and is not settled by building F9.

## Phase 0: Research

Complete; see [research.md](research.md). No `NEEDS CLARIFICATION` remains. The spec's three facts to confirm are confirmed or handed to the owner:
- **The iteration count**: confirmed at 220,000 (R2).
- **Backup retention**: confirmed at 7 days by default (R9).
- **The email provider**: Scaleway recommended; the owner confirms its agreement before use (R8).

## Phase 1: Design

Complete; see [data-model.md](data-model.md), [contracts/](contracts/), and [quickstart.md](quickstart.md).

## Post-design constitution re-check

Re-evaluated on 2026-12-05 against the data model and contracts: all gates pass (table above). Six points examined:

- **Gate IV and III, imported results**: the import recomputes operands, statuses, codes, and reveals from the identity with the domain's own resolver, validators, and steps (R12). A forged guest record can change only which questions the learner says they answered, never how they went.
- **Gate VI, privacy**:
  - The email exists in one row.
  - Learning rows carry only the internal ID.
  - Network addresses live only in memory.
  - Logs omit learner data, which a test proves (R14).
  - Messages carry only what each needs (ADR 0013).
- **Gate VI, the guest**: profiles off, and guests, behave as today. The new keys hold the language and a checkbox's last value, neither about a profile.
- **ADR 0012's proof**: slice 1 is the proof, and nothing is built on Identity until it passes.
- **ADR 0009, URLs**: routes carry only random delivery and run IDs; everything else is in bodies.
- **DL-042 (8)**: building the notice does not settle the owner's legal check, and the plan says so in slice 9 and the release gates.

## Complexity Tracking

| Addition | Why needed | Simpler alternative rejected because |
| --- | --- | --- |
| A new project, `MathKX.Profiles`, and its test project | Profiles are not mathematics; the constitution keeps the domain free of framework and storage concerns | Putting accounts in `MathKX.Domain` would bring EF Core and Identity into the mathematics; putting them in `MathKX.Api` would leave the pure rules testable only through HTTP |
| A custom session handler instead of Identity's cookie | ADR 0012 requires an opaque token whose hash only is stored | Identity's cookie with a ticket store stores serialized claims keyed by the cookie's value (R4) |
