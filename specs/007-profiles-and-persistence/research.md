# Research: Profiles, Recovery, and Persistence

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md) | **Date**: 2026-12-05

Each entry gives the decision, why, and what else was considered. Facts the spec's assumptions said "the plan confirms" are marked **confirmed**, with the source and the date read. None of these changes an ADR. Where a figure differs from the design's, the ADR's own wording ("OWASP's current figure") governs.

## R1. Prove Identity first, as ADR 0012 requires

- **Decision**: the first pull request proves, against real PostgreSQL, that ASP.NET Core Identity's core works with the learner ID as the user name and no email at all:
  - create a user with no email;
  - check its password;
  - find it by a normalized learner ID;
  - update its security stamp;
  - accept a password that meets FR-002 and nothing more, such as eight lower-case letters.
- **Configuration**: `AddIdentityCore<Profile>()` with its EF Core stores. `User.RequireUniqueEmail = false`, `User.AllowedUserNameCharacters` set to the learner-ID alphabet and `-`, and `Lockout.AllowedForNewUsers = false`. No token providers and no email confirmation are registered.
- **Password options**: Identity's default validator asks for an upper-case letter, a lower-case letter, a digit, and a symbol. FR-002 forbids composition rules, so `Password.RequireDigit`, `RequireLowercase`, `RequireUppercase`, and `RequireNonAlphanumeric` are false, `RequiredLength` is 8, and `RequiredUniqueChars` is 1. `PasswordPolicy` (data-model.md) is registered as an `IPasswordValidator<Profile>`, so `UserManager` and the setup and reset routes apply the same rule.
- **Why**: ADR 0012's consequence: "The F9 specification must show that sign-in with the learner ID and no email works on Identity before building on it." If the proof fails, work stops and a new ADR replaces the framework. The credential and session rules stand either way.
- **Alternatives**: building on Identity without a proof, which the ADR forbids, and the design's custom-schema alternative, which is the fallback if the proof fails.

## R2. The password hash: PBKDF2-HMAC-SHA512 at 220,000 iterations

- **Decision**: Identity's `PasswordHasher<Profile>` in its V3 format, which is PBKDF2-HMAC-SHA512 with the iteration count in the stored hash. `PasswordHasherOptions.IterationCount = 220_000`.
- **Confirmed**: OWASP's Password Storage Cheat Sheet now gives "PBKDF2-HMAC-SHA512: 220,000 iterations" (read on 2026-12-05 from the cheat sheet's source in the OWASP CheatSheetSeries repository). The design and ADR 0012 cite 210,000 "when the proposal was written" and leave the figure to be confirmed. Because the iteration count is in the stored hash, a later change rehashes at the next sign-in (`PasswordVerificationResult.SuccessRehashNeeded`).
- **Cost**: about 0.1 to 0.3 seconds per hash on one small App Service core. Sign-in throttling (R5) limits how often an attacker can make the service pay that.
- **Unknown learner ID**: sign-in hashes the password against a fixed dummy hash, so a wrong ID takes as long as a wrong password (FR-006).
- **Alternatives**: Argon2id through a library, which ADR 0012 did not choose.

## R3. Recovery codes and email codes

- **Recovery codes** (FR-013):
  - **Format**: ten codes per set, each 10 characters from the learner-ID alphabet, shown as `XXXXX-XXXXX` (about 49.5 bits each).
  - **Storage**: one random salt per set, and each code stored as PBKDF2-HMAC-SHA512 at R2's count. Checking a typed code costs one hash, compared against the set's unused digests in constant time. Ten separate salts would cost ten hashes per try.
  - **Normalized**: upper case, without spaces or hyphens, before hashing.
  - **Use**: a used code is marked with its time, so it can never succeed again. A new set deletes the old one in the same transaction.
- **Email codes** (FR-014, FR-019):
  - **Format and limits**: six digits from a cryptographic source, valid for 15 minutes, three wrong tries, one active code per profile and purpose (verification or reset).
  - **Storage**: SHA-256 of a per-code salt and the code. The expiry and the three tries are the protection; a slow hash adds nothing for a six-digit space.
  - **Bound to the address's state, not a copy of it**: a code row holds no address (FR-036). A `verify` code is deleted in the same transaction that changes or cancels `pending_email`. A `reset` code is deleted in the same transaction that removes or replaces `verified_email`. A code sent to an address the profile no longer has therefore never works.
  - **Send limits**: per address, 5 messages an hour; per profile, 5 an hour. A forgotten-ID message counts once against its address, however many profiles it lists (design §4).
- **Alternatives**: one salt per code (ten hashes per try), and links (refused by ADR 0012).

## R4. Sessions: a session table and a small authentication handler

- **Decision**: a `sessions` table and a custom `AuthenticationHandler` (scheme `mathkx-session`), not Identity's cookie with an `ITicketStore`. *Built as an endpoint filter on the session routes instead (slice 2): a registered scheme makes ASP.NET Core authenticate every request.*
  - **The token**: 32 random bytes, base64url, in a cookie named `__Host-mkx-session` (`Secure`, `HttpOnly`, `SameSite=Lax`, `Path=/`). The table holds only its SHA-256.
  - **Each request**: hash the cookie, find the row, end it if it has expired, and update `last_used_at` at most once a minute.
  - **Expiry** (FR-009): a kept session ends when `now > last_used_at + 30 days` or `now > created_at + 90 days`. A session that is not kept ends when `now > last_used_at + 30 minutes`. The cookie of a kept session carries `Max-Age` up to its 90-day cap. Otherwise the cookie is a browser-session cookie, and the idle limit is the real protection on iPad (design §3).
  - **Revocation**: deleting rows signs those devices out. "Sign out everywhere", a reset, and deletion delete them all. A password change deletes all but the current one. A sign-in asks for the security stamp it read with the password, in the statement that updates the profile. So a sign-in with the old password that overlaps a reset or a change gets no session.
  - **Time**: every rule reads `TimeProvider`, so tests use `FakeTimeProvider` and never sleep.
- **Why**: the ADR requires an opaque token whose hash only is stored. An `ITicketStore` keys tickets by a value held in the cookie, stores the serialized ticket, and puts claims in the database, which is more than is needed. The handler is about 80 lines and tested directly. Identity still supplies hashing, the user store, and the security stamp.
- **Anti-forgery** (FR-008): ASP.NET Core antiforgery. `GET /api/session` returns a request token; the app sends it as `X-MathKX-CSRF` on every state-changing `/api/profile/*`, `/api/session`, `/api/setups/*`, and `/api/recovery/*` request. Guest endpoints set no cookie and stay as they are.
  - **The token follows the identity**: ASP.NET Core binds a request token to the user who fetched it, so a token fetched while signed out fails once the learner is signed in. After every sign-in, setup confirmation, sign-out, and 401, the app fetches `GET /api/session` again and uses its new token before it sends anything else. The queue waits for it. An API test signs in and then writes without reloading, and an end-to-end test goes from setup's step 2 to step 3's email without a reload.
- **Alternatives**: Identity's application cookie with an `ITicketStore` (above), and JWTs (cannot be revoked; refused by the ADR's server-side model).

## R5. Throttling in the handlers, in memory

- **Decision**: a `FailureThrottle` service, a sliding window of failures held in memory, with two partitions:
  - **by normalized learner ID**: after 5 failures in 15 minutes, further tries are refused until 60 seconds after the last failure;
  - **by network address**: after 20 failures in 15 minutes, the same wait.
- **Message**: the refusal is HTTP 429 with code `too-many-tries`, which the app shows as "Too many tries. Wait a minute and try again." The profile is never locked (FR-007).
- **Also throttled** with the same service: recovery-code tries, email-code tries, and code sends. Tries at a password in settings count too. They share one count per ID and per address, so another way in gives no more guesses.
- **Network address**: read through `ForwardedHeaders` (App Service sets `X-Forwarded-For`), only when `Proxy:TrustForwardedHeaders` says a front end stands in between; otherwise the connection's own address. It is kept only as a key in memory and never written to the database or a log (ADR 0012).
- **Why in the handler**: ASP.NET Core's rate limiting counts requests, not failures. Throttling successes would slow learners who sign in correctly on a shared school address.
- **Limit**: the counts live in one process. That is right for one App Service instance (ADR 0009). Scaling out would need a shared store, as a later change.
- **Alternatives**: `Microsoft.AspNetCore.RateLimiting` partitioned by address (counts every request), and Identity's lockout (forbidden by ADR 0012).

## R6. Storage: EF Core with Npgsql, migrations at startup

- **Decision**: EF Core 10 with `Npgsql.EntityFrameworkCore.PostgreSQL`, one `ProfilesDbContext`, migrations in the repository (ADR 0008).
- **Applying migrations**: at startup, before the service accepts requests, with `Database.MigrateAsync()`. Since EF Core 9 this takes a database lock, so two starting instances cannot both migrate. The deploy workflow's health check then proves the migrated service answers.
- **Why not a migration bundle in the deploy job**: the job runs on GitHub's runners, which would need network access to the database. The firewall then opens to GitHub's address ranges. ADR 0008 asks only that migrations "run as part of deployment", which a start after deployment does.
- **Profiles are off without a database**: the service turns on profiles only when the connection string `ConnectionStrings:Profiles` is set. Without it, the service is the stateless guest service of today: every `/api/profile`, `/api/session`, `/api/setups`, and `/api/recovery` route answers 404, `GET /api/session` reports `profiles: "unavailable"`, and the app shows no "Create a profile" or "Sign in". This lets each slice merge and deploy before production is provisioned (slice 9), and keeps today's contract tests and the published-service smoke test unchanged.
- **Alternatives**: a migration bundle (above), and SQL scripts run by hand (not reproducible).

## R7. Tests against real PostgreSQL

- **Decision**: `Testcontainers.PostgreSql` starts PostgreSQL 17 in a container once per test assembly, for the new `MathKX.Profiles.Tests` and for the API's profile tests. GitHub's Ubuntu runners have Docker. A contributor needs Docker locally, as ADR 0008 expects. Without it, those tests fail with a message saying so, and the domain and guest tests still run.
- **Isolation**: each test class gets its own database, created from the migrations, so tests run in parallel.
- **Time**: `FakeTimeProvider` for expiry, retention, and throttling.
- **CI time** (SC-007): the container starts in about 10 to 20 seconds. The backend job is 42 seconds today, and the whole pipeline about 3 minutes, against a limit of 10.
- **Alternatives**: SQLite or the in-memory provider, which ADR 0008 forbids for behaviour that depends on PostgreSQL; and a GitHub Actions service container, which would not run locally.

## R8. The email provider

- **Recommendation**: Scaleway Transactional Email in its Paris region, through its HTTP API with `HttpClient` (no new package).
  - **Where it processes**: Scaleway states that the service's personal data is hosted and processed in the EU. Comparisons (ahasend.com, eucloudpatterns.eu, 2026) describe it as processed in its Paris region only. ADR 0013 requires processing within the EU/EEA.
  - **Fit**: transactional only, with no marketing features and no tracking needed. Tracking stays off.
- **Alternatives**:
  - **Brevo** (France): EU data centres, but sources disagree on which ones, and it is mainly a marketing platform.
  - **Mailjet** (owned by Sinch, Sweden): EU storage, but its support and tooling chain is international.
  - **Azure Communication Services Email**: in the same cloud, but no source found in this research confirms where it processes email. It would need the owner's own check.
- **Owner's step**: the owner reads the chosen provider's data processing agreement and list of subprocessors, and creates the account. These are external actions and the owner's (ADR 0013: "the specification confirms where it processes … before it is used"). The plan records the recommendation; the privacy notice names the provider the owner confirms.
- **In code**: an `IProfileMailer` interface with two implementations. `ScalewayMailer` is for production. `OutboxMailer` keeps messages in memory and is used in development, CI, and tests, where tests read the codes from it. Message contents never go through logging, in any environment (R14). In the Development environment only, it also writes each message as a file to `.dev-mail/` in the API project's folder, which git ignores, so a contributor can read a code. The folder is never used outside Development, and the service logs only that a message was written, with no address, ID, or code. The mailer is told the language and gets only the address, and the learner ID and code where the message needs them (FR-020).
- **Profiles without email** (owner, 2026-12-17): outside Development, a service with no mailer configured has profiles but no email, so profiles can open before there is an account with a provider. Until then, profiles stayed off without a mailer.
  - **The service** says `emailOffered: false` in `GET /api/session` and has none of the email routes, so it never takes an address it cannot write to.
  - **The app** leaves out setup's step 3, the two recovery ways by email, the address in settings, and what the privacy notice says about email. Setup says that a profile cannot be recovered without the ID, or without both the password and the codes.
  - **Adding a mailer later** brings all of it back, also for the profiles that exist. Taking it away again is not supported: an address already stored would be out of the learner's sight.
  - `Mail:Enabled=false` turns email off in Development too, to see the app without it.
  - **A normal mailbox at a domain registrar** is no replacement for a provider: the owner's, Domeneshop, does not allow automatic messages from cloud services through its mail server ([its limits](https://domene.shop/faq?id=251), read 2026-12-17).

## R9. Retention: enforced when read, swept every hour

- **Decision**: every expiry is enforced when the item is read:
  - a pending setup older than 24 hours cannot be confirmed;
  - an expired session does not authenticate;
  - an expired code fails;
  - a profile past its deletion date cannot sign in or be reset.
- **The sweep**: a `RetentionSweeper` hosted service runs every hour and deletes what has expired. It covers pending setups (24 hours), pending email changes (7 days), sessions, expired codes, profiles 7 days after a deletion request, and profiles with no sign-in for 3 years. It sends the inactivity notice 30 days before, in both languages, to a verified address, and records that it was sent so it goes once (FR-032).
- **How it runs**: at each start and every hour after. Each deletion is one statement that asks again for what makes a row due, so a sign-in at the same moment keeps the profile or finds it gone, and two instances can sweep at once. A step that fails leaves the others their turn and is tried again an hour later.
- **The notice counts as sent only when the mail service has taken it**, so it does not go through the queue in memory, whose messages a restart loses. One that fails is tried again every hour. One sent late moves the deletion, so it always gives 30 days. If none could be sent by 30 days after the 3 years, which is 60 days of tries, the profile is deleted all the same: otherwise a dead address would keep it for ever.
- **An expired email code keeps its row for a day**, so a learner who types it late is told that it has expired, whether or not the sweep has run.
- **In the deletion grace, a reset works** (owner, 2026-12-15): by recovery code, by email code, and through a forgotten ID. The grace protects against someone else's deletion, and someone who knows the password can also have changed it. Without a reset, the learner could not sign in to cancel.
- **Why both**: correctness never depends on when the sweep runs. The sweep only keeps the store small and the retention promises true.
- **Confirmed**: Azure Database for PostgreSQL flexible server keeps backups for 7 days by default, with a range of 7 to 35 days (Microsoft Learn, "Backup and restore in Azure Database for PostgreSQL flexible server", read 2026-12-05). The plan keeps 7. The deletion confirmation and the privacy notice therefore say: the profile is hidden at once, its live data is deleted after 7 days, and backups that hold it expire within 7 more days.
- **Owner's step**: a background service on App Service needs "Always On", which the Basic tier and above offer. The owner confirms the plan's tier when provisioning (slice 9).
- **Platform request logs**: App Service's HTTP log retention is set to 30 days (DL-042 (7)) in slice 9's infrastructure.

## R10. The learner app: one store, two ways to keep the record

- **Decision**: the reducer in `store.tsx` stays the one source of what the screen shows. What changes is where the record goes:
  - **Guest**: unchanged. The whole persisted state is saved to `mathkx.guest.v1` after every change.
  - **Signed in**: the record is loaded from `GET /api/profile/record` into the reducer, kept in memory only, and changed on the server through an ordered write queue (R11). Nothing about the profile is written to browser storage (FR-010).
- **Mapping actions to writes**: a pure function `writesFor(action, before, after)` returns the writes an action implies. For example, a `question` action gives a new delivery, and a `skipped` event on the previous delivery when it had no submission. A `helpStep` action gives a support event, and `lessonViewed` gives a lesson view. A write ID is made once, when the write is created, and kept on the queued write through every retry (FR-022). The function is unit-tested against the reducer, action by action, so the server receives exactly what the guest record would have recorded.
- **Submissions** (FR-023): signed in, the app calls `POST /api/profile/submissions` instead of `POST /api/validations`. It validates and records in one request, and the reducer records the server's result.
- **Language and "Keep me signed in"**: per browser. Language moves out of the guest record into its own key `mathkx.language.v1`; on load, a guest record's language is read once as the starting value. The last "Keep me signed in" choice is kept in `mathkx.device.v1`. Neither key is about a profile (SC-005).
- **Wording**: the phrases with "this browser" ("Kept in this browser", "Clear my work", and the rest) are shown only to a guest (FR-025). A test lists every dictionary key containing "this browser" or "denne nettleseren" and checks that each is rendered only in guest mode.
- **Alternatives**: syncing the whole record as one document (cannot give per-write identity or server results), and a second store for profiles (doubles every page's wiring).

## R11. The write queue and resume state

- **The queue**: one ordered queue per tab, held in memory.
  - **Batching**: writes that need no response are sent together, up to 50 at a time, to `POST /api/profile/writes`. A submission is a queue item of its own, so a help event before it is always stored first.
  - **Failures that may pass**: a network error, a timeout, a 5xx, a 408, or a 429 keeps the queue and retries with the same write IDs (1, 2, 4, then every 8 seconds). The screen shows spec 002's "could not be saved" notice until it succeeds.
  - **Failures that cannot pass**: any other 4xx except 401. The answer names the write that was refused, and the batch was not applied. The queue removes that write and any later write to the same delivery or run, says in one sentence that some work could not be saved, and sends the rest again. A refused write is never retried, so it cannot hold up unrelated work.
  - **Signed out** (401): the queue stops, the learner is told they were signed out, and after signing in again the app reloads the record and the resume state (spec, edge cases).
  - **Signing out** (FR-021): the app first waits up to 5 seconds for the queue to empty. If writes remain, a dialog says how many changes are not saved, and offers "Try again" and "Sign out anyway". Nothing is dropped without the learner choosing it.
- **Resume state** (FR-024):
  - **Where**: practice's resume state is one document per profile, `practice-state`. It holds the skill, the ladder position and pending change, the current delivery, the draft, the open help and explanation and their steps, the resumable entry, and the session's delivery IDs. Each check run carries its own `resume` document.
  - **No results in it**: the document holds no outcome or validation result, and the server drops any such field the app sends. Outcome derivation stays in the app's `derive` (`outcomes.ts`), and every result comes from the server's validation (FR-023):
    - **A shown result** is stored as its submission ID. The server keeps each submission's and input guidance's full `ValidationResponse` (status, code, and `values`) with its event, and the record returns it as `shownResult`, so the feedback on resume, parameterized or invalid-input, is the validator's own.
    - **The current session** is a list of delivery IDs. The app derives each outcome from that delivery's validated events, as "My work" does.
    - **A finished session** is frozen at "Finish practice", as spec 005's `contracts/session.md` requires. Each entry holds the delivery ID, its repeat kind, and `events`, the number of that delivery's events at the finish. The service counts them when it first saves that finish, and keeps the number for as long as the same finish is saved: another device may have recorded events the finishing one never saw. The app derives the outcome from the first `events` events only, so a question resumed and answered later does not change the summary already shown.
  - **When saved**: 1 second after the last keystroke, at once on each help or explanation change, and on `pagehide` or `visibilitychange` to hidden. The last uses `fetch` with `keepalive: true`, which outlives the page. What still waits behind a request under way is then sent too, at once and in order, because the page may not be there to send it later. It stays in the queue: if the page lives on, it is sent again, and its IDs and `baseSeq` keep that from changing anything.
  - **Order**: each save carries `baseSeq`, the stored number this tab last saw. The server keeps the save only if `baseSeq` equals the stored number, stores it as that number plus one, and answers 200 `{ seq }`. Otherwise it answers 409 `{ seq }` with the stored number and keeps nothing.
    - **A delayed save** from before a newer one has an older `baseSeq`, so it never replaces the newer draft (spec, edge cases).
    - **On 409**, the tab adopts the stored number. If the learner has changed something since the tab's last accepted save, the tab saves again on the new number, so the device the learner is typing on wins. If not, it does nothing.
    - **When the page closes** while a save is on its way, or after one whose answer was lost, the tab cannot know the stored number, and will not be there to read a 409. Its last save therefore also carries `upToSeq`, the highest number the stored one can be, and the server keeps it on any number from `baseSeq` to that. It is one request, so the order of arrival does not matter: if the earlier save arrives last, it is refused. Sending one save for each possible number instead can lose the draft, because the later number can arrive first.
    - **What that save names may be on its way too**: the question the learner just opened, or a check's move to its next question, left on a request of its own just before. The server therefore tries a save with `upToSeq` again for about 3 seconds while it names a delivery, a run, or a position the service does not have yet, and only then refuses it. Any other save is refused at once, because the app is there to read the answer.
    - **Test**: two clients load the same number, both save, and the last edit typed is the one kept. A page closes with a save on its way, and the last draft is kept in every order of arrival. With every change held back for a random time up to 300 ms, 600 pages left at once lost 84 drafts before this and none after it (2026-12-17).
  - **Kind**: resume state is screen state, so it is replaced, never appended, and has no write ID.
- **Limit**: characters typed in the last second before a crash may be lost (spec, edge cases).

## R12. The import: untrusted, re-derived, and merged by domain code

- **Decision**: `POST /api/profile/imports` takes the guest record and one write ID. In one transaction, it:
  1. **Resolves** each delivery's instance from its identity (definition, version, seed) with the existing `InstanceResolver`. A delivery that does not resolve, or whose sent operands differ from the resolved question, is dropped and counted. So is a whole check run that the app could not have made, such as one that left a question without an answer the service can read.
  2. **Re-validates** each submission's and input-guidance event's original text with the existing `ValidatorRegistry`, and stores the service's status and code. A recorded status that disagrees is replaced (FR-029, SC-004).
  3. **Re-derives** `reveals` on each help and explanation step from the instance's steps, so a forged "did not reveal" cannot turn "Answered after the answer was shown" into "Correct with visual help". Out-of-range steps are dropped.
  4. **Keeps** the event order and timestamps, and marks every item with provenance `guest-import`. Delivery and run IDs are kept as they are: they are opaque text, because a guest ID made without `crypto.randomUUID` is not a UUID (`newId()` in `observations.ts`). Each imported lesson view gets a new row ID; the import's write ID only makes the whole import happen once.
  5. **Merges** check runs and practice's question in progress by FR-030, using a pure function `ImportMerge` in `MathKX.Profiles`, tested without a database. The two practice sessions become one: the questions of both, and the later of the two finished sessions.
- **Caps**: a request body of at most 2 MiB, and at most 5,000 deliveries, 5,000 lesson views, and 500 check runs. A larger record is refused with `import-too-large`, and the guest record stays in the browser (spec, edge cases).
- **At setup** (FR-028): confirming step 2 runs the same import inside the transaction that creates the profile and the session (FR-003). If the import is refused, setup is not confirmed, and the learner is told why.
- **Answer to the learner**: the response says how many items were added and how many left out, and the app says so in one sentence.
- **A retried import**: `{ added, leftOut }` is stored with the import's write ID in the same transaction. A retry with that ID returns the stored answer and changes nothing, so the app can clear the guest record even when the first answer was lost. The same guest record sent again with another write ID adds nothing either, because its items are recognized.
- **Work gone on with since an earlier import**: when the first answer was lost, the learner can go on as a guest and add the work again. New events on a question, and new progress in a check, are then added to what was imported, as long as the guest record has everything the profile has. If the profile has gone on with it too, the item is left out and counted, so the learner is told.
- **Another device with the screen from before the import** follows R11: if the learner goes on typing there, its screen and session list replace the merged ones. The imported questions and answers are not affected.
- **Alternatives**: trusting the client's results (refused by the design), and importing outcomes instead of events (loses replay, ADR 0004).

## R13. The ID, passwords, and inputs

- **Learner ID**: `MKX-` and 8 characters from `23456789ABCDEFGHJKMNPQRSTUVWXYZ` (the prototype's 31 symbols, no `0`, `O`, `1`, `I`, or `L`), drawn with `RandomNumberGenerator.GetInt32(31)` to avoid the prototype's modulo bias.
  - **Shown** as `MKX-7K3P9QXD`, as the spec shows it.
  - **Accepted** case-insensitively, with or without spaces or a hyphen after the fourth character, so the prototype's `MKX-7K3P-9QXD` form also signs in.
  - **Unique** across profiles and pending setups (one unique index on the normalized form in each table, and a check against the other on insert).
  - **Offered before anything is stored**: step 1 shows an ID before the password field (US1, scenario 1), but a refused password must leave no setup (US1, scenario 2). So `POST /api/setups` stores nothing: it returns the ID and an offer, the ID protected with ASP.NET Core Data Protection (`ITimeLimitedDataProtector`, one hour). The pending setup is inserted only when a password is accepted. If the ID was taken meanwhile, which is very unlikely with 31⁸ IDs, the answer is 409 `id-taken` with a new offer, and the page shows the new ID. App Service keeps Data Protection's keys in its file system across restarts.
- **Common passwords** (FR-002): the 10,000 most common passwords from SecLists (MIT licence), keeping those of 8 or more characters, as `src/backend/MathKX.Profiles/Resources/common-passwords.txt`, with its source and licence in a header. The check is case-insensitive. No outside service is called.
- **Email addresses**: trimmed. Valid when `System.Net.Mail.MailAddress` parses the whole string and the address has at most 254 characters. Stored as typed; compared case-insensitively.

## R14. Logs and URLs

- **Decision** (FR-035):
  - **URLs**: every route that carries a learner ID, password, code, email, or answer takes it in the JSON body. Routes carry only random identifiers (delivery and run IDs).
  - **Log levels**: `Microsoft.AspNetCore.Identity` is set to `Warning`, because its information logs include user identifiers.
  - **Failed sign-ins**: counted with a `System.Diagnostics.Metrics` counter, never logged with their IDs.
  - **Request bodies**: never logged.
  - **Mail**: message contents are never logged, including in Development (R8).
- **Test**: an API test captures every log line during setup, sign-in, a failed sign-in, recovery, email verification, submission, and import. It asserts that none contains the learner ID, the email, a code, the password, or the answer text.

## R15. Infrastructure as code

- **Decision**: `infra/main.bicep` describes what exists and what is added. ADR 0009 asks for Bicep "once there is more than one resource to manage", and the database makes that true. It covers:
  - the App Service app, with Always On, its settings, and 30-day log retention. The plan is shared with other sites, so it is named and not managed;
  - Azure Database for PostgreSQL flexible server: an existing server, where MathKX has its own database and a user that owns nothing else, or a new one, on the smallest burstable tier in Norway East, with 7-day backups and no geo-redundant backup, since that would copy data to another region;
  - Key Vault, holding the connection string and the mail provider's key, referenced from App Service settings (ADR 0009);
  - for a new server, a private network, so that the database has no address on the internet and only the web app reaches it. The alternative, the server's "allow Azure services" rule, lets any Azure customer try the password. It must be chosen when the server is created;
  - Application Insights' tables at 30 days. The web app reports to it, and its tables keep 90 days of their own, whatever the workspace says.
- **The owner's installation uses the PostgreSQL server the owner already pays for** (owner, 2026-12-16). It is in Norway East, with 7-day backups and no geo-redundant backup, as the privacy notice needs. It runs PostgreSQL 18: the backend tests and the end-to-end checks pass on it as on 17, and its certificate passes the full check that the connection asks for. The template asks which server to use and has no default, so that nobody creates one by accident.
- **New servers** (read 2026-12-16): Norway East was closed to new PostgreSQL servers in the web app's subscription. Opening it takes a support request.
- **Owner's step**: deploying the template creates paid Azure resources. It is the owner's action, in slice 9, and nothing in the earlier slices needs it (R6).
- **Alternatives**: portal clicks (not reproducible), and Terraform (ADR 0009 names Bicep).

## R16. Slicing into small pull requests

- **Decision**: nine slices, each one pull request with its own tests. Production keeps profiles off until slice 9 (R6), so a merged slice never shows learners a half-built profile. See plan.md, "Delivery in slices".
- **Why this order**:
  - Identity's proof comes first (R1).
  - Sign-in comes before the record, and the record before the import, which writes into it.
  - Recovery and email come after sign-in, and deletion, export, and the sweep after the record.
  - Production last, because only the owner can provision it.
