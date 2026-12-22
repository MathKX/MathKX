# Feature Specification: Dividing Decimals

**Feature Branch**: `claude/topic-50`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 146, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places dividing decimals in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.dividing-decimals`, after `numbers.multiplying-decimals` and `numbers.division`, with one lesson, three exercise families, and one self-check. It uses the decimal answers of [spec 061](../061-adding-decimals/spec.md).

## User Scenarios & Testing

### User Story 1 – A decimal divided by a number (Priority: P1)

A learner shares a number with tenths into equal parts, 1.2 : 3 = 0.4, or finds how many times a number with tenths goes into another, 1.2 : 0.3 = 4.

**Acceptance Scenarios**:

1. **Given** the lesson "Dividing decimals", **Then** it works a decimal by a whole number, by a number below 1, and by a decimal above 1; explains that both numbers can be multiplied by 10, and that multiplying checks the answer; and names the usual slips.
2. **Given** 1.2 : 3:
   - **When** the learner answers 0,4 or 0.4, **Then** the answer is correct in either language.
   - **When** the learner answers 4, **Then** the feedback says that this is the number of tenths.
   - **When** the learner answers 2.5, **Then** the feedback says that the numbers were divided the other way round.
   - **When** the learner answers 3.6, **Then** the feedback says that the numbers were multiplied.
   - **When** the learner answers 0.04, **Then** the feedback says that the point is in the wrong place.
3. **Given** 1.2 : 0.3:
   - **When** the learner answers 0.4, **Then** the feedback says that the answer counts times, not tenths.
   - **When** the learner answers 0.9, **Then** the feedback says that the numbers were subtracted.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws the first number as a bar marked in tenths; then cuts it into equal parts, or into pieces as large as the second number; and only on its last step gives the size of a part, or the number of pieces, and the quotient.

### Edge Cases

- The first number is from 0.4 to 9.9, and the second from 0.2 to 9 but not 1. Neither has hundredths. When the second is whole, the first is not.
- The division comes out even: into at least 2 tenths in each part, or at least 2 pieces.
- The quotient is never the number of tenths in the second number, as in 1.6 : 0.4, because the help shows that number before its last step.
- The difference is never also the quotient, as in 4.5 : 1.5 and 4.5 : 3, so subtracting is never right.
- The families: a decimal up to 4.9 by a whole number (65 questions); a number up to 4 by one below 1 (58); and a number up to 9.9 by one from 1.1 to 2.5 (61).
- The codes are judged in order: correct, tenths or kept, turned, multiplied, subtracted, point, and generic. A slip is recognised by its exact value, so a rounded quotient the other way round, as 0.33, gets the generic feedback.

## Requirements

- **FR-001**: The content contract MUST register the question form `decimal-quotient`, $a : b$, with generator `decimal-quotient@1`, validator `decimal-quotient-answer@1`, and codes `decquot.tenths`, `decquot.kept`, `decquot.turned`, `decquot.multiplied`, `decquot.subtracted`, `decquot.point`, and `decquot.generic`. A correct answer gets `decquot.correct`. The question gives `a` and `b` in hundredths. The generator takes `first`, `second`, and `secondPlaces`, 0 for a whole second number and 1 for tenths. An answer is read as in spec 061.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `decimal-bar` MUST have three steps: the bar with its number of `tenths`; then `parts`, how many equal parts, when `b` is whole, or `size`, the tenths in each piece, when it is not; and on the last step only, the other of the two and the answer `x`. The app MUST describe the figure in words, and draw the cuts as lines so that its colour does not carry the meaning alone.
- **FR-004**: The visual component MUST be `decimal-quotient`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two numbers, writes their quotient, with a division sign or as a fraction, or shows the quotient times `b`, written with its result or as an area. It reads either decimal mark and any number equal to it, also as a fraction or a mixed number.
- **FR-006**: `numbers.dividing-decimals` MUST come after `numbers.multiplying-decimals` and `numbers.division`, and have three rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with each language's decimal mark and division sign.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Two whole numbers with a decimal answer, as 3 : 4, hundredths, remainders, rounded answers, and dividing by 0.1, 10, or 100 are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
