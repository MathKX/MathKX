# Feature Specification: Two equations with two unknowns

**Feature Branch**: `claude/topic-78`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `algebra.equation-pairs`, after like terms and two-step equations, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Making one unknown go away (Priority: P1)

A learner finds x when two equations with x and y both have to be true, by adding the equations or subtracting one from the other.

**Acceptance Scenarios**:

1. **Given** the lesson "Two equations with two unknowns", **Then** it says why one equation is not enough; adds two equations with one x in each, and finds y as well; adds two with more x's; subtracts one equation from the other, with a story about prices; and names the usual slips.
2. **Given** 3x + y = 19 and x + y = 9:
   - **When** the learner answers 5, **Then** the answer is correct.
   - **When** the learner answers 4, **Then** the feedback says that this is y.
   - **When** the learner answers 10, **Then** the feedback says to divide by how many x's there are.
   - **When** the learner answers 28 or 7, **Then** the feedback says that y does not go away then, and when to add and when to subtract.
   - **When** the learner answers 9, **Then** the feedback says that the learner left out y.
3. **Given** a question, **When** the learner asks for help, **Then** the help says whether to add or subtract, and why; crosses out y and gives the equation that is left; and gives x only on its last step.

### Edge Cases

- The first equation has 1 to 5 x's plus y. The second has 1 to 4 x's, plus or minus y. At least two x's are left when y is gone.
- x and y are different whole numbers from 1 to 12, x is not the number of x's left when y is gone, which the help names before the last step, and both equations come to more than 0.
- Left out are equations where a slip gives the answer or the number of another slip, as x + y = 12 and x − y = 4, where 12 − 4 is x.
- The families: adding with one x in each equation (56 questions), adding with two to four x's in the first and one to three in the second (673), and subtracting (640).
- The codes are judged by value: correct, other, undivided, wrongway, ignored, and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `equation-pair`, with generator `equation-pair@1`, validator `equation-pair-answer@1`, and codes `pair.other`, `pair.undivided`, `pair.wrongway`, `pair.ignored`, and `pair.generic`. A correct answer gets `pair.correct`. The answer is x. The generator takes `first` (`a`), `second` (`b`), below 0 when y is subtracted, `total` (`c`), and `secondTotal` (`d`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, `c`, and `d`.
- **FR-003**: The representation `equation-columns` MUST show the equations one under the other and whether to `combine` them, `add` or `subtract`; then how many x's are left, `count`, and what they come to, `amount`; and on the last step only, `x`. The app MUST describe the columns in words.
- **FR-004**: A lesson MUST be taken to show the answer when x and its value follow both equations, before an equation that x and y do not fit, or that cannot be read, begins, in any two letters and any order; or when a visual has the same equations. This topic's visual MUST also count as showing the sum or difference of the totals, the like terms it collects, and the division on its last step.
- **FR-005**: The visual component MUST be `equation-pair`, with `a`, `b`, `c`, and `d`, stepping through one question. `algebra.equation-pairs` MUST come after `algebra.like-terms` and `algebra.two-step-equations`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and a screen reader MUST be given the equations in words.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Answering with both x and y, equations with more than one y, which must be multiplied first, putting one equation into the other, solving by drawing two lines, and negative answers are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
