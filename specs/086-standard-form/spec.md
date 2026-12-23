# Feature Specification: Numbers in standard form

**Feature Branch**: `claude/topic-72`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 9 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.standard-form`, after powers and multiplying and dividing by 10, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Very large and very small numbers (Priority: P1)

A learner reads and writes large and small numbers in standard form, and knows what the exponent counts.

**Acceptance Scenarios**:

1. **Given** the lesson "Numbers in standard form", **Then** it says what standard form is; writes out 4.5 · 10³; writes 3 200 000 and 0.00072 in standard form; says that a negative exponent divides; and names the usual slips.
2. **Given** 4.5 · 10³ to write out:
   - **When** the learner answers 4500 or 4 500, **Then** the answer is correct.
   - **When** the learner answers 45 000, 450, 135, or 1000, **Then** the feedback says that the learner added as many zeros as the exponent says, put the digits in the wrong place, multiplied by the exponent, or gave the power of 10 alone.
3. **Given** 3 200 000 = 3.2 · 10ⁿ:
   - **When** the learner answers 6, **Then** the answer is correct.
   - **When** the learner answers 5, 7, or -6, **Then** the feedback says that the learner counted the zeros or the digits, or turned the sign.
4. **Given** 0.00072 = 7.2 · 10ⁿ:
   - **When** the learner answers -4, **Then** the answer is correct.
   - **When** the learner answers -3, -5, or 4, **Then** the feedback says that the learner counted the zeros or the decimals, or turned the sign.
5. **Given** a question, **When** the learner asks for help, **Then** the help starts with the number in front; multiplies or divides it by 10, one time after another; numbers the times; and gives the answer only on its last step.

### Edge Cases

- The number in front has one decimal or none, from 1.1 to 9.9. It is written out with exponents from 3 to 6. The exponents to find are from 3 to 8, and from -5 to -3.
- Left out are exponents that equal the number in front, as in 3000 = 3 · 10ⁿ, since the question gives the answer.
- The families: numbers to write out (356 questions), exponents of large numbers (528), and exponents of numbers less than 1 (267).
- The codes are judged by value: correct; added, when the number in front has a decimal, place, times, and power for a number written out; sign and zeros for an exponent; digits for that of a large number; decimals for that of a small one whose number in front has a decimal; and generic. A number in front without a decimal has as many zeros as its exponent, so zeros is then not a slip for a large number.

## Requirements

- **FR-001**: The content contract MUST register the question form `standard-form`, with generator `standard-form@1`, validator `standard-form-answer@1`, and codes `stdform.added`, `stdform.place`, `stdform.times`, `stdform.power`, `stdform.zeros`, `stdform.digits`, `stdform.decimals`, `stdform.sign`, and `stdform.generic`. A correct answer gets `stdform.correct`. The answer is a whole number, which may be negative. The generator takes `tenths` (`a`), the number in front in tenths; `exponent` (`b`); and `find` (`c`), 1 to write the number out and 2 to find the exponent.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `tens-ladder` MUST show the number in front, `first`, and then the `numbers` that come of multiplying it by 10 one time after another, or of dividing when `down` is 1, with their decimal marks under each other; then number the times, `counted`; and on the last step only, give the answer, `x`. The app MUST describe the ladder in words.
- **FR-004**: A lesson MUST be taken to show the answer when one equality has the number in front times its power of 10, or times or over 10 as many times, and also the number written out; or when it has a visual of this topic whose ladder passes the number, as that of 3.2 · 10⁶ passes 3.2 · 10³. The visual MUST also count as showing the number in front times or over 10.
- **FR-005**: The visual component MUST be `standard-form`, with `a`, `b`, and `c`, stepping through one question. `numbers.standard-form` MUST come after `numbers.powers`, `numbers.decimals-times-ten`, and `numbers.dividing-by-ten`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and a screen reader MUST be given the powers in words.
- **FR-007**: A whole number typed with a space between its thousands, as the app writes large numbers, MUST be read as that number in every topic whose answer is a whole number or a decimal, also before a unit, and an earlier record imported later MUST keep the guidance the learner got for one then; and a lesson MUST be able to write one, `$3 200 000$`.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Calculating with numbers in standard form, putting them in order, more than one decimal in front, and writing out a number less than 1 are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
