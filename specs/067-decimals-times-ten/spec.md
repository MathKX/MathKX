# Feature Specification: Multiplying Decimals by 10 and 100

**Feature Branch**: `claude/topic-53`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 149, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places multiplying decimals by 10 and 100 in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.decimals-times-ten`, after `numbers.place-value` and `numbers.adding-decimals`, with one lesson, four exercise families, and one self-check. It answers with a decimal, as in [spec 061](../061-adding-decimals/spec.md), and joins place value ([spec 027](../027-place-value/spec.md)) to the decimals.

## User Scenarios & Testing

### User Story 1 – A decimal times 10 or 100 (Priority: P1)

A learner multiplies a decimal by 10 or 100 by moving every digit one or two places to the left: 3.5 · 10 = 35, 0.47 · 10 = 4.7, 6.2 · 100 = 620.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying decimals by 10 and 100", **Then** it works tenths times 10, hundredths times 10, and tenths times 100, where a zero fills the ones place; says why the digits move; and names the usual slips.
2. **Given** 3.5 · 10:
   - **When** the learner answers 35, or 35.0, **Then** the answer is correct.
   - **When** the learner answers 3.50, **Then** the feedback says that it is the same number as 3.5.
   - **When** the learner answers 0.35, **Then** the feedback says that the number must become greater.
   - **When** the learner answers 350, **Then** the feedback asks for the zeros in 10.
   - **When** the learner answers 30.5, **Then** the feedback says that the digits after the point must move too.
   - **When** the learner answers 13.5, **Then** the feedback says that the numbers were added.
3. **Given** a question, **When** the learner asks for help, **Then** the help writes the digits in a table of places; then says how many places each one moves; and only on its last step writes them on their new places and gives the answer.

### Edge Cases

- The decimal is below 10, has one or two digits after the point, and is never a whole number.
- The zeros before the first digit of 0.07 are written in the table, but the arrows are only under the digits from the first that is not a zero.
- With tenths times 100, no digit moves to the ones place, and the last step fills it with a 0 and says so.
- The families: tenths times 10 (90 questions); hundredths times 10 (900); hundredths times 100 (900); and tenths times 100 (90). The last is a family of its own because it would otherwise be drawn once in eleven times.
- The codes are judged by value and in order: correct, unchanged, smaller, places, parts, added, and generic. None of the slips is ever right.

## Requirements

- **FR-001**: The content contract MUST register the question form `decimal-shift`, with generator `decimal-shift@1`, validator `decimal-shift-answer@1`, and codes `decshift.unchanged`, `decshift.smaller`, `decshift.places`, `decshift.parts`, `decshift.added`, and `decshift.generic`. A correct answer gets `decshift.correct`. The question gives `a` and `b` in hundredths, so 10 is 1000 and 100 is 10000. The generator takes `first` (`a`), `places`, how many decimals it has, and `zeros`, 1 for 10 and 2 for 100.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `place-shift` MUST have three steps: the digits, `first`, from the place `top`; then how many places each `moves`; and on the last step only, the digits after the move, `second`, and the answer `x`. The app MUST show it as a table whose rows and columns have names, and say the arrows in words.
- **FR-004**: The visual component MUST be `decimal-shift`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the product, in either order, equal to its result, or has a visual of the same question.
- **FR-006**: `numbers.decimals-times-ten` MUST come after `numbers.place-value` and `numbers.adding-decimals`, and have four rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with each language's decimal mark. The example of how to write a decimal answer MUST be a number no decimal question can have as its answer. It becomes 40.25, since 4.05 · 10 is 40.5.

## Success Criteria

- **SC-001**: A learner can practise all four families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Dividing by 10 and 100, multiplying by 1000 or by 0.1, and decimals above 10 are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
