# Quickstart: Profiles, Recovery, and Persistence

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md)

How to run the feature locally and prove it works. Contracts: [api.md](contracts/api.md) and [app.md](contracts/app.md). The data model is in [data-model.md](data-model.md).

## Prerequisites

- .NET 10 SDK, Node 22, and Docker (for PostgreSQL; ADR 0008).
- One local database:

  ```powershell
  docker run --name mathkx-pg -e POSTGRES_PASSWORD=dev -p 127.0.0.1:5432:5432 -d postgres:17
  ```

- The connection string as a user secret, so it is never in the repository:

  ```powershell
  dotnet user-secrets --project src/backend/MathKX.Api set "ConnectionStrings:Profiles" "Host=localhost;Database=mathkx;Username=postgres;Password=dev"
  ```

- **Mail**: development uses the in-memory `OutboxMailer` (R8). In the Development environment only, each message is also written as a file to `src/backend/MathKX.Api/.dev-mail/`, which git ignores, so you can read a code there. The console says only that a message was written: no code or address appears in it or in a log.
- **Without email**: start the service with `--Mail:Enabled=false` to see the app as it is where there is no mail provider (R8).
- **Outside Development**, profiles have no email until Scaleway Transactional Email is configured: `Mail:Scaleway:SecretKey`, `Mail:Scaleway:ProjectId`, and `Mail:Scaleway:FromAddress` (and optionally `Region`, `fr-par` by default, and `FromName`). Messages leave after the answer, so a slow mail service never holds up a request.

## Run

```powershell
cd src/web; npm run build; cd ../backend; dotnet run --project MathKX.Api
```

The service applies migrations at start (R6), and `GET /api/session` reports `profiles: "available"`. Without the user secret, it reports `"unavailable"`, and the app is the guest app of today.

## Prove it

| What | How | Expected |
| --- | --- | --- |
| Identity without email (R1) | `dotnet test --filter Category=IdentityProof` | Create, check the password, find by a normalized ID: all pass against PostgreSQL |
| Every rule in isolation | `dotnet test src/backend/MathKX.Profiles.Tests` | Learner ID, password policy, codes, session lifetime, retention, import merge, throttle |
| The API against the database | `dotnet test src/backend/MathKX.Api.Tests` | Profile contract tests and the existing guest ones |
| SC-002, every rejection | The API tests' `RejectionTests` | An ID alone, a wrong password, a used or another profile's code, an expired or wrong email code, and a revoked or expired session all fail |
| SC-006, throttling | `ThrottleTests` with `FakeTimeProvider` | 100 tries on one ID from many addresses, and from one address on many IDs, are slowed. The right password works after the wait |
| FR-035, logs | `LogPrivacyTests` | No learner ID, email, code, password, or answer in any captured log line, in the Development environment too |
| The app | `cd src/web; npm test` | Write mapping, the queue (retried and refused writes), resume with a 409, the conditional wording, sign-out clearing in every tab, and the dictionaries |
| End to end | `npm run e2e` with the service on port 5080 and a database | `e2e/profiles.spec.ts` on the desktop and iPad projects, in both languages |

## Walk through by hand

1. **Setup** (SC-001): as a guest, answer two questions. Create a profile without email, then sign out.
2. **Second device** (US2): in a second browser profile, sign in. Both questions are in "My work", marked as guest work.
3. **Draft** (US2, scenario 5): type a draft, reload, and find the draft. Open help, reload, and help is still open at its step.
4. **Recovery code** (US3): sign out, and reset the password with a recovery code. Try the same code again: it fails.
5. **Guest work on sign-in** (US4): as a guest in a fresh browser, start a check. Sign in to a profile that also has an unfinished check of the skill. Choose "Add it to the profile": the later check continues, and the earlier one shows its summary.
6. **Deletion** (US5): delete the profile, then sign in again: the deletion is cancelled, and the app says so.
7. **Keyboard and screen reader** (SC-008): repeat 1 and 4 with the keyboard only, in Norwegian Bokmål and in English.

Record findings, not scores, in `docs/reviews/walkthroughs/`, as earlier walkthroughs do.
