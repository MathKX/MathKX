# Walkthrough: profiles with a screen reader (spec 007), local

**Date**: 2026-12-17. **Who**: the implementing session (Claude Opus 5.5), not a learner and not a daily screen reader user. **What**: the screen reader part of T098, the steps of [quickstart.md](../../../specs/007-profiles-and-persistence/quickstart.md) "Walk through by hand", in Norwegian Bokmål and in English. The same steps by keyboard are in [the earlier record](2026-12-17-profiles-keyboard.md).

**Build**: `http://localhost:5080` with profiles on, against PostgreSQL 17 in a container. First on merge commit `a38add5` (PR 92), in English. Then with the fixes below, in both languages. In Norwegian, the parts after setup and recovery (guest work, deletion, email, and the notices) ran before the line break in finding 5 was made, and with everything else in place.

**Screen reader and browser**: NVDA 2026.3, the portable copy, in the language of the app, with Google Chrome at 1024 by 768 on Windows 11.

**Method**: a script pressed the keys, and NVDA got each one first, as it does for a learner: Tab, Enter, Space, Escape, the arrow keys, and Ctrl+Home. Each new screen was also read line by line with the down arrow. Instead of a voice, NVDA had one that writes down what it would say, at about the speed of speech, and notes what is cut off. So this shows the words, their order, and what is said twice, but nobody listened to it.

**Not done**: VoiceOver, Safari, a physical iPad, other screen readers, or a session with a learner who uses one.

## The steps

| Step | Result | Notes |
| --- | --- | --- |
| 1. Setup without email, after two answers as a guest | fixed | The questions were not read (finding 1), and the step ran into its title (finding 5) |
| 2. Second device | pass | Both questions are read with "Guest work" |
| 3. Draft and help | fixed | The help was not read (findings 2 and 3) |
| 4. Recovery code | pass | A used code gives "That ID and code don't match, or the code has been used before." |
| 5. Guest work on sign-in | pass | The question is read with its text and both answers, and Escape says nothing and does nothing |
| 6. Deletion | fixed | A refused password was said last (finding 4) |
| 7. Both languages | pass | The same result in each. Norwegian text is marked as Norwegian |

Also walked: email in setup and in settings, a wrong code, new recovery codes, a changed password, the download, "Sign out everywhere", recovery by an emailed code, a forgotten ID, the notices that stand in place of a page, a practice question, a check, and a lesson.

## Findings, fixed here

1. **The question itself was read as "blank".** This was heard in practice and in a check, and every question in the app is shown by the same component, so a learner who uses NVDA could not know what to answer. The words were there, but as an `aria-label` on a paragraph, which NVDA does not read. They are now hidden text. "Back to your question" in a lesson said only that, and now says which question.
2. **Counters and ten-frame cells were read as "blank"**, for the same reason. Each now says what it is, such as "9: empty" or "Counter 1, counted".
3. **"Next step" and "Another question" said nothing.** The focus stays on the button, so the learner did not hear that anything had changed. The step's text and the new question are now announced.
4. **In the deletion panel, the reason for a refused password came last.** NVDA first read all of what deletion means again, because it was the description of the group that has the password field. Now it is read once, when the panel opens.
5. **"Step 1 of 4Choose a password".** The step and the title were on two lines only by style. There is now a line break.

`src/web/tests/labels.test.ts` fails if a paragraph, a list item, or a plain container gets its words from an `aria-label` again.

## Findings to carry forward

About profiles:

- **Many errors and notices are said twice**, because they are announced and then take the focus as well. Keeping only one of the two is a risk until VoiceOver has been heard, so the iPad test should judge it.
- **Signing out with unsaved work** says "unavailable", and then nothing for up to 5 seconds. The keyboard walkthrough found the same.
- **Recovery codes are hard to take in by ear.** NVDA hands them to the voice in uneven pieces, such as "3YA 4D-S 36ZU". They can be read letter by letter, and downloaded.

Across the app:

- **"8 + ? = 10" in a heading or a link is read as "8 plus equals 10".** NVDA leaves out the question mark. The question itself says "8 plus what makes 10?".
- **After a reload, NVDA says only "MathKX"**, since every page has that title. The keyboard walkthrough found the same.
