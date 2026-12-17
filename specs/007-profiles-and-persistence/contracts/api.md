# Contract: The profile service API

**Feature**: [spec.md](../spec.md) | **Data model**: [data-model.md](../data-model.md)

## General rules

- **JSON bodies**: every value that is a learner ID, password, code, email, or answer goes in a JSON body, never in a path or query (FR-035).
- **Errors**: problem details, as the existing API returns them (`Problems.cs`), with a stable `code`. The app maps each code to a dictionary text.
- **Anti-forgery**: every state-changing request below needs `X-MathKX-CSRF` with the token from `GET /api/session`. Without it, the answer is 400 `csrf` (R4). The token belongs to the identity that fetched it, so the app fetches `GET /api/session` again after every sign-in, setup confirmation, sign-out, and 401, before it sends anything else.
- **Signed-in routes** (`/api/profile/*`): without a live session, the answer is 401 `signed-out`.
- **Profiles off**: without a database, every route here except `GET /api/session` answers 404 (R6).
- **No email**: without a mailer, every route under `/api/profile/email`, and `/api/recovery/email-code`, `/email`, and `/forgotten-id`, answers 404 (R8).
- **Throttled routes** answer 429 `too-many-tries` (R5).
- **Guest routes are unchanged**: `/api/validations`, instances, steps, and the others. They set no cookie and store nothing (FR-027).

## Session

| Route | Body | Answer |
| --- | --- | --- |
| `GET /api/session` | — | `{ profiles: "available" \| "unavailable", signedIn, learnerId?, kept?, csrf, emailOffered }`; `emailOffered` is whether a profile can have an email address (R8), and with profiles off there is neither that nor `csrf` |
| `POST /api/session` | `{ learnerId, password, keep }` | 200 with the session cookie and `{ learnerId, cancelledDeletion }`; 401 `no-match` for a wrong ID or password alike (FR-006); 429 |
| `DELETE /api/session` | — | 204; deletes this session's row and expires the cookie (FR-010) |
| `POST /api/profile/sessions/end-all` | — | 204; deletes every session, this one included (FR-011) |

- A sign-in during the deletion grace clears `deletion_requested_at` and returns `cancelledDeletion: true` (FR-031). After the grace, the profile answers as an unknown ID, whether or not the sweep has run (R9).
- A sign-in updates `last_sign_in_at`, clears `inactivity_notice_sent_at`, and rehashes the password if needed (R2).

## Setup (FR-001 to FR-005, DL-027)

| Route | Body | Answer |
| --- | --- | --- |
| `POST /api/setups` | — | 200 `{ offer, learnerId }`; stores nothing (R13); 429 after 20 in an hour from one network address |
| `POST /api/setups/password` | `{ offer, password }` | 201 `{ setupToken, recoveryCodes: string[10] }`: the pending setup, created now; 400 `too-short` or `too-common`, and nothing is stored; 404 `setup-expired` for an offer older than an hour; 409 `id-taken` with a new `{ offer, learnerId }` |
| `POST /api/setups/confirm` | `{ setupToken, keep, guestRecord? }` | 200 with the session cookie and `{ learnerId, import: { added, leftOut } }`; 404 `setup-expired`; 413 `import-too-large` or 422 `invalid-write` for the guest record, and the pending setup can then be confirmed again |

- **Step 1** opens with `POST /api/setups`, so the learner sees the ID they will get before the password field (US1, scenario 1). Nothing is stored until the password goes to `POST /api/setups/password` and is accepted. A refused password leaves no setup (US1, scenario 2), and a test checks the database after it. A second try may follow with the same offer.
- **The page keeps** the offer, the setup token, the learner ID, and the codes in memory only. Closing the tab loses them, and the setup expires (US1, scenario 3).
- **Confirm** creates the profile, the ten code rows, the session, and the import (R12) in one transaction, or none of them (FR-003).

## Recovery (FR-013 to FR-017)

| Route | Body | Answer |
| --- | --- | --- |
| `POST /api/recovery/code` | `{ learnerId, recoveryCode, newPassword, language }` | 204; 400 `no-match` for a wrong ID, a used code, or another profile's code alike; 400 `too-short`/`too-common`; 429 |
| `POST /api/recovery/email-code` | `{ learnerId, language }` | 202 always; sends a reset code if the profile has a verified email (FR-014) |
| `POST /api/recovery/email` | `{ learnerId, emailCode, newPassword, language }` | 204; 400 `no-match` for a wrong ID, a wrong code, or no code at all; 400 `code-expired` for a code past its 15 minutes, and at the third wrong try, which deletes it; 429 |
| `POST /api/recovery/forgotten-id` | `{ address, language }` | 202 always (FR-015) |

- **A successful reset**:
  - deletes every session of the profile (FR-016);
  - changes the security stamp;
  - uses up the code;
  - sends the notice to a verified address, in the request's `language` (FR-037).
- **The browser that completed it** is not signed in, and the app signs in again with the new password.
- **The new password is checked first**: a refused one uses up neither the code nor a try.
- **A profile in its deletion grace** can be reset as any other, so a learner whose password someone else changed can sign in. The reset does not cancel the deletion; the sign-in does (FR-031). After the 7 days, it answers as an unknown ID.
- **`forgotten-id`** sends one message to the address, listing every profile verified with it, each with its own fresh `reset` code (FR-015). The answer is the same whether or not any profile matched. Addresses match without regard to case; the message goes to the address as the profiles have it.
- **Messages leave after the answer**, from a queue in the service, so the time of an answer does not tell whether a message was sent. Past the send limits (R3), these routes still answer 202 and send nothing.

## Settings (FR-011, FR-012, FR-018, FR-019, FR-031, FR-033)

| Route | Body | Answer |
| --- | --- | --- |
| `GET /api/profile/settings` | — | `{ learnerId, email: { verified?, pending? }, devices: { count, lastUsed: string[] } }`; the devices signed in now, the latest used first. `email` holds only what is set |
| `POST /api/profile/email` | `{ address, language }` | 202; sets `pending_email`, deletes any earlier `verify` code, and sends a new one; the verified address is unchanged (DL-022); 400 `invalid-email`; 429 `too-many-tries` past the send limits (R3), and nothing changes |
| `POST /api/profile/email/verify` | `{ code }` | 200; the pending address becomes the verified one, and any `reset` code sent to the old one is deleted; 400 `no-match` for a wrong code; 400 `code-expired` for an expired code, at the third wrong try, or with no code or pending address; 429 |
| `DELETE /api/profile/email/pending` | — | 204; cancels a pending change and deletes its `verify` code |
| `DELETE /api/profile/email` | — | 204; removes the verified and any pending address, and deletes every email code of the profile |
| `POST /api/profile/password` | `{ currentPassword, newPassword }` | 204; ends every other session (FR-011); 400 `no-match`, `too-short`, `too-common`; 429 |
| `POST /api/profile/recovery-codes` | `{ password }` | 200 `{ recoveryCodes: string[10] }`; every earlier code stops working; 400 `no-match`; 429 |
| `GET /api/profile/export` | — | 200, `application/json`, `Content-Disposition: attachment` with a file name of the date only, such as `mathkx-2026-12-15.json`: the record plus `exportedAt` (FR-033) |
| `POST /api/profile/deletion` | `{ password }` | 204; sets `deletion_requested_at`, ends every session, this one included, and expires the cookie (FR-031); 400 `no-match`; 429 |

## The record (FR-021 to FR-026)

| Route | Body | Answer |
| --- | --- | --- |
| `GET /api/profile/record` | — | The record in the guest record's shape ([data-model.md](../data-model.md), "The record as the app sees it"), with `learnerId`, `practiceStateSeq`, each run's `resumeSeq`, and the validated `shownResult` for practice and for each run's resume |
| `POST /api/profile/writes` | `{ writes: Write[] }`, at most 50 | 200 `{ applied: writeId[] }`; applied in order, in one transaction; 422 `{ code, writeId }` names the refused write, and nothing in the batch is applied; 400 `invalid-writes` without `writes` or with more than 50 |
| `POST /api/profile/submissions` | `{ deliveryId, submissionId, originalText }` | 200 `ValidationResponse`, recorded as the delivery's event; a retry with the same `submissionId` returns the stored result; 422 `{ code }` when it is refused |
| `PUT /api/profile/practice-state` | `{ baseSeq, upToSeq?, state }` | 200 `{ seq }` when `baseSeq` is the stored number, or when the stored number is from `baseSeq` to `upToSeq`; otherwise 409 `stale-state` with `{ seq }`, and nothing is kept (R11); 422 `{ code }` when the state is refused |
| `PUT /api/profile/check-runs/{runId}/resume` | `{ baseSeq, upToSeq?, resume }` | As above |
| `POST /api/profile/imports` | `{ writeId, guestRecord }` | 200 `{ added, leftOut }`; a retry with the same `writeId` returns the stored answer (R12); 413 `import-too-large`; 400 `invalid-request` for a body that is not JSON; 422 `invalid-write` for a record that is not a guest record, such as one without `deliveries` |

- **What an import counts**: `added` and `leftOut` count practice questions, self-checks, and lesson views. A check counts once, with its questions. An item that an earlier import already added is in neither number, unless the guest has gone on with it since: then it counts as added, or as left out when the profile has gone on with it too.
- **A body over 2 MiB** is read to its end, up to 16 MiB, before the 413. A browser that is answered while it still sends reports a lost connection instead.

### `Write`

Every write has `writeId` and `kind`:

| `kind` | Fields | Effect |
| --- | --- | --- |
| `delivery` | `id`, `purpose`, `identity`, `startedAt`, `originLessonId?`, `repeatOf?`, `repeatReason?`, `checkRunId?`, `position?` | Resolves the identity with `InstanceResolver`; stores the service's operands and versions; 422 `unresolvable` if it does not resolve |
| `event` | `deliveryId`, `event` (support, challenge request, skipped, or ended) | Appends; `reveals` on a step is the service's own (R12) |
| `lesson-view` | `lessonId`, `language`, `at` | Inserts |
| `check-run` | `id`, `checkId`, `checkVersion`, `skillId`, `questions`, `startedAt` | Inserts; ends an unfinished run of the same skill (spec 006 FR-003) |
| `check-run-change` | `runId`, `position?`, `switchAt?`, `finishedAt?`, `endedAt?` | Updates; never moves `switchAt` once set (spec 006) |

- **Submissions and input guidance** go only through `POST /api/profile/submissions`. Their `originalText` is validated there, so a result is never accepted from the app (FR-023).
- **Retries**: a write whose ID was already applied is listed in `applied` again and changes nothing.
- **IDs**: delivery, run, and write IDs are opaque strings of at most 64 characters, as the app makes them (R12).
- **Resume state holds no results**: a `state` or `resume` field that carries an outcome or a validation result is dropped. The record returns a shown result as the stored validation response, and the app derives outcomes from the deliveries' validated events, a finished session's from the events counted at its finish. The service counts them when it first saves that `finishedAt`, and ignores a count the app sends (R11).
- **A check run moves forward only**: a `delivery` with a `checkRunId` is the check's own question at the run's current position, and its first delivery. A question the run has left takes no more answers, events, or resume states (`not-current`), and a finished or ended run takes nothing at all (`run-over`). A retry of something already applied still succeeds.
- **What moves a check run on**:
  - **In the independent part**, the service moves the run itself when it records a valid answer, in the same transaction, so the answer is the question's only one even if the tab closes or another tab answers too (spec 006 FR-005). After the last question it sets `finishedAt`. Input guidance leaves the question open.
  - **A `skipped` event** does the same, in either part.
  - **In the supported part**, the learner chooses "Next question" or "See summary", and the app sends `check-run-change` with `position` or `finishedAt`. It is refused (`invalid-write`) until the question has a submission.
  - **Moving on** clears `resume`. A `position` the run has already reached changes nothing.

### The codes of a 422

A refused request fails again if it is sent again, so the app does not retry it (R11).

| Code | Meaning |
| --- | --- |
| `invalid-write` | A field is missing, malformed, or does not fit the record as it is |
| `id-used` | The delivery, run, or submission ID already names something else in this profile |
| `unresolvable` | The identity does not resolve to a question, or no longer to the one that was delivered |
| `unknown-delivery`, `unknown-run` | This profile has no such delivery or run; another profile's is unknown too |
| `unknown-check` | No such check version, or another skill or other questions than it has |
| `unknown-lesson`, `unknown-step` | No such lesson, or the question has no such help or explanation step |
| `run-over` | The check run is finished or ended |
| `not-current` | The check run has moved on from that question, perhaps in another tab |
| `invalid-state` | A resume state with a value the app never makes, or a finished question that counts more events than its delivery has |

### The resume states

- **`state`** (practice): `{ skillId, ladder: { current, pending }, currentDeliveryId, draft, helpOpen, helpStep, explanationOpen, explanationStep, shownSubmissionId, resumable, session: { current: deliveryId[], last: { finishedAt, questions: { id, repeat, events }[] } } }`. The ladder's entries are content, so the record adds them and the app does not send them.
- **`resume`** (a check run): `{ position, draft, helpOpen, helpStep, explanationOpen, explanationStep, shownSubmissionId }`. It belongs to the question at `position`, which must be the run's current one. The app never clears it: moving on, finishing, and ending do.
- **Every delivery a state names** must already be stored, so the app saves a state after the writes it depends on.
- **`upToSeq`** is sent only by a page that is closing. Its writes and its last save leave at once, on requests of their own, so such a save also waits up to about 3 seconds for a delivery, a run, or a position that has not arrived (R11).
- **`shownResult`** for a check run is returned in the supported part only, as an answer in the independent part shows no result before the summary (spec 006).

## Messages (FR-020, FR-037)

Each message is in the language of the request that caused it. The inactivity notice is in both.

| Message | Carries |
| --- | --- |
| Verification code | The address, the code |
| Reset code by learner ID | The address, the learner ID, the code |
| Forgotten ID | The address, and for each profile its learner ID and its code |
| Notice after a reset | The address, the learner ID, the time |
| Inactivity notice, 30 days before | The address, the learner ID, the date of deletion |

No message carries a link with a token, a password, or any learning data (ADR 0013).
