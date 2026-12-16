# Data Model: Profiles, Recovery, and Persistence

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md) | **Research**: [research.md](research.md)

The tables follow design §6:
- one profile row is the only place an email exists;
- no learning row holds the learner ID or an email;
- every row under a profile is keyed by its internal ID and deleted with it in one cascade (FR-036).

Column names are PostgreSQL snake case. Times are `timestamptz`. Server-made IDs are UUIDs. IDs the app makes (delivery, run, and write IDs) are opaque `text` of at most 64 characters, because a guest ID made without `crypto.randomUUID` is not a UUID (R12).

## Accounts

### `profiles` (Identity's user table, renamed)

| Column | Type | Rules |
| --- | --- | --- |
| `id` | uuid | Internal ID; never leaves the server (design §1) |
| `user_name`, `normalized_user_name` | text | The learner ID, shown as `MKX-7K3P9QXD`; `normalized_user_name` is unique (R13) |
| `password_hash` | text | `PasswordHasher` V3, PBKDF2-HMAC-SHA512, 220,000 iterations (R2) |
| `security_stamp`, `concurrency_stamp` | text | Identity's; the stamp changes on every password change and reset |
| `verified_email` | text, null | A verified recovery address; not unique (ADR 0012) |
| `pending_email` | text, null | An address awaiting its code (DL-022) |
| `pending_email_since` | timestamptz, null | Discarded 7 days after this (FR-019) |
| `created_at` | timestamptz | |
| `last_sign_in_at` | timestamptz | Starts the 3-year inactivity clock (FR-032) |
| `deletion_requested_at` | timestamptz, null | In its deletion grace while set; deleted 7 days after it (FR-031) |
| `inactivity_notice_sent_at` | timestamptz, null | The notice is sent once (R9) |

- Identity's other columns (phone, two-factor, lockout, `email`, `normalized_email`, `email_confirmed`) exist and stay empty or false. ADR 0012 accepts them.
- **States**:
  - **active**: `deletion_requested_at` is null;
  - **in deletion grace**: set, and less than 7 days ago. No session of it is left. It answers only a sign-in, which clears it, and a password reset, which does not (FR-031);
  - **gone**: 7 days or more ago. It answers nothing, and the next sweep deletes it.

### `pending_setups`

| Column | Type | Rules |
| --- | --- | --- |
| `id` | uuid | |
| `token_hash` | bytea | SHA-256 of the setup token the page holds; unique |
| `normalized_user_name` | text | Reserved learner ID; unique; never equal to a profile's (R13) |
| `password_hash` | text | As `profiles` |
| `recovery_salt` | bytea | The set's salt (R3) |
| `recovery_digests` | bytea[] | The ten codes' hashes |
| `created_at` | timestamptz | Cannot be confirmed after 24 hours; swept then (FR-003) |

A row is inserted only when step 1's password is accepted. Before that, the offered ID is held by the page in a protected offer, and nothing is stored (R13; US1, scenario 2).

Confirming copies the hash and the codes into `profiles` and `recovery_codes`, creates the session, runs the import, and deletes this row, all in one transaction (DL-027).

### `recovery_codes`

| Column | Type | Rules |
| --- | --- | --- |
| `profile_id` | uuid | FK `profiles`, cascade |
| `slot` | smallint | 0 to 9; PK (`profile_id`, `slot`) |
| `salt` | bytea | Shared by the set (R3) |
| `digest` | bytea | |
| `used_at` | timestamptz, null | A used code never succeeds again (FR-013) |

A new set deletes every row of the profile and inserts ten, in one transaction.

### `email_codes`

| Column | Type | Rules |
| --- | --- | --- |
| `profile_id` | uuid | FK, cascade |
| `purpose` | text | `verify` or `reset`; PK (`profile_id`, `purpose`) |
| `salt`, `digest` | bytea | SHA-256 (R3) |
| `expires_at` | timestamptz | 15 minutes after sending |
| `wrong_tries` | smallint | At 3, the code is deleted, and a new one is needed |

- A new code of the same purpose replaces the old one.
- **No address is stored here** (FR-036). A `verify` code is deleted in the transaction that changes or cancels `pending_email`, and a `reset` code in the one that removes or replaces `verified_email` (R3). A code therefore only works while the address it was sent to is still the profile's.
- Send limits are counted in memory by the throttle (R5), not stored.

### `sessions`

| Column | Type | Rules |
| --- | --- | --- |
| `id` | uuid | |
| `profile_id` | uuid | FK, cascade |
| `token_hash` | bytea | SHA-256 of the cookie's token; unique (R4) |
| `kept` | boolean | "Keep me signed in on this device" |
| `created_at`, `last_used_at` | timestamptz | Expiry rules in R4 (FR-009) |

Settings shows the count and each `last_used_at` only (FR-012). No user agent, address, or device name is stored.

## The profile record

Every learning row carries:
- `profile_id` (FK, cascade);
- `provenance`, `own` or `guest-import` (FR-029);
- the write ID that created it, through `applied_writes`;
- `ordinal`, an identity column, on deliveries, lesson views, and check runs. It orders rows with the same time, and is never sent to the app.

Every key starts with `profile_id`, so an ID reaches only the profile's own rows. A delivery of a check run has an FK to it, and a position in a run has one delivery.

### `applied_writes`

| Column | Type | Rules |
| --- | --- | --- |
| `profile_id` | uuid | FK, cascade |
| `write_id` | text | PK (`profile_id`, `write_id`) |
| `kind` | text | For diagnosis only |
| `applied_at` | timestamptz | |
| `result` | jsonb, null | For an import, its `{ added, leftOut }`, returned again to a retry (R12) |

A write is applied and its ID inserted in one transaction. A write whose ID is already present returns its earlier success without changing anything (FR-022). A submission's write ID is its `submissionId`. An import has one write ID for the whole import.

### `deliveries`

| Column | Type | Rules |
| --- | --- | --- |
| `id` | text | The app's delivery ID; unique per profile |
| `purpose` | text | `practice` or `check` |
| `check_run_id`, `position` | text, smallint, null | Set when `purpose = check` |
| `definition_id`, `definition_version`, `seed` | text, int, text null | Indexed; the replay identity (FR-026, ADR 0004) |
| `generator_version`, `validator_name`, `validator_version` | int null, text, int | As resolved by the service, never as sent |
| `form`, `a`, `b`, `c`, `d` | text, int, int, int null, int null | The operands the service resolved from the identity |
| `started_at` | timestamptz | |
| `origin_lesson_id`, `repeat_of`, `repeat_reason` | text, null | As in the guest record (specs 003, 005) |
| `events` | jsonb | Ordered array, in the guest record's `Event` shape plus `writeId` on each, and on a submission or input guidance the service's full `ValidationResponse` as `response` (ADR 0008) |

- **Appending**: every change to a record locks the profile's row for its transaction, so changes to one record run one after the other: an overlapping retry waits and then finds its write applied. An event then appends and records its write ID.
- **A submission's event** carries the service's status and code from the same request (FR-023).
- **A support event's `reveals`** is the service's own (R12).

### `lesson_views`

| Column | Type | Rules |
| --- | --- | --- |
| `id` | text | The write ID for a view written by the app; a new ID for each view an import adds, since one import has one write ID (R12) |
| `lesson_id`, `language`, `at` | text, text, timestamptz | As spec 004 |

### `check_runs`

| Column | Type | Rules |
| --- | --- | --- |
| `id` | text | The app's run ID |
| `check_id`, `check_version`, `skill_id` | text, int, text | |
| `questions` | jsonb | The copy of the check's identities at start (spec 006) |
| `position`, `switch_at` | smallint, smallint null | |
| `started_at`, `finished_at`, `ended_at` | timestamptz, null for the last two | One unfinished run per skill (spec 006 FR-003) |
| `resume` | jsonb, null | The current question's screen state (`CheckResume`), with its position and the submission ID of a shown result. Cleared when the run moves on, finishes, or ends |
| `resume_seq` | bigint | A save is kept only if its `baseSeq` equals this; it then becomes this plus one (R11, FR-024) |

- **Changes**: the switch, the end, and moving on or finishing in the supported part arrive as writes. A valid answer in the independent part, and a skip in either, moves the run on or finishes it in its own transaction, so a question is never left answered but open (spec 006 FR-005).
- **A new run** of a skill that has an unfinished one ends the old run in the same transaction, as spec 006 FR-003 says. A partial unique index also allows one unfinished run per profile and skill.

### `practice_states`

| Column | Type | Rules |
| --- | --- | --- |
| `profile_id` | uuid | PK |
| `state` | jsonb | The practice screen and session (R11): skill, ladder, current delivery, draft, panels and steps, the submission ID of a shown result, resumable entry, the current session's delivery IDs, and the last finished session as delivery ID, repeat kind, and the service's event count at the finish. It holds no outcome or result |
| `seq` | bigint | As `resume_seq` |

A result or outcome the app sends in `state` is dropped. The record returns the shown result as the stored `response` of that submission. The app derives each session question's outcome with the same `derive` that "My work" uses, from the delivery's validated events, and for the finished session from only the events counted at the finish (R11, FR-023; spec 005).

## Pure rules in `MathKX.Profiles`

These are tested without a database:
- **`LearnerId`**: generation, normalization, display, and parsing (R13).
- **`PasswordPolicy`**: the length and the common-password list. It returns the broken rule as a code, `too-short` or `too-common` (FR-002).
- **`RecoveryCodes`**: generating a set, normalizing input, hashing, and matching (R3).
- **`EmailCode`**: generation, expiry, and tries.
- **`SessionLifetime`**: whether a session is alive at a time, and the cookie's `Max-Age` (R4).
- **`RetentionRules`**: what is due for deletion or notice at a time (R9).
- **`ImportMerge`**: the FR-030 resolution of two unfinished checks of a skill, and of two practice questions in progress (R12).
- **`FailureThrottle`**: the sliding windows (R5).

## The record as the app sees it

`GET /api/profile/record` and "Download my work" both return the guest record's shape (`PersistedState` in `src/web/src/state/store.tsx`), built from the rows above:
- `deliveries`;
- `lessonViews`;
- `checkRuns`, each with its deliveries;
- `session`, and the rest of the practice state;
- `learnerId`, so the app never shows one learner's record as another's.

The export adds `exportedAt`, and leaves out `language`, which is per browser (R10). Deliveries keep `provenance`, now `own` or `guest-import`. The app's type widens from `"guest"` to `"guest" | "own" | "guest-import"`, and every reader treats them alike (FR-025).

## The guest record (unchanged)

`mathkx.guest.v1` keeps its shape and schema version (specs 002 to 006). Two keys are added, neither about a profile:
- `mathkx.language.v1`: the language, per browser (R10);
- `mathkx.device.v1`: `{ "keepSignedIn": boolean }`, the last choice on this device. It is false when absent (FR-009).
