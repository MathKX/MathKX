# Feature Specification: Median

**Feature Branch**: `claude/topic-42`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 138, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the median in years 5 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `statistics.median`, after `statistics.mean` and `numbers.integer-operations`, with one lesson, three exercise families, and one self-check. It sits beside the mean (spec 033) and the range (spec 054).

## User Scenarios & Testing

### User Story 1 – Midway between the two in the middle (Priority: P1)

A learner finds the median of four numbers. For 4, 8, 2, and 9, in order 2, 4, 8, and 9, the two in the middle are 4 and 8, so the median is $(4 + 8) : 2 = 6$. For 8, $-8$, $-6$, and 2, it is $(-6 + 2) : 2 = -2$.

**Acceptance Scenarios**:

1. **Given** the lesson "Median", **Then** it says what a median means, works 9, 2, 5, and 10 on a number line with $(5 + 9) : 2 = 7$, works the temperatures $-4$, 2, $-6$, and 6 with $(-4 + 2) : 2 = -1$, and warns against the two in the middle of the question as it stands, one of the two in the middle alone, their sum not halved, and the mean.
2. **Given** the numbers 4, 8, 2, and 9:
   - **When** the learner answers 6, **Then** the answer is correct.
   - **When** the learner answers 4 or 8, **Then** the feedback names one of the two in the middle alone.
   - **When** the learner answers 12, **Then** the feedback names the two in the middle added and not halved.
   - **When** the learner answers 5, **Then** the feedback names the two in the middle of the question as it stands, 8 and 2, not in order.
3. **Given** the numbers 6, 2, 16, and 4, **When** the learner answers 7, **Then** the feedback names the mean of all four.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws a number line with the four numbers marked and named; then puts them in order and marks the two in the middle; and only on its last step marks the median midway between them, with the working.

### Edge Cases

- The four numbers are different whole numbers from $-20$ to 100. The two in the middle add to an even number, so the median is whole; it lies strictly between them, so it is none of the four. It is not 0, which the line names, and not the mean, so a learner who works out the mean is not told they found the median.
- The families: four numbers from 1 to 10 (1440 questions); four multiples of 5 from 5 to 50 (1440); four even numbers from $-8$ to 8 (2016), most with a number below 0 and many with a median below 0. Each family covers at most 4500 questions, as for the mean.
- The codes are judged in order: correct, one of the two in the middle, the two in the middle added, midway between the second and the third number as they stand when that is whole, the mean when it is whole, and generic.
- The number line runs as for the range, from 0 or the smallest number to the largest or 0. Its ticks have no numbers but 0. The median's mark and name sit below the line, on the stretch between the two in the middle, apart from the numbers' names.
- A median can be below 0, so the answer field opens a keyboard with a minus sign; every number below 0 in a question is said with its sign, the third and fourth too.

## Requirements

- **FR-001**: The content contract MUST register the question form `median`, the median of `a`, `b`, `c`, and `d`, with generator `median@1`, validator `median-answer@1`, and codes `median.middle`, `median.sum`, `median.unsorted`, `median.mean`, and `median.generic`. The generator takes `step`, `first`, `second`, `third`, and `fourth`, enumerated in that order. A correct answer gets `median.correct`. The answer has no unit.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, `c`, and `d`.
- **FR-003**: The representation `median-line` MUST draw the number line with the four numbers, from `a`, `b`, `c`, and `d`; then the two in the middle, `low` and `high`, with the four in order in the text; then, on the last step only, the median `x`. The line MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `median`, with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same four numbers in the same order, or writes the two in the middle added and halved with its result, as $(5 + 9) : 2 = 7$, $(5 + 9)/2 = 7$, $\frac{5 + 9}{2} = 7$, or $14 : 2 = 7$.
- **FR-006**: `statistics.median` MUST come after `statistics.mean` and `numbers.integer-operations` and have three rungs: four numbers from 1 to 10; four multiples of 5 from 5 to 50; and four even numbers from $-8$ to 8.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Four numbers only, given as a list, with a whole median. An odd count of numbers, medians of halves, the mode, and medians from a table or a diagram are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
