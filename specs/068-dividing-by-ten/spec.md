# Feature Specification: Dividing by 10 and 100

**Feature Branch**: `claude/topic-54`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 150, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places dividing by 10 and 100 in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.dividing-by-ten`, after `numbers.decimals-times-ten` and `numbers.division`, with one lesson, four exercise families, and one self-check. It is the other direction of [spec 067](../067-decimals-times-ten/spec.md) and uses its table of places.

## User Scenarios & Testing

### User Story 1 – A number divided by 10 or 100 (Priority: P1)

A learner divides a number by 10 or 100 by moving every digit one or two places to the right: 35 : 10 = 3.5, 24.6 : 10 = 2.46, 8 : 100 = 0.08.

**Acceptance Scenarios**:

1. **Given** the lesson "Dividing by 10 and 100", **Then** it works a whole number by 10, a number with one decimal by 10, and a whole number by 100, where zeros fill the ones and the tenths; says why the digits move; and names the usual slips.
2. **Given** 205 : 100:
   - **When** the learner answers 2.05, or 2.050, **Then** the answer is correct.
   - **When** the learner answers 205, **Then** the feedback says that it is the same number.
   - **When** the learner answers 20500, **Then** the feedback says that the number must become less.
   - **When** the learner answers 20.5, **Then** the feedback asks for the zeros in 100.
   - **When** the learner answers 2.5, **Then** the feedback says that the zero inside 205 is gone.
   - **When** the learner answers 2, **Then** the feedback says that digits are missing at the end.
   - **When** the learner answers 105, **Then** the feedback says that 100 was subtracted.
3. **Given** a question, **When** the learner asks for help, **Then** the help writes the digits in a table of places; then says how many places each one moves; and only on its last step writes them on their new places and gives the answer.

### Edge Cases

- The number divided has at most three digits, is whole or has one decimal, and does not end in a zero. So 30 : 10 and 240 : 100 are not asked.
- A number with a decimal is divided by 10 only, since the answer has at most two decimals.
- When the answer is less than 1, the last step writes 0 in the ones, and below a tenth in the tenths too, and says so.
- The families: whole numbers below 100 by 10 (90 questions); numbers below 100 with one decimal by 10 (900); whole numbers above 100 by 100 (810); and whole numbers below 100 by 100 (90). The last is a family of its own because it needs zeros, and would otherwise be drawn once in ten times.
- The codes are judged by value and in order: correct, unchanged, greater, places, zero, dropped, subtracted, and generic. None of the slips is ever right. A family declares `placequot.zero` only when its numbers can have a zero inside.

## Requirements

- **FR-001**: The content contract MUST register the question form `place-quotient`, with generator `place-quotient@1`, validator `place-quotient-answer@1`, and codes `placequot.unchanged`, `placequot.greater`, `placequot.places`, `placequot.zero`, `placequot.dropped`, `placequot.subtracted`, and `placequot.generic`. A correct answer gets `placequot.correct`. The question gives `a` and `b` in hundredths, so 10 is 1000 and 100 is 10000. The generator takes `first` (`a`), `places`, how many decimals it has, and `zeros`, 1 for 10 and 2 for 100.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `place-shift-right` MUST have the three steps of `place-shift` (spec 067), with the digits moving to the right. The app MUST show it in the same table and say the arrows in words.
- **FR-004**: The visual component MUST be `place-quotient`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the division, also as a fraction, equal to its result; when it writes the answer times `b` equal to `a`; or when it has a visual that shows the same division, the answer times `b`, or the fraction `a/b` beside its decimal, also as the tenths or hundredths another fraction is cut into. The division written as a fraction without a result, as 35/10, shows nothing. A visual of this form shows the answer to a question on the same fraction and its decimal (specs 065 and 066) too.
- **FR-006**: `numbers.dividing-by-ten` MUST come after `numbers.decimals-times-ten` and `numbers.division`, and have four rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with each language's decimal mark and division sign.

## Success Criteria

- **SC-001**: A learner can practise all four families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Numbers that end in a zero, answers with three decimals, dividing by 1000, and multiplying by 0.1 are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
