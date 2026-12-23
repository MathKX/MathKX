# Feature Specification: Expanding brackets

**Feature Branch**: `claude/topic-74`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 9; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `algebra.expanding-brackets`, after collecting like terms and calculating with negative numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – An expression without brackets (Priority: P1)

A learner writes a number times brackets without them, and multiplies both terms.

**Acceptance Scenarios**:

1. **Given** the lesson "Expanding brackets", **Then** it says what a number in front of brackets means; expands 3(x + 4), 3(2x − 4), and −2(3x − 5); and names the usual slips.
2. **Given** 3(x + 4):
   - **When** the learner answers 12, **Then** the answer is correct.
   - **When** the learner answers 4, 7, 3, or 15, **Then** the feedback says that the learner did not multiply the last term, added, gave the number before x, or collected terms that are not alike.
3. **Given** 3(2x − 4):
   - **When** the learner answers -12, **Then** the answer is correct.
   - **When** the learner answers 12, **Then** the feedback says that the sign is wrong.
4. **Given** a question, **When** the learner asks for help, **Then** the help puts the number in front at the side of a box and the terms over it; multiplies the first term; and multiplies the last term, which gives the answer, only on its last step.

### Edge Cases

- The number in front is from 2 to 9 or from -5 to -2, the number before x from 1 to 5, and the number without x from 2 to 9 or from -9 to -2. A 1 before x is not written.
- Left out are questions where a usual slip gives the answer, or the number of another slip, as when the number before x and the one without it are equally large.
- The families: a plus sign in the brackets and x alone (56 questions), a minus sign in the brackets (204), and a negative number in front (200).
- The codes are judged by value: correct, kept, added, sign, before, collected, and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `expand-brackets`, with generator `expand-brackets@1`, validator `expand-brackets-answer@1`, and codes `expand.kept`, `expand.added`, `expand.sign`, `expand.before`, `expand.collected`, and `expand.generic`. A correct answer gets `expand.correct`. The answer is the number without x, with its sign, and the question MUST say that the sign belongs to it. The generator takes `factor` (`a`), `coefficient` (`b`), and `constant` (`c`), which is negative when it is subtracted.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `bracket-box` MUST show `a` beside a box and the terms `b` and `c` over it; then the number before x, `first`; and on the last step only, the number without x, `x`, which its text names as such, apart from the whole expression. The app MUST describe the box in words.
- **FR-004**: A lesson MUST be taken to show the answer when one equality has the same brackets, of any letter, and also an expression worth as much with the number without the letter worked out; or when it shows the product of `a` and `c`, as a lesson on that product would. This topic's visual MUST also count as showing that product, and the divisions it answers.
- **FR-005**: The visual component MUST be `expand-brackets`, with `a`, `b`, and `c`, stepping through one question. `algebra.expanding-brackets` MUST come after `algebra.like-terms` and `numbers.integer-operations`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and a screen reader MUST be given the expressions in words.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Writing the whole expression as the answer, finding the number before x, a minus sign alone in front of brackets, collecting terms after expanding, two brackets multiplied, and factorizing are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
