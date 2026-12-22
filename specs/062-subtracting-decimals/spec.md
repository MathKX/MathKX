# Feature Specification: Subtracting Decimals

**Feature Branch**: `claude/topic-48`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 144, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places subtracting decimals in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.subtracting-decimals`, after `numbers.adding-decimals`, with one lesson, three exercise families, and one self-check. It uses the decimal answers and the columns of [spec 061](../061-adding-decimals/spec.md).

## User Scenarios & Testing

### User Story 1 – A decimal taken from a decimal (Priority: P1)

A learner subtracts one decimal from another in columns, the decimal point under the decimal point, and exchanges when a digit is too small. 1.5 − 0.73 = 0.77.

**Acceptance Scenarios**:

1. **Given** the lesson "Subtracting decimals", **Then** it works a difference with an exchange, one with an empty place, and one above 1; shows how to check an answer by adding; and names the usual slips.
2. **Given** 1.5 − 0.73:
   - **When** the learner answers 0,77 or 0.77, **Then** the answer is correct in either language.
   - **When** the learner answers 2.23, **Then** the feedback says that the numbers were added.
   - **When** the learner answers 1.23, **Then** the feedback says that an upper digit was taken from a lower one.
   - **When** the learner answers 0.58, **Then** the feedback says that tenths and hundredths are mixed together.
   - **When** the learner answers 0.87, **Then** the feedback says that there is 1 less in the column exchanged from.
   - **When** the learner answers 7.7, **Then** the feedback says that the point is in the wrong place.
3. **Given** a question, **When** the learner asks for help, **Then** the help writes the numbers in columns; then fills the empty place with a zero, or says that there is none; and only on its last step shows the digits after the exchange and the difference.

### Edge Cases

- Both numbers have one or two decimals, neither is whole, and both are below 10. The first is the greater.
- The first is never twice the second, because the answer would then be a number the question shows, as in 0.5 − 0.25.
- The families: tenths from tenths, up to 1.9 (109 questions, 32 with an exchange); hundredths from tenths, up to 1.9 (1197, all with an exchange); and tenths from hundredths, both above 1 (2430, half with an exchange).
- An exchange may go through a 0, as in 1.03 − 0.25: the ones become 0, the tenths 9, and the hundredths 13. The families do not ask this, but a fixed question and a lesson may.
- A difference may be whole, as 1.5 − 0.5. The help then shows 1.0 and says that the zero can be left out.
- The codes are judged in order: correct, added, turned, lined, exchange, point, and generic. A slip is recognised by its value. For 1.2 − 0.5, the sum and a forgotten exchange are both 1.7, and the feedback is about the sum. When two digits in a column differ by 5, a turned column and a forgotten exchange give the same, and the feedback is about the turned column.

## Requirements

- **FR-001**: The content contract MUST register the question form `decimal-difference`, $a - b$, with generator `decimal-difference@1`, validator `decimal-difference-answer@1`, and codes `decdiff.added`, `decdiff.turned`, `decdiff.lined`, `decdiff.exchange`, `decdiff.point`, and `decdiff.generic`. A correct answer gets `decdiff.correct`. The parameters, their order, the hundredths, and the limit of 4500 questions are those of `decimal-sum@1`. An answer is read as in spec 061.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `decimal-columns` MUST give a difference the same first two steps as a sum; then, on the last step only, the `difference`, the answer `x`, and `shorter`, as for a sum, and when there was an exchange `exchanged`, the first number's digits after it, null where a digit stays. The app MUST strike out each digit that was exchanged, and give the row of new digits a name for a screen reader.
- **FR-004**: The visual component MUST be `decimal-difference`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two numbers in the same order, or writes their difference with either decimal mark and any number equal to it, also as a fraction or a mixed number.
- **FR-006**: `numbers.subtracting-decimals` MUST come after `numbers.adding-decimals` and have three rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with each language's decimal mark.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Decimals taken from whole numbers, thousandths, negative answers, and multiplying and dividing decimals are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
