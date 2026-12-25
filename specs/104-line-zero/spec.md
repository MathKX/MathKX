# Feature Specification: Where a line crosses the x-axis

**Feature Branch**: `claude/topic-90`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 9 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `functions.line-zero`, after the constant of a line and equations with negative numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Put 0 in for y (Priority: P1)

A learner finds where a line crosses the x-axis from its equation.

**Acceptance Scenarios**:

1. **Given** the lesson "Where a line crosses the x-axis", **Then** it says what the zero of a line is; finds it for a rising line with a negative and with a positive constant, and for a falling line; shows how to check it; and names the usual slips.
2. **Given** the line y = 2x − 6:
   - **When** the learner answers 3, **Then** the answer is correct.
   - **When** the learner answers −3, **Then** the feedback says that the sign is wrong, and how to check it.
   - **When** the learner answers −6, **Then** the feedback says that the line crosses the y-axis there.
   - **When** the learner answers 6, **Then** the feedback says to divide by the number in front of x.
   - **When** the learner answers 2, **Then** the feedback says that this is the slope.
   - **When** the learner answers 4, **Then** the feedback says that this is what subtracting 2 gives.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws the line with a question mark where it crosses the x-axis, solves the equation one step at a time, and gives the answer only on its last step.

### Edge Cases

- The slope is from 2 to 6 or from −6 to −2, the constant from −40 to 40, and the answer a whole number from 2 to 9 or from −9 to −2 that is not as large as the slope: 31 questions with a rising line and a negative constant, 31 with a positive one, and 62 with a falling line.
- The codes are judged by value: correct, sign, intercept, undivided, slope, minus, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `line-zero`, with generator `line-zero@1`, validator `line-zero-answer@1`, and codes `zero.sign`, `zero.intercept`, `zero.undivided`, `zero.slope`, `zero.minus`, and `zero.generic`. A correct answer gets `zero.correct`. The generator takes `slope` (`a`) and `constant` (`b`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, the slope, and `b`, the constant.
- **FR-003**: The representation `line-axes` MUST give the line's `a` and `b`; then what the term with x is, `right`; and on the last step only, the answer, `x`. The app MUST draw the line with a question mark where it crosses the x-axis until then, and describe it in words; each axis has a scale of its own and no numbers on it.
- **FR-004**: A lesson MUST be taken to show the answer when it solves the equation, or when a visual does. This topic's visual MUST also count as solving its equation, and as showing its division, in the topics that ask them.
- **FR-005**: The visual component MUST be `line-zero`, with `a` and `b`, stepping through one question. `functions.line-zero` MUST come after `functions.intercept` and `algebra.linear-equations`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Zeros that are not whole numbers, lines read from a graph or from two points, and zeros of other functions are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
