# Walkthrough: profiles by keyboard (spec 007), local

**Date**: 2026-12-17. **Who**: the implementing session (Claude Opus 5.5), not a learner. **What**: T098, the seven steps of [quickstart.md](../../../specs/007-profiles-and-persistence/quickstart.md) "Walk through by hand", in Norwegian Bokmål and in English, and the notices that stand in place of a page, which T097 left for this walkthrough.

**Build**: `http://localhost:5080` with profiles on, against PostgreSQL 17 in a container. First on merge commit `ff2d6fe` (PR 90), then again, all of it, with the fixes below. Profiles are off in production, so nothing was done there.

**Browser**: headless Chromium, as Playwright installs it, at 1024 by 768.

**Method**: a script pressed real keys (Tab, Shift+Tab, Enter, Space, the arrow keys, Escape, typing) and never clicked. At each stop it wrote down:
- what had the focus, with the role, name, description, and state that the browser gives a screen reader;
- every text that appeared in a live region;
- the page as it is read from the top, at each new screen.

The notices were brought on by stopping the app's requests, removing the session's cookie, and telling the page that its tab was hidden.

**Not done**: no screen reader was listened to. None is installed on the machine, and what the browser gives one does not show how it is spoken, in which order, or whether something is said twice. Also not done: a physical iPad, VoiceOver, or a learner session. T098 therefore stays open for the screen reader part. (Done later the same day: [the record](2026-12-17-profiles-screen-reader.md).)

## The steps

Both languages gave the same result at each step.

| Step | Result | Notes |
| --- | --- | --- |
| 1. Setup without email, after two answers as a guest | pass | Each step's heading takes the focus, and every control is reached in the order it is read |
| 2. Second device | fixed | Both questions were there, but nothing marked them as guest work (finding 4) |
| 3. Draft and help | pass | After a reload, the draft 17 and the help at its second step |
| 4. Recovery code | pass | The same code again gives "That ID and code don't match, or the code has been used before.", with the focus |
| 5. Guest work on sign-in | pass | The question has the focus, Escape does nothing, and neither answer is chosen. The later check continued, and the earlier one was listed as over, "3 not answered" |
| 6. Deletion | fixed | The sign-in cancelled it and said so, but closing that notice lost the focus (finding 2) |
| 7. Keyboard, both languages | fixed | Findings 1 to 3 |

Also walked: email in setup and in settings, a wrong code, new recovery codes, a changed password, the download, "Sign out everywhere", recovery by an emailed code, and a forgotten ID. All passed.

## Findings, fixed here

1. **A notice in place of the page left the keyboard nowhere.** This held for "Your work could not be loaded", "You are still signed in", "You were signed out.", and "your work is hidden for now". The notice was announced, but the next Tab could start far from its button, and after a retry that did not help, the focus was lost again. These notices now take the focus, and take it again when the retry did not help. When it did, the page's heading or question has it.
2. **Closing a notice above the page lost the focus.** This held for the cancelled deletion, work that could not be saved, and guest work that was left out. The page's heading now takes it.
3. **In setup, asking again for an ID lost the focus.** The step's heading now takes it.
4. **Guest work was not marked.** Setup promises that the work will be "marked as guest work", and the mark was stored, but "My work" did not show it. Each such question now has the tag "Guest work" / "Gjort uten å være innlogget". Checks and lesson views do not show it.
5. **The password rules were not read with the field.** In setup they stood as a text above the field, so a learner who tabs to it did not hear them. They are now the field's description, as in settings and recovery.

## Findings to carry forward

These hold across the app, not only for profiles, so they are left for a change of their own:

- **Text links look like text.** "I have a profile already", "Settings", "Privacy", and "Check my understanding" have the colour of the text around them and no underline. Only the pointer or the focus ring shows that they are links.
- **Every page has the title "MathKX".** A screen reader says the title when the learner comes back to the tab, and the browser's history lists it. It should name the page.
- **Opening a lesson leaves the focus nowhere.** The lesson's heading does not take it, as other pages' headings do.

About profiles, for the setup observation (T014) to judge:

- **"This browser has 2 questions. It will be added…"** reads oddly, because "It" means the work. The wording is the spec's (User Story 1), in both languages.
- **Settings are reached only from "My work".** Setup's last step and the notice about a cancelled deletion both say "in the settings", without a link.
- **Signing out with unsaved work** shows "Loading…" for up to 5 seconds. Nothing is announced and nothing has the focus until the question about the unsaved work appears.
