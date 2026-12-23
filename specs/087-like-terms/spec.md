# Feature Specification: Collecting like terms

**Feature Branch**: `claude/topic-73`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 9; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `algebra.like-terms`, after putting numbers in expressions and adding negative numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A shorter expression (Priority: P1)

A learner makes an expression shorter by collecting the terms with x, and leaves the number without x on its own.

**Acceptance Scenarios**:

1. **Given** the lesson "Collecting like terms", **Then** it says what terms and like terms are; collects 3x + 4 + 5x, 9x + 4 − 3x, and 2x + 3 − 6x; and names the usual slips.
2. **Given** 3x + 4 + 5x = ?x + 4:
   - **When** the learner answers 8, **Then** the answer is correct.
   - **When** the learner answers 12, 15, or 3, **Then** the feedback says that the learner counted the number without x too, multiplied, or used only one of the terms.
3. **Given** 9x + 4 − 3x = ?x + 4:
   - **When** the learner answers 6, **Then** the answer is correct.
   - **When** the learner answers 12 or -6, **Then** the feedback says that the learner added, or turned the sign.
4. **Given** a question, **When** the learner asks for help, **Then** the help shows a tile for every x and every 1; puts the terms with x next to each other; crosses out pairs of x and −x when a term is subtracted; and gives the answer only on its last step.

### Edge Cases

- The number before x is from 2 to 10 in the first term. In the last term it is from 2 to 9 when that is added, and from 2 to 10 when it is subtracted. The number without x is from 1 to 9.
- Left out are questions whose answer is the number without x, which the question gives, or is from -1 to 1, which is written without a number before x; and those where a usual slip gives the answer, or the number of another slip.
- The families: two terms added (528 questions), a term subtracted from a larger one (105), and more subtracted than there is (111).
- The codes are judged by value: correct; constant; multiplied and one, with either sign when a term is subtracted; added and sign, only when a term is subtracted; and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `like-terms`, with generator `like-terms@1`, validator `like-terms-answer@1`, and codes `liketerms.constant`, `liketerms.added`, `liketerms.sign`, `liketerms.multiplied`, `liketerms.one`, and `liketerms.generic`. A correct answer gets `liketerms.correct`. The answer is the whole number before x, which may be negative. The generator takes `first` (`a`), `constant` (`b`), and `last` (`c`), which is negative when the last term is subtracted.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `x-tiles` MUST show the terms `a`, `b`, and `c` as tiles; then the terms with x next to each other, `grouped`; then, when the last term is subtracted, how many pairs are `crossed` out; and on the last step only, the number before x, `x`, which its text names as such, apart from the whole expression. The app MUST describe the tiles in words, and MUST not tell x from −x by colour alone.
- **FR-004**: A lesson MUST be taken to show the answer when one equality has the same two terms, in either order, of the same letter, whichever that is, with any numbers without a letter and any brackets, and also what they come to; or the same calculation with the numbers before the letter alone; or when it has this topic's visual of the same two terms. The visual MUST also count as showing the sum of the two numbers when the last term is added, and their difference when it is subtracted.
- **FR-005**: The visual component MUST be `like-terms`, with `a`, `b`, and `c`, stepping through one question. `algebra.like-terms` MUST come after `algebra.substitution` and `numbers.adding-negative-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and a screen reader MUST be given the expressions in words.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- More than two terms with x, an x without a number before it, a number without x in more than one place, more than one letter, and writing the whole expression as the answer are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
