# Tasks: Profiles, Recovery, and Persistence

**Input**: Design documents from `specs/007-profiles-and-persistence/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: Included. SC-007 requires an automated test in CI for every requirement, against PostgreSQL where the behaviour depends on it (ADR 0008), and the constitution requires behaviour to ship with tests. Write each test before the code it covers, and confirm it fails first. The test suites are:
- **Profile rules and stores**: xUnit in the new `src/backend/MathKX.Profiles.Tests/`, with PostgreSQL 17 from Testcontainers (R7).
- **The service**: xUnit with `WebApplicationFactory` in `src/backend/MathKX.Api.Tests/`.
- **Web**: vitest under `src/web/tests/`.
- **End to end**: Playwright under `src/web/e2e/`.

**Organization**: one phase per slice of plan.md, "Delivery in slices". Each phase is one pull request, reviewed and merged on its own. Within a phase, tasks carry the user story they serve. Slices 2, 5, and 6 serve more than one story, and slice 8 serves all of them.

**Deployment**: every push to `main` deploys to production. Profiles stay off there until slice 9, because production has no `ConnectionStrings:Profiles` (R6). So every slice can merge alone: with profiles off, the service and the app behave exactly as today, which the unchanged guest tests prove in each slice. Inside a development or CI environment with a database, a slice may be incomplete in ways the next one finishes. Each phase says how.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: Which user story the task belongs to (US1–US6)
- Every task names the exact file(s) it touches

## Path Conventions

The service under `src/backend/` (solution `MathKX.slnx`), with the new projects `MathKX.Profiles` and `MathKX.Profiles.Tests`; the learner app under `src/web/`; infrastructure under `infra/`. Short paths below: `Profiles/` is `src/backend/MathKX.Profiles/`, `Profiles.Tests/` is `src/backend/MathKX.Profiles.Tests/`, `Api/` is `src/backend/MathKX.Api/`, and `Api.Tests/` is `src/backend/MathKX.Api.Tests/`. Contract references are to `specs/007-profiles-and-persistence/contracts/`.

---

## Phase 1: Slice 1, Foundation and the Identity proof (Setup and Foundational)

**Purpose**: The new projects, the database, and the proof that ADR 0012 requires before anything is built on Identity. Nothing a learner sees changes.

**⚠️ CRITICAL**: If the Identity proof (T007) fails, stop. A new ADR must replace the framework before any later phase (R1).

**Done when**: the proof passes in CI against PostgreSQL, and the guest API tests and the publish smoke test are unchanged.

- [x] T001 Create the projects:
  - `src/backend/MathKX.Profiles/MathKX.Profiles.csproj`, targeting the same framework as `MathKX.Domain`, referencing `MathKX.Domain`, with `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL`, and `Microsoft.EntityFrameworkCore.Design` (private assets).
  - `src/backend/MathKX.Profiles.Tests/MathKX.Profiles.Tests.csproj`, as `MathKX.Domain.Tests` is set up, with `Testcontainers.PostgreSql` and `Microsoft.Extensions.TimeProvider.Testing`.
  - Add both to `src/backend/MathKX.slnx`. Reference `MathKX.Profiles` from `Api/MathKX.Api.csproj`, and add `Testcontainers.PostgreSql` and `Microsoft.Extensions.TimeProvider.Testing` to `Api.Tests/MathKX.Api.Tests.csproj`.
- [x] T002 [P] Add `Profiles.Tests/PostgresFixture.cs`: one `postgres:17` container per test assembly, started once through a static `Lazy<Task<PostgreSqlContainer>>`, because the repository's xUnit 2.9 has no assembly fixtures (Testcontainers' Ryuk removes the container after the run). Add a helper that creates a fresh database per test class and applies the migrations, so classes run in parallel (R7). `Api.Tests/ProfilesApiFactory.cs` (T011) uses the same pattern. If Docker is not available, the fixture fails with "These tests need Docker for PostgreSQL (ADR 0008). See CONTRIBUTING.md."
- [x] T003 [P] Add `Profiles.Tests/Rules/LearnerIdTests.cs` (R13, FR-001):
  - **Generation**: `MKX-` and 8 characters, all from `23456789ABCDEFGHJKMNPQRSTUVWXYZ`; 10,000 draws use every symbol.
  - **Parsing**: `mkx-7k3p9qxd`, `MKX 7K3P 9QXD`, `MKX7K3P9QXD`, and the prototype's `MKX-7K3P-9QXD` all normalize to `MKX7K3P9QXD`; a wrong length, a `0`, `O`, `1`, `I`, or `L`, or another prefix is refused.
  - **Display**: `MKX-7K3P9QXD`.
- [x] T004 Add `Profiles/Rules/LearnerId.cs`: `New()`, drawing each symbol with `RandomNumberGenerator.GetInt32(31)`; `TryParse(string, out LearnerId)`; `Normalized`; and `Display`. No I/O.
- [x] T005 Add the storage, as data-model.md "Accounts" shows it:
  - `Profiles/Storage/Profile.cs`: `IdentityUser<Guid>` plus `VerifiedEmail`, `PendingEmail`, `PendingEmailSince`, `CreatedAt`, `LastSignInAt`, `DeletionRequestedAt`, and `InactivityNoticeSentAt`.
  - `Profiles/Storage/SessionRow.cs`: `Id`, `ProfileId`, `TokenHash` (unique), `Kept`, `CreatedAt`, `LastUsedAt`.
  - `Profiles/Storage/ProfilesDbContext.cs`: an `IdentityUserContext<Profile, Guid>` with snake-case names, the user table named `profiles`, and every row under a profile deleted with it by cascade (FR-036).
- [x] T006 Generate the first migration in `Profiles/Storage/Migrations/` with `dotnet ef migrations add Initial` (profiles, Identity's user tables, and sessions). Check the generated SQL: snake case, the unique index on `normalized_user_name`, and the cascade.
- [x] T007 Add `Profiles.Tests/IdentityProofTests.cs` with `[Trait("Category", "IdentityProof")]`, against PostgreSQL through `UserManager<Profile>` (R1):
  - create a profile with a learner ID as the user name and no email;
  - check its password;
  - find it by `FindByNameAsync` with the ID in another form, such as `mkx 7k3p 9qxd` for `MKX-7K3P9QXD`, which needs T008's normalizer;
  - update its security stamp;
  - accept `plumtreeriver`, a lower-case password with no digit, capital, or symbol (FR-002), which T015 checks is not on the common-password list;
  - and show that no email column was written.
- [x] T008 Add `Profiles/ProfilesSetup.cs` with `AddProfiles(this IServiceCollection, string connectionString)` (R1, R2):
  - `AddIdentityCore<Profile>()` with its EF Core stores;
  - `User.RequireUniqueEmail = false`, `User.AllowedUserNameCharacters` set to the learner-ID alphabet and `-`, and `Lockout.AllowedForNewUsers = false`;
  - `Password.RequireDigit`, `RequireLowercase`, `RequireUppercase`, and `RequireNonAlphanumeric` false, `RequiredLength` 8, and `RequiredUniqueChars` 1;
  - `PasswordHasherOptions.IterationCount = 220_000`;
  - `Profiles/Rules/LearnerIdLookupNormalizer.cs`, an `ILookupNormalizer` whose `NormalizeName` returns `LearnerId.Normalized` for anything `LearnerId.TryParse` accepts, so creation and every lookup use the canonical form. Identity's default only upper-cases, and would not match an ID typed with spaces or another hyphen;
  - `TimeProvider.System`, unless a test has registered another.
- [x] T009 [P] Add `Api.Tests/ProfilesOffTests.cs`: without `ConnectionStrings:Profiles`, `GET /api/session` answers `{ profiles: "unavailable", signedIn: false }`, and `POST /api/setups`, `POST /api/session`, `GET /api/profile/record`, and `POST /api/recovery/code` answer 404. The existing contract tests run unchanged in the same assembly.
- [x] T010 Change `Api/Program.cs` and add `Api/Endpoints/SessionEndpoints.cs` (R6):
  - When `ConnectionStrings:Profiles` is set: call `AddProfiles`, then `MigrateAsync()` on `ProfilesDbContext` before the app starts listening, and map the profile routes.
  - Otherwise: map only `GET /api/session`, answering `profiles: "unavailable"`.
  - Set `Microsoft.AspNetCore.Identity` to `Warning` in `Api/appsettings.json` (R14).
- [x] T011 Add `Api.Tests/ProfilesApiFactory.cs`: a `WebApplicationFactory<Program>` that sets the connection string to a fresh database in the shared container, registers a `FakeTimeProvider`, and exposes a helper to read rows through `ProfilesDbContext`. Later phases add the outbox mailer to it.
- [x] T012 [P] Update `CONTRIBUTING.md`: Docker runs the profile tests (ADR 0008); the local database and the user secret, as quickstart.md shows them, with the port bound to `127.0.0.1`. Update `docs/architecture/architecture.md`: the profile store, `MathKX.Profiles`, and the boundary that keeps it out of `MathKX.Domain`.
- [x] T013 Run `.github/workflows/build-and-test.yml` on the pull request and record the backend job's time in the pull request. The job needs no change, because GitHub's Ubuntu runners have Docker. CI must stay under 10 minutes (SC-007).

**Checkpoint**: the proof passes in CI. With profiles off, every existing test passes unchanged.

---

## The setup observation (SC-009)

**Purpose**: the spec leaves Draft only after this, and its findings can change setup's wording (plan.md, "The setup observation").

**No longer a gate for the screens** (owner, 2026-12-16): the owner went through the prototype's setup and approved it, so the screens are built before the observation. The iPad part is held in production, once profiles are on (T103). None of the three is held yet.

- [ ] T014 [US1] Prepare, then run, the observation:
  - **Prepare**: the prototype's setup in `Prototype/mathkx-designsystemet/src/pages/Profile.jsx` offers the ID reminder (`IdBox`) but no recovery codes. Add a step after it that shows ten mock codes, "Download recovery codes" (a text file), and the warning that the ID and one code are enough to take over the profile (FR-004), in both languages.
  - **Owner's step**: three people (one learner of the target age, one adult, and one on an iPad) complete setup on that prototype, with recovery codes offered (design §11). Afterwards each says where they saved the ID, whether they kept the codes, and what happens if they lose both. Record findings, not scores, in `docs/reviews/walkthroughs/` as a new dated file. Change the wording of User Story 1 in `specs/007-profiles-and-persistence/spec.md` if the findings call for it, and set its status from Draft to Accepted.

---

## Phase 2: Slice 2, Setup and sign-in (US1 without email and import, US2 scenarios 1 to 4 and 7)

**Goal**: a guest creates a profile without email, signs out, and signs in again. Failed sign-ins are slowed, and sessions expire as FR-009 says.

**Independent test**: create a profile, sign out, sign in with the ID in another form, and fail five times to see the wait.

**Incomplete until later slices**: the signed-in record is empty and in memory only until slice 3; confirming setup takes the guest record from slice 4 on, and setup has no step 3 until slice 6. The setup screens (T024, T041) came after slice 8, all four steps at once, with T079 and T085.

**Done when**: SC-002 for the ID, password, and session, and SC-006.

### Tests

- [x] T015 [P] Add `Profiles.Tests/Rules/PasswordPolicyTests.cs`: 7 characters gives `too-short`; a listed password in any case, such as `abcdefgh` or `PASSWORD1`, gives `too-common`; `plumtreeriver` (asserted absent from the list) and a 20-character phrase with spaces pass; and, through `UserManager<Profile>`, `CreateAsync` refuses a listed password with the same code (FR-002).
- [x] T016 [P] Add `Profiles.Tests/Rules/RecoveryCodesTests.cs` (R3, FR-013): a set has ten distinct codes shaped `XXXXX-XXXXX` from the learner-ID alphabet; input is normalized (case, spaces, hyphen); each digest is PBKDF2-HMAC-SHA512 at 220,000 iterations with the set's salt; a match returns its slot; a used slot never matches; and a code from another set never matches.
- [x] T017 [P] Add `Profiles.Tests/Rules/SessionLifetimeTests.cs` with a `FakeTimeProvider` (R4, FR-009): a session that is not kept ends after 30 minutes idle; a kept one ends after 30 days idle or 90 days from creation, whichever is first; the cookie's `Max-Age` for each; and `last_used_at` is due for an update only after a minute.
- [x] T018 [P] Add `Profiles.Tests/Rules/FailureThrottleTests.cs` with a `FakeTimeProvider` (R5): 5 failures on one ID in 15 minutes refuse further tries until 60 seconds after the last failure; 20 failures from one address do the same; a success is never counted; and windows slide.
- [x] T019 [P] [US1] Add `Api.Tests/SetupContractTests.cs` for contracts/api.md "Setup":
  - `POST /api/setups` returns `{ offer, learnerId }` and leaves `pending_setups` empty (US1, scenario 2).
  - A refused password returns 400 `too-short` or `too-common`, and the table is still empty. An accepted one returns 201 with a `setupToken` and ten codes, and one row exists.
  - An offer older than an hour returns 404 `setup-expired`. An offer whose ID was taken meanwhile returns 409 `id-taken` with a new offer.
  - Confirming creates the profile, ten `recovery_codes` rows, and a session, sets `__Host-mkx-session` (`Secure`, `HttpOnly`, `SameSite=Lax`, `Path=/`, and `Max-Age` only when kept), and deletes the pending row.
  - A confirm that fails part-way (a test hook that throws after the profile insert) leaves no profile, no codes, and no session (FR-003).
  - A setup older than 24 hours cannot be confirmed, and its ID cannot be signed in to (US1, scenario 3).
- [x] T020 [P] [US2] Add `Api.Tests/SessionContractTests.cs` for contracts/api.md "Session" and "General rules":
  - `GET /api/session` signed out and signed in; `POST /api/session` with `keep` true and false; and an ID in another accepted form signs in.
  - A wrong ID and a wrong password both give 401 `no-match` with the same body, and a wrong ID still runs one password hash (FR-006).
  - `DELETE /api/session` deletes the row and expires the cookie (FR-010).
  - A state-changing request without `X-MathKX-CSRF` gives 400 `csrf`. A token fetched while signed out fails after sign-in, and one fetched again succeeds (R4).
  - A sign-in updates `last_sign_in_at` and clears `inactivity_notice_sent_at`.
  - With profiles on, a guest's `POST /api/validations` sets no cookie and writes no row (FR-027).
- [x] T021 [P] [US2] Add `Api.Tests/RejectionTests.cs` (SC-002, first part): an ID alone, a wrong password, a pending setup's ID, a deleted session's cookie, and a cookie past its idle limit on the fake clock are all refused.
- [x] T022 [P] [US2] Add `Api.Tests/ThrottleTests.cs` (SC-006, FR-007): 100 tries on one ID with `X-Forwarded-For` varying, and 100 tries from one address across 100 IDs, are answered 429 `too-many-tries` after the limits. After the wait on the fake clock, the right password signs in. No address appears in any table.
- [x] T023 [P] [US1] Extend `src/web/tests/fakeApi.ts` with `getSession`, `startSetup`, `setPassword`, `confirmSetup`, `signIn`, and `signOut`, each logged like the other calls, and `FakeOptions` for profiles `"unavailable"`, a signed-in learner, a refused password, `id-taken`, `no-match`, and `too-many-tries`.
- [x] T024 [P] [US1] Add `src/web/tests/setup.test.tsx` (contracts/app.md "Setup"):
  - Step 1 shows the ID, "The ID is not secret…", and the rules before the field. A refused password shows its rule as the field's error and moves focus there. On `id-taken`, the new ID replaces the old, and a live region says so.
  - Step 2: "Download the ID reminder" makes `mathkx-id.txt` with the ID and the sign-in address and no password. "Download recovery codes" makes `mathkx-recovery-codes.txt` with the warning (FR-004). The honest sentence is shown (FR-005). "Continue" needs "I have saved my ID". "Keep me signed in" is unchecked unless `mathkx.device.v1` says otherwise.
  - After confirming, the app fetches `GET /api/session` before sending anything else, and step 4 offers "Go to My work" and "Practise".
  - A language switch keeps the step, the ID, and the typed password. Focus moves to each step's heading.
- [x] T025 [P] [US2] Add `src/web/tests/sign-in.test.tsx`: `no-match` shows "That ID and password don't match." for both cases; `too-many-tries` shows its sentence; "Keep me signed in" follows `mathkx.device.v1` and saves the last choice there; with profiles `"unavailable"`, neither "Create a profile" nor "Sign in" is rendered anywhere.
- [x] T026 [P] [US2] Extend `src/web/tests/storage.test.ts`: `mathkx.language.v1` takes the guest record's language once on first load; `mathkx.device.v1` is `{ keepSignedIn: false }` when absent; and neither key holds anything about a profile.

### Implementation

- [x] T027 [P] Add `Profiles/Resources/common-passwords.txt` as an embedded resource: the 10,000 most common passwords from SecLists, keeping those of 8 or more characters, with a header naming the source file, its commit, and the MIT licence (R13).
- [x] T028 Add `Profiles/Rules/PasswordPolicy.cs` (returns `null`, `too-short`, or `too-common`) and `Profiles/Rules/PasswordPolicyValidator.cs` (an `IPasswordValidator<Profile>` that wraps it), and register the validator in `AddProfiles`.
- [x] T029 [P] Add `Profiles/Rules/RecoveryCodes.cs`: `NewSet()` returns the ten codes and the salt and digests; `Normalize`; and `Match(input, salt, unusedDigests)` with `CryptographicOperations.FixedTimeEquals`.
- [x] T030 [P] Add `Profiles/Rules/SessionLifetime.cs`: `IsAlive(row, now)`, `MaxAge(row, now)`, and `TouchDue(row, now)`.
- [x] T031 [P] Add `Profiles/Rules/FailureThrottle.cs`: an in-memory sliding window keyed by normalized ID and by address, reading `TimeProvider`, with `IsBlocked(id, address)` and `RecordFailure(id, address)`. Register it as a singleton.
- [x] T032 Add `Profiles/Storage/PendingSetupRow.cs` and `Profiles/Storage/RecoveryCodeRow.cs` as data-model.md shows them, and the migration `AddSetupsAndRecoveryCodes` in `Profiles/Storage/Migrations/`.
- [x] T033 [US2] Add `Profiles/Sessions/SessionStore.cs`: create a session (32 random bytes, base64url, storing only the SHA-256), find by token, touch at most once a minute, delete one, delete all, and delete all but one. Add `Api/Auth/SessionAuthentication.cs`, an endpoint filter that only the routes marked `UsesSession()` run: reads `__Host-mkx-session`, ends an expired session, and sets a principal with the internal ID only. It is a filter, not an authentication scheme, because a registered scheme makes ASP.NET Core authenticate every request, guest routes and the app shell included. The touch is one conditional update, so overlapping requests write it once.
- [x] T034 [US2] Add anti-forgery and forwarded headers in `Api/Program.cs` (FR-008): `AddAntiforgery` with header `X-MathKX-CSRF`; `Api/Auth/RequireCsrf.cs`, an endpoint filter on every state-changing profile, session, setup, and recovery route that answers 400 `csrf` and requires the header even when a form field holds the token; and `ForwardedHeaders` for `X-Forwarded-For` and `X-Forwarded-Proto`, read only when `Proxy:TrustForwardedHeaders` is true, because elsewhere the client writes them. Guest routes are unchanged.
- [x] T035 [US1] Add `Profiles/Setup/SetupOffers.cs` (a Data Protection offer holding the normalized ID, valid an hour; the time it was made is in the protected payload and read from `TimeProvider`, because an `ITimeLimitedDataProtector` reads its own clock, which a test cannot move) and `Profiles/Setup/SetupService.cs`:
  - `Offer()` draws an ID free in both tables and stores nothing;
  - `AcceptPassword(offer, password)` checks the policy, hashes, makes the codes, and inserts the pending setup, or returns `id-taken` with a new offer;
  - `Confirm(token, keep)` creates the profile, the code rows, and the session, and deletes the pending row, in one transaction.
- [x] T036 [US1] Add `Api/Endpoints/SetupEndpoints.cs` for the three setup routes, with the limit of 20 offers an hour per address, and add their DTOs to `Api/Dto/Dtos.cs`.
- [x] T037 [US2] Complete `Api/Endpoints/SessionEndpoints.cs`: `GET` returns the mode, the learner ID when signed in, `kept`, and a fresh antiforgery token; `POST` signs in through the throttle, with a fixed dummy hash for an unknown ID, sets the cookie, updates `last_sign_in_at`, clears `inactivity_notice_sent_at` (contracts/api.md), and rehashes when Identity asks; `DELETE` signs out.
- [x] T038 [P] [US2] Add the session and setup calls to `src/web/src/api/types.ts` and `src/web/src/api/client.ts`. Every state-changing call sends `X-MathKX-CSRF`, and `refreshSession()` fetches a new token after a sign-in, a confirmation, a sign-out, or a 401.
- [x] T039 [P] [US2] Change `src/web/src/state/storage.ts`: add `mathkx.language.v1` and `mathkx.device.v1`, and read the guest record's language once as the starting value (R10).
- [x] T040 [US2] Change `src/web/src/state/store.tsx`: a `mode` of `unavailable`, `guest`, or `profile`, set from `GET /api/session` before the record loads. In profile mode the record is held in memory only and never saved to browser storage; until slice 3 it starts empty. *Built with a fourth mode, `pending`, until the session answers: no page shows and nothing is saved meanwhile, so a signed-in learner's work never reaches the guest record.*
- [x] T041 [US1] Add `src/web/src/pages/SetupPage.tsx` with steps 1, 2, and 4 as contracts/app.md shows them; the step is component state, not part of the route. *Also the guest work from T066: step 1 says how much will be added, the confirm sends it, and success removes it from the browser; T024 tests this.* *Also "Create a new profile" on the recovery page, after "I have neither" (T073), and the link to the privacy notice in step 1 (T095).*
- [x] T042 [US2] Add `src/web/src/pages/SignInPage.tsx`, and `src/web/src/components/AccountBar.tsx` in the app bar of `src/web/src/App.tsx`: "Create a profile" and "Sign in" for a guest, and "Signed in as MKX-…" and "Sign out" for a profile, never on a page whose URL can be shared. Add `/profile/new` and `/sign-in` to `src/web/src/router.tsx`. *"I forgot my password" comes with recovery (slice 5).*
- [x] T043 [P] [US1] Add the `profile`, `signIn`, and `profileErrors` sections to `src/web/src/i18n/en.ts` and `src/web/src/i18n/nb.ts`, with one error text for each of `too-short`, `too-common`, `no-match`, `too-many-tries`, `setup-expired`, `id-taken`, `csrf`, and `signed-out`. Run `src/web/tests/dictionaries.test.ts` and `src/web/tests/literals.test.ts`. *Setup's step texts are the `setup` section, from T041.*

**Checkpoint**: with a local database, a profile can be created and signed in to. With profiles off, the app shows no profile controls.

---

## Phase 3: Slice 3, The signed-in record (US2 scenarios 5, 6, and 8)

**Goal**: everything a signed-in learner does is saved to the profile as it happens, the draft survives a reload, and the same work appears on a second device.

**Independent test**: as spec.md User Story 2's independent test.

**Done when**: SC-003 and SC-005.

### Tests

- [x] T044 [P] [US2] Add `Profiles.Tests/Record/RecordWriterTests.cs` against PostgreSQL:
  - A write whose ID was applied returns its earlier success and changes nothing (FR-022).
  - A `delivery` write resolves its identity with `InstanceResolver` and stores the resolved operands and versions, not the sent ones. One that does not resolve refuses the batch with `unresolvable`, naming that write, and applies nothing.
  - An `event` write appends in order, with `reveals` the service's own (R12). A second genuine help event with its own write ID is stored as a second event (US2, scenario 6).
  - A `check-run` write ends an unfinished run of the same skill in the same transaction. A `check-run-change` never moves `switchAt` once set.
  - A `lesson-view` row's ID is its write ID.
  - Delivery, run, and write IDs of the form `1733400000000-9f3a2c` are stored as they are.
- [x] T045 [P] [US2] Add `Profiles.Tests/Record/ResumeStateTests.cs` (R11, FR-024): a save with `baseSeq` equal to the stored number is kept and stored as that number plus one; any other `baseSeq` is refused with the stored number; an outcome or result field in the state is dropped; a finished-session entry's `events` is the service's own count from the first save of that finish; and the record returns `shownResult` as the stored `ValidationResponse`, `values` included, for a submission and for input guidance.
- [x] T046 [P] [US2] Add `Api.Tests/RecordContractTests.cs` for contracts/api.md "The record":
  - `GET /api/profile/record` has the guest record's shape, with `practiceStateSeq` and each run's `resumeSeq`.
  - `POST /api/profile/submissions` validates and records in one request (FR-023). A retry with the same `submissionId` returns the stored result and stores one event (SC-003).
  - `PUT /api/profile/practice-state` and the check-run resume answer 200 `{ seq }` or 409 `{ seq }`.
  - Without a session, every `/api/profile/*` route answers 401 `signed-out`.
  - Another profile's delivery ID is refused as unknown.
- [x] T047 [P] [US2] Add `src/web/tests/writes.test.ts` (FR-021): `writesFor(action, before, after)` returns the writes contracts/api.md "Write" lists, each with a fresh write ID:
  - `question` and the first `checkInstance` at a position queue a `delivery` write before any submission to it can be sent; reopening the same position queues none.
  - `event`, `helpStep`, `explanationStep`, and `end` (its `ended` event) queue an `event` write; `lessonViewed` a `lesson-view`; `checkStart` a `check-run`; `checkSwitch`, a run's end, and its position change or finish from a submitted supported question a `check-run-change`.
  - `result` and `checkResult` queue nothing: their event was recorded by `POST /api/profile/submissions` under its `submissionId`. A `checkEvent` that records a submission and advances queues nothing either, and one that records `skipped` queues only its `event`: the service moves the run on with them (contracts/api.md "What moves a check run on").
  - Screen-only actions (`draft`, `help`, `explanation`, `notice`, `checkDraft`, `checkPanels`) queue none.
- [x] T048 [P] [US2] Add `src/web/tests/queue.test.ts` with fake timers (R11): order is kept; up to 50 writes are batched; a submission is sent alone and after the writes before it; a network error, 5xx, 408, or 429 retries with the same write IDs after 1, 2, 4, then 8 seconds and shows "could not be saved"; a 422 drops the named write and later writes to the same delivery or run, says so once, and sends the rest; a 401 stops the queue.
- [x] T049 [P] [US2] Add `src/web/tests/profile-mode.test.tsx`:
  - The record loads from the service, and "My work", summaries, replay, and check summaries render it as they do a guest's (FR-025). Session outcomes come from `derive` on the deliveries.
  - Finish a session with an unanswered question, resume it, and answer it correctly: after a reload, the finished summary still says unfinished, and "My work" says correct (spec 005).
  - Resuming restores parameterized feedback and invalid-input guidance from `shownResult`, without calling the validator.
  - No "this browser" text is rendered when signed in: the test lists every dictionary key whose English or Bokmål text contains "this browser" or "denne nettleseren", and checks each is absent. "Clear my work" is absent.
  - A draft is saved 1 second after the last keystroke, at once on a help change, and on `pagehide` with `keepalive`. A 409 adopts the stored number and saves again only if something changed.
  - Signing out waits for the queue; with writes left after 5 seconds, a dialog offers "Try again" and "Sign out anyway".
  - After signing out, with "My work" open in two tabs (a mocked `BroadcastChannel`), both tabs, `localStorage`, `sessionStorage`, and the DOM hold neither the learner ID nor any delivery ID (SC-005). Later slices add their screens to this test: settings showing a distinctive email (slices 6 and 7) and setup showing its codes (slice 2), each open in the other tab. A tab that becomes visible checks `GET /api/session` before showing the record.
  - A 401 shows "You were signed out." and, after signing in, reloads the record and returns to the same route.

### Implementation

- [x] T050 [US2] Add `Profiles/Storage/AppliedWriteRow.cs`, `DeliveryRow.cs`, `LessonViewRow.cs`, `CheckRunRow.cs`, and `PracticeStateRow.cs` as data-model.md shows them (app-made IDs as `text`, `events` and `questions` and `resume` and `state` as `jsonb`, indexes on the replay identity, FR-026), and the migration `AddRecord`.
- [x] T051 [US2] Add `Profiles/Record/RecordWriter.cs`: applies a batch of writes in order in one transaction, each with its row in `applied_writes`, using `MathKX.Domain`'s `InstanceResolver` and steps; and records a submission or input guidance through `ValidatorRegistry`, keeping the full `ValidationResponse` with the event as `response`.
- [x] T052 [US2] Add `Profiles/Record/ResumeStates.cs` for the two resume documents (R11), and `Profiles/Record/RecordReader.cs`, which builds the guest record's shape from the rows.
- [x] T053 [US2] Add `Api/Endpoints/RecordEndpoints.cs` for the record, writes, submissions, practice-state, and check-run resume routes, with their DTOs in `Api/Dto/Dtos.cs`. Routes carry only delivery and run IDs (FR-035).
- [x] T054 [P] [US2] Add `src/web/src/state/writes.ts`: the pure `writesFor(action, before, after)`.
- [x] T055 [P] [US2] Add `src/web/src/state/queue.ts`: the ordered queue of R11, with `drain(timeoutMs)` for sign-out.
- [x] T056 [US2] Change `src/web/src/state/store.tsx`: in profile mode, hydrate from `GET /api/profile/record`; pass each change's writes to the queue; send submissions through `POST /api/profile/submissions`; save resume state as R11 says, with the finished session as delivery ID and repeat kind; derive session outcomes with `derive`, the finished session's from the counted events only; and show `shownResult` from the record. Guest mode is unchanged.
- [x] T057 [US2] Add sign-out across tabs in `src/web/src/state/store.tsx`: post `signed-out` on a `BroadcastChannel` named `mathkx-session`, clear on receiving it, and check the session on `visibilitychange` and `pageshow` before showing the record (contracts/app.md "Modes").
- [x] T058 [US2] Change `src/web/src/pages/RecordPage.tsx` and the other users of the "this browser" texts to show them only to a guest. Replace "Clear my work" for a signed-in learner with a link to settings (slice 7 fills it). *Slice 2 already hides the "this browser" texts and "Clear my work" from a signed-in learner; the link remains.*
- [x] T059 [P] [US2] Change `src/web/src/state/observations.ts`: `provenance` widens to `"guest" | "own" | "guest-import"`, and every reader treats them alike.

**Checkpoint**: with a local database, a signed-in learner's work follows them to a second browser, and nothing remains after signing out.

---

## Phase 4: Slice 4, Guest work (US4)

**Goal**: guest work is added at setup, and offered once at sign-in, as untrusted data that the service checks again.

**Independent test**: as spec.md User Story 4's independent test.

**Done when**: SC-004.

### Tests

- [x] T060 [P] [US4] Add `Profiles.Tests/Rules/ImportMergeTests.cs` (FR-030): two unfinished checks of one skill keep the later-started one resumable and end the other as spec 006 FR-003 ends a check; two practice questions in progress keep the later-delivered one; and work with no overlap is kept whole.
- [x] T061 [P] [US4] Add `Api.Tests/ImportTests.cs` (SC-004, R12, FR-029):
  - A forged `correct` status is replaced by the service's own, and a forged "did not reveal" step is replaced by the service's `reveals`.
  - A delivery that does not resolve is dropped and counted in `leftOut`.
  - Every imported row has provenance `guest-import`, and two imported lesson views get two rows.
  - A retry with the same write ID returns the stored `{ added, leftOut }` and adds nothing.
  - A body over 2 MiB, or over 5,000 deliveries, 5,000 lesson views, or 500 runs, gives 413 `import-too-large`.
  - At setup, a refused import leaves no profile (FR-003).
  - Non-UUID guest IDs import, with `repeatOf` and the session's references intact.
- [x] T062 [P] [US4] Add `src/web/tests/import-prompt.test.tsx` (contracts/app.md "Guest work on sign-in", FR-028): the dialog says how much work there is, has no default button, and ignores Escape; "Add it to the profile" removes the guest record only after the service confirms, then reloads the record and says how many were left out; "Don't add it" removes the guest record; a refused import keeps it and says so. Setup's step 1 says how much guest work will be added. *Setup's step 1 is tested in `setup.test.tsx` (T024).*

### Implementation

- [x] T063 [US4] Add `Profiles/Rules/ImportMerge.cs`, the pure FR-030 resolution.
- [x] T064 [US4] Add `Profiles/Record/GuestImporter.cs`: in one transaction, resolve, re-validate, re-derive `reveals`, keep order and timestamps, mark `guest-import`, apply `ImportMerge`, and store `{ added, leftOut }` in `applied_writes.result` (R12).
- [x] T065 [US4] Add `POST /api/profile/imports` to `Api/Endpoints/RecordEndpoints.cs` with the caps, and run the importer inside `SetupService.Confirm` when the confirm carries a guest record.
- [x] T066 [US4] Add `src/web/src/components/ImportPrompt.tsx`, show it after a sign-in when the guest record has work, and send the guest record with setup's confirm in `src/web/src/pages/SetupPage.tsx`, removing it from the browser on success.

---

## Phase 5: Slice 5, Recovery codes and account safety (US3 scenarios 1, 5, and 6; US5 scenarios 3 to 5)

**Goal**: a forgotten password is reset with a recovery code, and a signed-in learner can make new codes, change the password, see their devices, and sign out everywhere.

**Independent test**: reset with a recovery code, then try the same code again: it fails.

**Done when**: SC-002 for recovery codes.

### Tests

- [x] T067 [P] [US3] Add `Api.Tests/RecoveryCodeTests.cs`: a reset with an unused code changes the password, marks the code used, changes the security stamp, and deletes every session, including the caller's (FR-016); a used code, another profile's code, and a wrong ID all give the same 400 `no-match`; tries are throttled; the new password is checked against the policy.
- [x] T068 [P] [US5] Add `Api.Tests/AccountSafetyTests.cs`: new recovery codes need the password, show ten, and stop every earlier code; a password change needs the current password, ends every other session, and keeps this one (FR-011); `GET /api/profile/settings` shows the device count and each last-used date and nothing more (FR-012); "sign out everywhere" ends every session, this one included.
- [x] T069 [P] [US3] Add `src/web/tests/recover.test.tsx`: by recovery code, then "Sign in with your new password"; "I have neither" shows the honest sentence and "Create a new profile", and no text mentions support (FR-017).
- [x] T070 [P] [US5] Add `src/web/tests/settings.test.tsx` for the recovery-code, password, devices, and sign-out-everywhere parts of contracts/app.md "Settings".

### Implementation

- [x] T071 [US3] Add `Profiles/Recovery/RecoveryService.cs` (reset by code, in one transaction) and `Api/Endpoints/RecoveryEndpoints.cs` with `POST /api/recovery/code`, taking `language` for the notice that slice 6 sends.
- [x] T072 [US5] Add `Api/Endpoints/ProfileSettingsEndpoints.cs` with `GET /api/profile/settings`, `POST /api/profile/password`, `POST /api/profile/recovery-codes`, and `POST /api/profile/sessions/end-all`.
- [x] T073 [US3] Add `src/web/src/pages/RecoverPage.tsx` at `/sign-in/recover`, with the recovery-code way and "I have neither", linked from "I forgot my password" on the sign-in page.
- [x] T074 [US5] Add `src/web/src/pages/SettingsPage.tsx` at `/settings` with recovery codes, password, devices, and "Sign out everywhere".
- [x] T075 [P] [US3] Add the `recover` and `settings` sections to `src/web/src/i18n/en.ts` and `nb.ts`, and the error texts for the new codes.

---

## Phase 6: Slice 6, Email (US1 scenario 6; US3 scenarios 2 to 4; US5 scenarios 1 and 2)

**Goal**: an optional verified address lets a learner reset the password or find a forgotten ID by email code.

**Independent test**: add and verify an email, reset by email code, and request the forgotten-ID message for an address on two profiles.

**Done when**: SC-002 for email codes.

### Tests

- [x] T076 [P] [US3] Add `Profiles.Tests/Rules/EmailCodeTests.cs` (R3, FR-014): six digits from a cryptographic source; a match needs the right code before 15 minutes; the third wrong try deletes it; and a new code of the same purpose replaces the old.
- [x] T077 [P] [US5] Add `Api.Tests/EmailTests.cs` (FR-018, FR-019):
  - Adding an address sets it pending; the verified one stays until the code succeeds (DL-022). Cancelling deletes the `verify` code.
  - Three wrong codes give `code-expired`, and the address stays unverified (US1, scenario 6).
  - Removing or replacing the verified address deletes any outstanding `reset` code, so a code sent to the old address fails.
  - Sends are limited to 5 an hour per address and per profile.
  - No `email_codes` row holds an address (FR-036).
- [x] T078 [P] [US3] Add `Api.Tests/EmailRecoveryTests.cs`: `POST /api/recovery/email-code` answers 202 whether or not the profile has an email; a reset by email code works once and sends the notice in the request's language; `POST /api/recovery/forgotten-id` answers 202 always (FR-015) and sends one message listing every active profile verified with the address, each with its own code, and each code works only with its own ID (US3, scenario 4).
- [x] T079 [P] [US1] Extend `src/web/tests/setup.test.tsx` with step 3 (contracts/app.md): "Send code", "Send a new code", "Change the address" on the code screen, three wrong codes, and "Continue without email" at every stage (FR-018). Also `src/web/tests/recover.test.tsx` with the email-code way and the way without the ID, and `src/web/tests/settings.test.tsx` with adding, changing, cancelling, and removing the address, with the warning before removing.

### Implementation

- [x] T080 [US3] Add `Profiles/Rules/EmailCode.cs`, `Profiles/Storage/EmailCodeRow.cs` (no address column), and the migration `AddEmailCodes`.
- [x] T081 [US3] Add `Profiles/Mail/IProfileMailer.cs`, `Profiles/Mail/OutboxMailer.cs`, and the five messages of contracts/api.md "Messages" in `Profiles/Mail/Templates/`, in both languages, each carrying only what that table lists (FR-020, FR-037). In Development only, `OutboxMailer` also writes each message as a file to `.dev-mail/` in the API project's folder, and logs only that it did (R8). Add `.dev-mail/` to `.gitignore`. Register the outbox in `Api.Tests/ProfilesApiFactory.cs`.
- [x] T082 [US3] Add `Profiles/Mail/ScalewayMailer.cs`, sending through Scaleway Transactional Email's HTTP API with `HttpClient`, configured by `Mail:Scaleway:*`. Profiles stay off unless a mailer is configured outside Development (R6, R8).
- [x] T083 [US5] Add the email routes to `Api/Endpoints/ProfileSettingsEndpoints.cs`, deleting codes in the same transaction as each address change (R3). Add `email` to `GET /api/profile/settings`.
- [x] T084 [US3] Add `POST /api/recovery/email-code`, `POST /api/recovery/email`, and `POST /api/recovery/forgotten-id` to `Api/Endpoints/RecoveryEndpoints.cs`, and send the notice after every successful reset.
- [x] T085 [US1] Add step 3 to `src/web/src/pages/SetupPage.tsx`, with its texts in `en.ts` and `nb.ts`. Also the email ways in `src/web/src/pages/RecoverPage.tsx`, where `recover.lost` now also names a confirmed email, and the email part of `src/web/src/pages/SettingsPage.tsx`, in `src/web/src/components/EmailSection.tsx`, which step 3 uses too.
- [x] T086 [P] Update `specs/007-profiles-and-persistence/quickstart.md` if the mail folder or settings changed while building.

---

## Phase 7: Slice 7, Deletion, export, and retention (US5 scenarios 6 and 7)

**Goal**: a learner downloads or deletes their work, and every retention promise in design §7 holds.

**Independent test**: download the work; delete the profile and sign in within 7 days, and the deletion is cancelled.

**Done when**: the retention tests with a fake clock and the cascade test pass.

### Tests

- [x] T087 [P] [US5] Add `Profiles.Tests/Rules/RetentionRulesTests.cs` with a `FakeTimeProvider` (R9, FR-032): what is due at a time for pending setups (24 hours), pending email changes (7 days), sessions, codes, deletion requests (7 days), and profiles with no sign-in for 3 years, with the notice due 30 days before and sent once. A learner who signs in after the notice starts a new period, and gets the notice again before that period ends.
- [x] T088 [P] [US5] Add `Profiles.Tests/Retention/RetentionSweeperTests.cs` against PostgreSQL: one sweep deletes exactly what is due, and deleting a profile removes every row under it in one statement (FR-036).
- [x] T089 [P] [US5] Add `Api.Tests/DeletionExportTests.cs` (FR-031): deletion needs the password, ends every session, and hides the profile from everything but sign-in and a reset (owner, 2026-12-15); a sign-in within 7 days returns `cancelledDeletion: true`; a sign-in after 7 days on the fake clock is refused with `no-match` **without** a sweep having run, and the deletion is not cancelled (R9); after a sweep the rows are gone; the export is the record plus `learnerId` and `exportedAt`, as an attachment, with nothing from another profile (FR-033).
- [x] T090 [P] [US5] Extend `src/web/tests/settings.test.tsx`: "Download my work" saves the file; the deletion confirmation says that signing in within 7 days cancels it, that live data is deleted after 7 days, and that backups holding it expire within 7 more days; a sign-in after a deletion request says it was cancelled.

### Implementation

- [x] T091 [US5] Add `Profiles/Rules/RetentionRules.cs`, `Profiles/Retention/RetentionSweep.cs`, and `Profiles/Retention/RetentionSweeper.cs`, a hosted service that runs every hour on `TimeProvider` and sends the inactivity notice in both languages.
- [x] T092 [US5] Add `GET /api/profile/export` and `POST /api/profile/deletion` to `Api/Endpoints/ProfileSettingsEndpoints.cs`. In `Api/Endpoints/SessionEndpoints.cs`, cancel a deletion on sign-in only while `now < deletion_requested_at + 7 days`; past that, sign-in fails as for an unknown ID, whether or not the sweep has run.
- [x] T093 [US5] Add "Download my work" and "Delete my profile" to `src/web/src/pages/SettingsPage.tsx`, and the cancelled-deletion message after sign-in.

---

## Phase 8: Slice 8, Privacy and polish (US6, and FR-034 to FR-038 across every story)

**Goal**: every profile screen works in both languages, by keyboard and screen reader, with a privacy notice, and logs hold no learner data.

**Independent test**: as spec.md User Story 6's independent test.

**Done when**: SC-001 and SC-008 by end-to-end tests, and the log-privacy test passes.

- [x] T094 [P] [US6] Add `Api.Tests/LogPrivacyTests.cs` (R14, FR-035): capture every log line, in the Development environment too, during setup, sign-in, a failed sign-in, a recovery by code and by email, email verification, a submission, and an import, and assert that none contains the learner ID, the email, a code, the password, or the answer text. Add a `System.Diagnostics.Metrics` counter for failed sign-ins, and assert it counts.
- [x] T095 [P] [US6] Add `src/web/src/pages/PrivacyPage.tsx` at `/privacy` with the `privacy` dictionary section covering the six points of US6, scenario 4, naming the email provider the owner confirms (R8). Link it from setup's step 1 and the footer in `src/web/src/App.tsx`. Add `src/web/tests/privacy.test.tsx` for the six points in both languages and the two links. *Until the owner confirms the email provider (T100), the page says only that another company sends the messages, within the EU/EEA.*
- [x] T096 [US6] Add the PostgreSQL service to the end-to-end job in `.github/workflows/build-and-test.yml`, with `ConnectionStrings__Profiles` set for the service on port 5080, and check that CI stays under 10 minutes. *Added, and the existing checks pass with profiles on. CI took under 5 minutes on its first run (PR 87).*
- [x] T097 [US6] Add `src/web/e2e/profiles.spec.ts` on the desktop and iPad projects, in both languages, reading codes from `.dev-mail/` or the outbox:
  - SC-001 and SC-003: create a profile without email; answer a question, open help, view a lesson, leave a check unfinished, and type a draft; reload and find them all; then sign in on a second browser context and find the same answer, help event, lesson view, unfinished check, and draft.
  - SC-008: by keyboard only, create a profile, sign out, recover with a recovery code, and sign in; focus moves to each heading or error.
  - SC-005: with settings (showing a distinctive email) open in one tab, sign out in another. No storage area or DOM in either tab holds the learner ID, the email, a recovery code, or a delivery ID.
  - Every new control is at least 44 by 44 pixels.
  - *Done 2026-12-16. The keyboard test found that a refused sign-in or recovery left the focus nowhere, as did signing in and out: such an error now takes the focus, and so does the heading of the lesson list. Not covered here, and left for T098: the "Try again" notices that stand in place of a page.*
- [X] T098 [US6] Walk through quickstart.md "Walk through by hand" with a keyboard and a screen reader in both languages, fix what it finds, and record findings in `docs/reviews/walkthroughs/` as a new dated file.
  - *The keyboard part was done 2026-12-17, in both languages, with what the browser gives a screen reader at each stop: [the record](../../docs/reviews/walkthroughs/2026-12-17-profiles-keyboard.md). The same steps with NVDA were done the same day: [the record](../../docs/reviews/walkthroughs/2026-12-17-profiles-screen-reader.md). It found that no question was read, in all of the app, and that is fixed. VoiceOver is left for the iPad test.*

---

## Phase 9: Slice 9, Production (the owner's steps)

**Purpose**: provision production and turn profiles on. Only the owner can do the steps marked as theirs: they create paid resources, accept agreements, or carry legal responsibility.

- [x] T099 [P] Add `infra/main.bicep` (R15): the existing App Service plan and app, with Always On and 30-day HTTP log retention; Azure Database for PostgreSQL flexible server on the smallest burstable tier in Norway East, with 7-day backups and no geo-redundant backup; and Key Vault holding the connection string and the mail key. A parameter `profilesEnabled`, false by default, decides whether the app's settings get `ConnectionStrings__Profiles` and the mail settings as Key Vault references, and `Proxy__TrustForwardedHeaders=true`, without which App Service's http forwarding fails the anti-forgery cookie and every client shares one throttling address. While it is false, the database and the vault exist but the service stays in guest mode (R6). Validate it with `az bicep build`. *The plan is shared with other sites, so the template refers to it and does not manage it. The database is on an existing server or a new one (R15): `infra/existing-server.sql` makes it on an existing one, and a new one is in a private network. The template also sets Application Insights' tables to 30 days, which the web app already reports to and which kept 90. Compared with the live web app by `az deployment group what-if`, then deployed (T101).*
- [ ] T100 **Owner's step, when profiles are to have email; T103 does not wait for it** (owner, 2026-12-17): read Scaleway Transactional Email's data processing agreement and subprocessor list, confirm it processes within the EU/EEA (ADR 0013), and create the account and its key. Put the confirmed provider's name in the privacy notice.
- [x] T101 **Owner's step**: as `infra/README.md` says, run `infra/existing-server.sql` on the PostgreSQL server the owner already has, and deploy `infra/main.bicep` with that server's name and `profilesEnabled` false. It must not create a server (owner, 2026-12-16). The deployment puts the connection string and the mail key in Key Vault. The plan's tier offers Always On (R9), and it is on. Check that `/api/session` still reports `profiles: "unavailable"`. *Done 2026-12-16: no server was created, and the vault holds the connection string. The mail key follows when there is one (T100). The app has not used the connection yet, since profiles are off.*
- [ ] T102 **Owner's step**: the legal check of the privacy notice and of what applies to learners under 13 (DL-042 (8)). This is a release gate, not settled by building F9.
- [x] T104 Let profiles run without email (owner, 2026-12-17; FR-039, R8): `GET /api/session` says `emailOffered`, the service has no email routes without a mailer, the app leaves email out of setup, recovery, settings, and the privacy notice, and `infra/main.bicep` sets the mail settings only when there are any.
- [ ] T103 **Owner's step, after T102 and T104**: turn profiles on by deploying `infra/main.bicep` with `profilesEnabled` true. Check `/api/session` reports `profiles: "available"`, run the walkthrough against production, and record it in `docs/reviews/walkthroughs/` as a new dated file. Then hold the iPad part of the setup observation (T014).

---

## Dependencies and execution order

### Slice dependencies

- **Slice 1** blocks everything. If the Identity proof fails, stop (R1).
- **The setup observation (T014)** can still change setup's wording, but the screens no longer wait for it (owner, 2026-12-16). Its iPad part comes after T103.
- **Slice 2** blocks slices 3 to 8, which all need a signed-in learner.
- **Slice 3** blocks slices 4 and 7, which write into or read the record.
- **Slices 5 and 6**: slice 6's reset by email reuses slice 5's reset service and recovery page. Slice 5 needs only slice 2.
- **Slice 8** comes after slices 2 to 7, because its end-to-end tests and walkthrough cover them all.
- **Slice 9** comes last, and its owner's steps may start any time.

### Within each slice

- Tests before the code they cover, and confirmed failing first.
- Pure rules before the stores that use them, stores before endpoints, and endpoints before the screens that call them.
- Each migration in its own task, generated after its rows are written.

### Parallel opportunities

- **Slice 1**: T002, T003, T009, and T012 in parallel.
- **Slice 2**: the rule tests (T015 to T018), the API tests (T019 to T022), and the web tests (T023 to T026) in parallel; then the rules (T029 to T031) and the web client and storage (T038, T039) in parallel.
- **Slice 3**: T044 to T049 in parallel; T054, T055, and T059 in parallel.
- **Slices 5 and 6** can be built by two people at once once slice 2 is merged, if slice 6 starts from slice 5's reset service.
- **Slice 9**: the Bicep template (T099) can be written any time after slice 1.

### Parallel example: slice 2's tests

```text
Task: "Add Profiles.Tests/Rules/PasswordPolicyTests.cs"
Task: "Add Profiles.Tests/Rules/RecoveryCodesTests.cs"
Task: "Add Profiles.Tests/Rules/SessionLifetimeTests.cs"
Task: "Add Profiles.Tests/Rules/FailureThrottleTests.cs"
Task: "Add Api.Tests/SetupContractTests.cs"
Task: "Add src/web/tests/setup.test.tsx"
```

## Implementation strategy

- **The proof first**: slice 1 settles whether Identity holds. Everything else waits for it.
- **The smallest useful profile**: slices 2 and 3 together give a profile that keeps work across devices, which is the purpose of a profile (ADR 0006). They are User Stories 1 and 2 without email or import, and the first point worth a walkthrough with a local database.
- **Then safety**: slice 4 keeps guest work, and slices 5 and 6 make a forgotten password recoverable. Profiles must not reach learners without recovery (ADR 0006's honest loss is said, but recovery codes must exist).
- **Then completeness**: slice 7 keeps the retention promises, and slice 8 proves both languages, the keyboard, and the screen reader.
- **Production last**: slice 9, after the owner's steps and the legal check.
