# Feature Specification: The mean

**Feature Branch**: `claude/mean`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 113, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the mean in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `statistics.mean`, after `numbers.division`, with one lesson, three exercise families, and one self-check. It is the first skill on statistics.

## User Scenarios & Testing

### User Story 1 – The mean of three numbers (Priority: P1)

A learner finds the mean of three whole numbers. Three friends with 4, 8, and 6 marbles who share them equally get 18 : 3 = 6 each, so the mean is 6. Thought of as bars, the mean is how tall the bars are when evened out. The mean is not always the middle number: for 2, 3, and 10 the mean is 5 and the middle number 3.

**Acceptance Scenarios**:

1. **Given** the lesson "Gjennomsnitt" / "The mean", **Then** it evens out 4, 8, and 6, gives the two steps, add and divide by how many numbers there are, and shows with 2, 3, and 10 that the mean is not the middle number, each example with its bars.
2. **Given** the numbers 2, 3, and 10:
   - **When** the learner answers 5, **Then** the answer is correct.
   - **When** the learner answers 15, **Then** the feedback names the sum, not shared.
   - **When** the learner answers 3, **Then** the feedback names the middle number when the numbers are put in order.
   - **When** the learner answers 8, **Then** the feedback names the largest less the smallest.
3. **Given** 4, 8, and 6, **When** the learner answers 9, **Then** the feedback names half the sum, where it should be divided by 3.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help draws three bars with their numbers, then adds the numbers, and only on its last step divides the sum by 3 and draws the line where the bars even out, with the mean.

### Edge Cases

- The three numbers are whole, from 1 to 1000, and their sum is a multiple of 3, so the mean is whole.
- Three numbers all the same are left out, as their mean needs no working.
- The bars are drawn to scale against the tallest, with each number written above its bar and never hidden by the line; they are described in words for a screen reader.
- The question is written in words, "Gjennomsnittet av 2, 3 og 10", and the answer is a whole number.

## Requirements

- **FR-001**: The content contract MUST register the question form `mean`, the numbers $a$, $b$, and $c$, with generator `mean@1`, validator `mean-answer@1`, and codes `mean.sum` (the sum), `mean.half` (the sum divided by 2), `mean.middle` (the middle number), `mean.range` (the largest less the smallest), and `mean.generic`. The generator takes `step`, which the numbers are multiples of, and `first`, `second`, and `third`, the numbers, enumerated in that order, each question once, and refuses ranges past the limit before it builds them. Practice MUST treat the same three numbers in another order as the same question when it avoids recent ones. A correct answer gets `mean.correct`.
- **FR-002**: The numbers MUST be whole, from 1 to 1000, not all the same, with a sum that 3 divides. A family MUST cover no more than 4500 questions. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `mean-bars` MUST draw the three bars with their numbers; then the numbers added; then, on the last step only, the sum divided by 3 and the line where the bars even out, with the answer `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the numbers and, on the last step, the mean.
- **FR-004**: The visual component MUST be `mean`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same three numbers, in any order.
- **FR-006**: `statistics.mean` MUST come after `numbers.division` and have three rungs: numbers from 1 to 10, from 1 to 20, and multiples of 5 up to 100.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only three numbers, as a question carries three. More numbers, the median and the mode as skills of their own, and a mean that is not whole are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
