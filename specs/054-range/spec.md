# Feature Specification: Range

**Feature Branch**: `claude/topic-40`
**Created**: 2026-12-21
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 136, "Ja, fortsett". The owner had asked, on 2026-12-21, how many topics remain; the answer named functions, statistics, and algebra as the thinnest areas for years 8 to 10.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the range (variasjonsbredde) in years 5 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-21, so this ships as a draft before the educator review.

One new skill, `statistics.range`, after `numbers.integer-operations`, with one lesson, three exercise families, and one self-check. It sits beside the mean (spec 033), which already names the range as a slip.

## User Scenarios & Testing

### User Story 1 – The largest less the smallest (Priority: P1)

A learner finds the range of four numbers. For 5, 2, 4, and 9, the smallest is 2 and the largest is 9, so the range is $9 - 2 = 7$. For 2, 0, 8, and $-4$, it is $8 - (-4) = 12$.

**Acceptance Scenarios**:

1. **Given** the lesson "Variasjonsbredde" / "Range", **Then** it says what a range means, works 3, 8, 5, and 10 on a number line, works the temperatures $-4$, 2, 6, and $-2$ with $6 - (-4) = 10$, and warns against the largest number alone, the sum, the last number less the first, and losing the sign of a negative smallest.
2. **Given** the numbers 5, 2, 4, and 9:
   - **When** the learner answers 7, **Then** the answer is correct.
   - **When** the learner answers 9, **Then** the feedback names the largest number alone.
   - **When** the learner answers 11, **Then** the feedback names the largest and the smallest added.
   - **When** the learner answers 4, **Then** the feedback names the last number less the first, as they stand.
3. **Given** the numbers 2, 0, 8, and $-4$, **When** the learner answers 4 or $-4$, **Then** the feedback names the negative smallest, which taken away adds.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws a number line with the four numbers marked and named; then marks the smallest and the largest; and only on its last step draws the distance between them and the working, the largest less the smallest.

### Edge Cases

- The four numbers are different whole numbers from $-20$ to 100. The range is none of them, so no number the line names before the last step is the answer.
- The families: four numbers from 1 to 10; four multiples of 5 from 5 to 50; four even numbers from $-8$ to 8, where, since the range would otherwise be one of them, every question has a number below 0. Each family covers at most 4500 questions, as for the mean.
- The codes are judged in order: correct, the largest number alone, the sign of a negative smallest lost, the largest and the smallest added, the last number less the first as they stand, and generic.
- The number line runs from 0, or the smallest number when it is below 0, to the largest. Its ticks have no numbers but 0, which is never a range. When two numbers crowd, the name of one goes up a row, so the names keep apart on a phone, in a wide bold font too.
- The answer is never below 0, so the answer field keeps the number keypad.

## Requirements

- **FR-001**: The content contract MUST register the question form `range`, the range of `a`, `b`, `c`, and `d`, with generator `range@1`, validator `range-answer@1`, and codes `range.largest`, `range.sign`, `range.sum`, `range.ends`, and `range.generic`. The generator takes `step`, `first`, `second`, `third`, and `fourth`, enumerated in that order. A correct answer gets `range.correct`. The answer has no unit.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, `c`, and `d`.
- **FR-003**: The representation `range-line` MUST draw the number line with the four numbers, from `a`, `b`, `c`, and `d`; then the smallest, `low`, and the largest, `high`; then, on the last step only, the range `x`. The line MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `range`, with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same four numbers in the same order, or writes the largest less the smallest with its result; when the smallest is below 0, also with the smallest in brackets or as its opposite added.
- **FR-006**: `statistics.range` MUST come after `numbers.integer-operations` and have three rungs: four numbers from 1 to 10; four multiples of 5 from 5 to 50; and four even numbers from $-8$ to 8.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Four numbers only, given as a list. The median and the mode, ranges of more numbers, of decimals, and from a table or a diagram, are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
