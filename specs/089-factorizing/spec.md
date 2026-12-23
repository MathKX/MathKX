# Feature Specification: Factorizing

**Feature Branch**: `claude/topic-75`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 9 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `algebra.factorizing`, after expanding brackets and common factors, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A number outside brackets (Priority: P1)

A learner finds the largest number that goes into both terms of an expression, and takes it outside brackets.

**Acceptance Scenarios**:

1. **Given** the lesson "Factorizing", **Then** it says that factorizing is expanding the other way round; factorizes 10x + 15, 12x + 18, and 20x − 12; says how to check an answer; and names the usual slips.
2. **Given** 12x + 18:
   - **When** the learner answers 6, **Then** the answer is correct.
   - **When** the learner answers 3, **Then** the feedback says that 3 goes into both, but that a larger number does too.
   - **When** the learner answers 4 or 30, **Then** the feedback says that 4 goes into only one of the numbers, or that the learner worked the two numbers together.
   - **When** the learner answers -6, **Then** the feedback says that it is not the largest number.
3. **Given** a question, **When** the learner asks for help, **Then** the help puts the two terms in a box with the number at the side missing; lists the factors of both numbers; and puts the greatest one in both lists at the side, which gives the answer, only on its last step.

### Edge Cases

- Both numbers are at most 60, the answer is from 2 to 9, and what is left of each number in the brackets is from 2 to 9, so neither number is itself the answer.
- Left out are expressions where the difference of the two numbers is the answer, as in 18x − 12.
- The families: 2 or 3 outside (76 questions), 4 to 9 outside (176), and 4 to 9 outside with a minus sign (104).
- The codes are judged by value: correct, sign, smaller (1 too), collected, oneSide, and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `factor-out`, with generator `factor-out@1`, validator `factor-out-answer@1`, and codes `outside.smaller`, `outside.oneSide`, `outside.collected`, `outside.sign`, and `outside.generic`. A correct answer gets `outside.correct`. The answer is the greatest common factor of the two numbers. The generator takes `factor`, the answer, and `constant` (`b`), which is negative when it is subtracted.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, before x, and `b`.
- **FR-003**: The representation `factor-box` MUST show `a` and `b` in the cells of the box from spec 088; then the factors of both numbers, `lists`; and on the last step only, the factors in both lists, `common`, the answer, `x`, and what is left of each term, `first` and `last`. The app MUST describe the box in words.
- **FR-004**: A lesson MUST be taken to show the answer when one equality has the expression, of any letter, and also the same with the answer in front of brackets or as a factor of each term; or when it shows the greatest common factor of the two numbers, as a lesson on common factors would. This topic's visual MUST also count as showing that common factor, and the product of the answer and the number left without x.
- **FR-005**: The visual component MUST be `factor-out`, with `a` and `b`, stepping through one question. `algebra.factorizing` MUST come after `algebra.expanding-brackets` and `numbers.factors-and-multiples`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and a screen reader MUST be given the expressions in words.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Writing the whole expression as the answer, a term that is itself the common factor, a letter outside the brackets, a negative number outside, and factorizing expressions with a square are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
