# Contract: The profile service API

**Feature**: [spec.md](../spec.md) | **Data model**: [data-model.md](../data-model.md)

## General rules

- **JSON bodies**: every value that is a learner ID, password, code, email, or answer goes in a JSON body, never in a path or query (FR-035).
- **Errors**: problem details, as the existing API returns them (`Problems.cs`), with a stable `code`. The app maps each code to a dictionary text.
- **Anti-forgery**: every state-changing request below needs `X-MathKX-CSRF` with the token from `GET /api/session`. Without it, the answer is 400 `csrf` (R4).
- **Signed-in routes** (`/api/profile/*`): without a live session, the answer is 401 `signed-out`.
- **Profiles off**: without a database, every route here except `GET /api/session` answers 404 (R6).
- **Throttled routes** answer 429 `too-many-tries` (R5).
- **Guest routes are unchanged**: `/api/validations`, instances, steps, and the others. They set no cookie and store nothing (FR-027).

## Session

| Route | Body | Answer |
| --- | --- | --- |
| `GET /api/session` | — | `{ profiles: "available" \| "unavailable", signedIn, learnerId?, kept?, csrf }` |
| `POST /api/session` | `{ learnerId, password, keep }` | 200 with the session cookie and `{ learnerId, cancelledDeletion }`; 401 `no-match` for a wrong ID or password alike (FR-006); 429 |
| `DELETE /api/session` | — | 204; deletes this session's row and expires the cookie (FR-010) |
| `POST /api/profile/sessions/end-all` | — | 204; deletes every session, this one included (FR-011) |

- A sign-in during the deletion grace clears `deletion_requested_at` and returns `cancelledDeletion: true` (FR-031).
- A sign-in updates `last_sign_in_at`, clears `inactivity_notice_sent_at`, and rehashes the password if needed (R2).

## Setup (FR-001 to FR-005, DL-027)

| Route | Body | Answer |
| --- | --- | --- |
| `POST /api/setups` | — | 201 `{ setupToken, learnerId }`: a pending setup that reserves the ID; 429 after 20 in an hour from one network address |
| `POST /api/setups/password` | `{ setupToken, password }` | 200 `{ recoveryCodes: string[10] }`; 400 `too-short` or `too-common`, and nothing is stored; 404 `setup-expired` |
| `POST /api/setups/confirm` | `{ setupToken, keep, guestRecord? }` | 200 with the session cookie and `{ learnerId, import: { added, leftOut } }`; 404 `setup-expired`; 409 `no-password`; 413 `import-too-large` |

- **Step 1** opens with `POST /api/setups`, so the learner sees the ID they will get before the password field (US1, scenario 1). The password then goes to `POST /api/setups/password`. A refused password leaves the setup without one (US1, scenario 2). A second try may follow.
- **The page keeps** the setup token, the learner ID, and the codes in memory only. Closing the tab loses them, and the setup expires (US1, scenario 3).
- **Confirm** creates the profile, the ten code rows, the session, and the import (R12) in one transaction, or none of them (FR-003).

## Recovery (FR-013 to FR-017)

| Route | Body | Answer |
| --- | --- | --- |
| `POST /api/recovery/code` | `{ learnerId, recoveryCode, newPassword }` | 204; 400 `no-match` for a wrong ID, a used code, or another profile's code alike; 400 `too-short`/`too-common`; 429 |
| `POST /api/recovery/email-code` | `{ learnerId, language }` | 202 always; sends a reset code if the profile has a verified email (FR-014) |
| `POST /api/recovery/email` | `{ learnerId, emailCode, newPassword }` | 204; 400 `no-match` or `code-expired`; 429 |
| `POST /api/recovery/forgotten-id` | `{ address, language }` | 202 always (FR-015) |

- **A successful reset**:
  - deletes every session of the profile (FR-016);
  - changes the security stamp;
  - uses up the code;
  - sends the notice to a verified address.
- **The browser that completed it** is not signed in, and the app signs in again with the new password.
- **`forgotten-id`** sends one message to the address, listing every active profile verified with it, each with its own fresh `reset` code (FR-015). The answer is the same whether or not any profile matched.

## Settings (FR-011, FR-012, FR-018, FR-019, FR-031, FR-033)

| Route | Body | Answer |
| --- | --- | --- |
| `GET /api/profile/settings` | — | `{ learnerId, email: { verified?, pending? }, devices: { count, lastUsed: string[] } }` |
| `POST /api/profile/email` | `{ address, language }` | 202; sets `pending_email` and sends a `verify` code; the verified address is unchanged (DL-022) |
| `POST /api/profile/email/verify` | `{ code }` | 200; the pending address becomes the verified one; 400 `no-match` or `code-expired`; after 3 wrong tries, `code-expired` |
| `DELETE /api/profile/email/pending` | — | 204; cancels a pending change |
| `DELETE /api/profile/email` | — | 204; removes the verified and any pending address |
| `POST /api/profile/password` | `{ currentPassword, newPassword }` | 204; ends every other session (FR-011); 400 `no-match`, `too-short`, `too-common` |
| `POST /api/profile/recovery-codes` | `{ password }` | 200 `{ recoveryCodes: string[10] }`; every earlier code stops working |
| `GET /api/profile/export` | — | 200, `application/json`, `Content-Disposition: attachment`: the record plus `learnerId` (FR-033) |
| `POST /api/profile/deletion` | `{ password }` | 204; sets `deletion_requested_at`, ends every session (FR-031) |

## The record (FR-021 to FR-026)

| Route | Body | Answer |
| --- | --- | --- |
| `GET /api/profile/record` | — | The record in the guest record's shape ([data-model.md](../data-model.md), "The record as the app sees it"), with `practiceStateSeq` and each run's `resumeSeq` |
| `POST /api/profile/writes` | `{ writes: Write[] }`, at most 50 | 200 `{ applied: writeId[] }`; applied in order, in one transaction |
| `POST /api/profile/submissions` | `{ deliveryId, submissionId, originalText }` | 200 `ValidationResponse`, recorded as the delivery's event; a retry with the same `submissionId` returns the stored result |
| `PUT /api/profile/practice-state` | `{ seq, state }` | 204; ignored if `seq` is not higher than the stored one |
| `PUT /api/profile/check-runs/{runId}/resume` | `{ seq, resume }` | As above |
| `POST /api/profile/imports` | `{ writeId, guestRecord }` | 200 `{ added, leftOut }`; 413 `import-too-large` |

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
