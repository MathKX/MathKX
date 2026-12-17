# Contract: The learner app with profiles

**Feature**: [spec.md](../spec.md) | **API**: [api.md](api.md) | **Research**: [research.md](../research.md) R10, R11

## Modes

`GET /api/session` runs at start, before the record loads:

| Answer | Mode | The record |
| --- | --- | --- |
| `profiles: "unavailable"` | Guest only | `mathkx.guest.v1`, exactly as today. No "Create a profile" or "Sign in" anywhere |
| `profiles: "available"`, not signed in | Guest | As above, with "Create a profile" and "Sign in" in the app bar |
| Signed in | Profile | `GET /api/profile/record`, in memory only; changes through the write queue (R11) |

- **`emailOffered: false`** (R8): setup has three steps, without the one for the address, and everything marked "with email" below is left out.
- **Profile mode** writes nothing about the profile to `localStorage`, `sessionStorage`, IndexedDB, or the page's URL (FR-010, SC-005).
- **Signing out** first waits for the queue (R11): up to 5 seconds for it to empty, then, if writes remain, a dialog says how many changes are not saved and offers "Try again" and "Sign out anyway". Then it ends the session, dispatches `clear`, empties the queue, and navigates to `/`.
- **A sign-out the service does not confirm** is never shown as one. The record is hidden, and the app says the learner is still signed in and offers "Try again". On a shared device, the cookie would otherwise sign the next learner in.
- **Every tab signs out together** (SC-005): signing out posts `signed-out` on a `BroadcastChannel` named `mathkx-session`, and every other tab of the app clears its record and navigates to `/` too. A tab that becomes visible again (`visibilitychange`, or `pageshow` from the back-forward cache) hides the record and asks `GET /api/session` before it shows it again. Only the answer to the newest of these requests counts. If the session has ended or belongs to another learner, it clears instead. This covers a tab that missed the message, such as one asleep on a shared iPad.
- **The test**: with "My work" open in two tabs, sign out in one. Both tabs, every storage area, and the DOM then hold no learner ID and none of the record's delivery IDs.

## Routes

| Route | Screen | Mode |
| --- | --- | --- |
| `/profile/new` | Setup, steps 1 to 4 (US1) | Guest |
| `/sign-in` | Sign-in, with "Keep me signed in on this device" and "I forgot my password or ID" (US2) | Guest |
| `/sign-in/recover` | "Forgotten password or ID": by recovery code, by email code, by address without the ID, and "I have none of these" (US3) | Guest |
| `/settings` | Email, recovery codes, password, devices, sign out everywhere, download, delete (US5) | Profile |
| `/privacy` | The privacy notice (FR-034) | Guest and profile |

- **Setup's step** is component state, not part of the route. A reload starts setup again, as the spec allows (US1, scenario 3).
- **A language switch** keeps the step, the ID, the typed password, and the email state, because none of them depends on the language (US6, scenario 1).

## Setup (US1)

1. **Choose a password.** The screen opens with `POST /api/setups`, which stores nothing (R13). In this order, it shows:
   - the learner ID, copyable;
   - "The ID is not secret…";
   - the password field, with the password rules as its description, and the password once more, with "Show the password". Two that differ are the second field's error, and nothing is sent.

   It links to the privacy notice and to sign-in.

   If the guest record has work, it shows how much and "It will be added to the new profile, marked as guest work." A refused password shows its rule as the field's error, and focus moves to the field. If the ID was taken meanwhile (409 `id-taken`), the new ID replaces it, and a live region says the ID has changed. The same happens when the page was open for longer than its offer lasts (404 `setup-expired`). If no ID can be offered (the service does not answer, or 429 `too-many-tries`), the screen says why and offers to try again.
2. **Keep your sign-in details.**
   - **The ID reminder**: "Copy" and "Download the ID reminder" (`mathkx-id.txt`: the ID and the sign-in address).
   - **Recovery codes**: apart from the reminder, "Download the codes" (`mathkx-recovery-codes.txt`), with the warning that the ID and one code are enough to take over the profile (FR-004).
   - **The honest sentence** (FR-005), shown here.
   - **What an unused profile comes to**: it is deleted after 3 years.
   - **The checkbox** "I have saved my ID", which "Continue" needs.
   - **"Keep me signed in on this device"**, unchecked unless `mathkx.device.v1` says otherwise.
   - **"Continue"** confirms with `POST /api/setups/confirm`, sending the guest record when there is one.

   On success, the guest record is removed from the browser, and the app fetches `GET /api/session` for the signed-in anti-forgery token before step 3 sends anything (R4).

   - **The guest work is refused** (413 `import-too-large`, 422 `invalid-write`): no profile is made. The screen says so and offers "Continue without the work", which leaves the work in the browser. The learner is not asked about it again before the next sign-in or reload.
   - **Another tab added to the guest work meanwhile**: nothing is removed, and the prompt below asks about it.
   - **No answer**: the profile may have been made. If `GET /api/session` says this learner is signed in, the guest work is sent once more as an import, which adds nothing twice and says what was left out, and setup goes on. If that import fails too, the work stays in the browser and the prompt below asks about it. If nobody is signed in, the learner tries again. A 404 `setup-expired` then does not tell whether the profile was made, so the screen says that it does not know, and offers both sign-in and a new start.
   - **The setup waited too long** (404 `setup-expired` on a first try): it starts again at step 1 and says why.
3. **Recovery email (optional, with email).** An address field, "Send code", and "Continue without email".
   - After sending: the code field, "Send a new code", and "Change the address", which edits the address on the code screen (FR-018).
   - Three wrong codes: "Send a new code" is the way on.
   - "Continue without email" is there at every stage, and goes on only once no address waits for its code on the service, also when it cannot be read whether one does.
4. **Done.** Signed in, with the confirmed address or where to add one later (with email), "Practise", and "Go to My work".

The ID, the password, and the codes are only in the page's own state, never in the browser's storage or the address. A learner who is signed in already does not get setup: its address shows the lessons.

Focus moves to each step's heading. Errors are announced in a live region, and take the focus: at the field when one is to blame, and otherwise at the message above the form (FR-038). The same holds for sign-in, recovery, and settings. A notice that stands in place of a page takes the focus too, and takes it again when trying again did not help. When a notice above the page is closed, the page's heading takes the focus.

## Signed in (US2)

- **Answers**: practice and checks call `POST /api/profile/submissions` (R10). Everything else is a queued write.
- **Saving**: a failed write shows spec 002's "could not be saved" notice and retries (R11). A write the service refuses is not retried; one sentence says that some work could not be saved, and the rest goes on.
- **Signed out on the server** (401): the app says "You were signed out." and offers "Sign in". After signing in, it sends what was not saved, reloads the record, and returns to the same route. Until that work is saved, the record is not shown, and "Try again" waits for it. Another learner starts at the lessons, because the route may name the first one's question or check.
- **"My work", summaries, replay, and checks**: unchanged, from the in-memory record. Texts with "this browser" are guest-only (R10). "Clear my work" is replaced by "Download my work" and "Delete my profile" in settings.
- **The app bar** shows "Signed in as MKX-…" and "Sign out". It does not show the ID on a page whose URL can be shared: there it says "Signed in". The ID shows on "My work", replay, the practice summary, a check run, and settings.

## Guest work on sign-in (US4)

- **The prompt**: after a sign-in, if the guest record has work, a dialog says how much and offers "Add it to the profile" or "Don't add it". It has no default button, and Escape does nothing (FR-028). It stands in place of the page, so no practice starts behind it, and it says that the work may be someone else's on a shared device.
- **The mark**: in "My work", each question that came from guest work has the tag "Guest work".
- **Add**: `POST /api/profile/imports`, then remove the guest record, then reload the record. If anything was left out, one sentence says how many.
- **Don't add**: remove the guest record.
- **Too large**: the guest record stays, and the dialog says so. "Add it to the profile" is then gone.
- **Not added for another reason**: the guest record stays, and the dialog says so and offers to try again, with the same write ID.
- **Decide later**: after either failure, a third button closes the dialog and keeps the guest record. The learner is asked again after the next sign-in or reload.
- **Other tabs**: once the guest record is gone, a tab that still shows it forgets it, so its next save cannot bring it back. A tab that still asks about it first asks `GET /api/session` whose session it is, and then loads the record again.
- **Covered like the page**: while the app checks whose session it is ("Modes"), the dialog is hidden and cannot be answered.

## Recovery (US3)

With email, the page asks "What do you have?" and shows one way at a time. The ID and the new password stay when the learner changes the way. Without it, the recovery code is the only way, and the last choice below is "I don't have the ID or the code".

- **By recovery code**: the ID, the code, and a new password, then "Sign in with your new password". Without an answer, the app says that the password may have been changed, because only the answer may be lost.
- **By email code** (with email): the ID, "Send a code", the code, and a new password. "I have a code already" opens the code field without sending, because a new code stops the old one.
- **A confirmed address, but not the ID** (with email): the address, then "If this address is on a profile, we have sent it a message.", and the fields for the ID and the code in that message, and a new password.
- **What the service does not tell**: it answers the same to an empty ID and to half an address as to a real one, so the app asks for these before it sends.
- **"I have none of these"**: the honest sentence and "Create a new profile". Nothing suggests that support can help (FR-017).

## Settings (US5)

Each change asks for the password where the spec says so, and confirms before anything irreversible:
- **The email** (with email): the confirmed address, and one that waits for its code with "Confirm", "Send a new code", "Change the address", and "Keep the old address", or "Continue without email" when there is no old one (FR-018). The page shows what the service last said, and loads it again after each change and after one that had no answer.
- **Removing the email**: says email recovery will be lost, before confirming.
- **New recovery codes**: shows them once, with the download. The file has the warning but not the ID, which is the other half of what it takes.
- **Password**: the current one and a new one. This device stays signed in.
- **Sign out everywhere**: as signing out, it first waits for the queue, and it is never claimed unless the service confirms it. "Try again" is still everywhere. If the session ended without that confirmation, the page says that the other devices may still be signed in.
- **Another learner signed in by another tab**: work, a change to the account, or a sign-out is never sent in their session, and their record and devices are never shown as this learner's.
- **Delete my profile**: the confirmation says signing in within 7 days cancels it, that the live data is deleted after 7 days, and that backups that hold it expire within 7 more days (R9). It names the ID, which signing in again takes, and asks for the password.
  - **Work not saved yet** is sent first, for at most 5 seconds, because a sign-in brings the record back. What cannot be saved does not stop the deletion.
  - **Afterwards**, the learner is signed out, at the lessons, with one notice that says when the profile is deleted and how to cancel it. A sign-in that cancels it says so, and says to change the password if someone else asked for it.
  - **No answer**: the app asks whether this session is alive, because a deletion ends every session. If it is, the page says that the profile is not being deleted. If not, the app says that it does not know, and that signing in again cancels the deletion.
- **Download my work**: waits for the queue as signing out does, and gives no file while some work would be missing from it. The file is the service's own, named with the date only, because the ID would show on a shared device.
- **Devices**: "2 devices" and each last-used date, and nothing more (FR-012).

## The privacy notice (FR-034)

The notice is a page of dictionary sections in both languages. It covers the six points of US6, scenario 4, and names the email provider the owner confirms (R8). It is linked from setup's step 1 and from the footer on every page. It also says what the browser itself keeps. Without email, it says nothing about addresses, codes sent by email, or a provider.

The notice comes with profiles: where they are unavailable, there is no footer, and `/privacy` shows the lessons. The owner's check of the notice (T102) is before profiles are turned on.

## Texts

- **New dictionary sections**: `profile`, `signIn`, `recover`, `settings`, `privacy`, and `profileErrors`, with one text per API error code.
- **Checks**: parity and literal checks as today (FR-037). The wording scan adds the guest-only rule for "this browser" texts.
