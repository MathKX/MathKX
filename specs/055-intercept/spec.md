# Feature Specification: The y-intercept

**Feature Branch**: `claude/topic-41`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 137, "Ja, fortsett". The owner had asked, on 2026-12-21, how many topics remain; the answer named functions as one of the thinnest areas for years 8 to 10.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the y-intercept (konstantledd) in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `functions.intercept`, after `functions.slope` (spec 053), with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Back along the line to the y axis (Priority: P1)

A learner finds where a line through two points crosses the y axis. For $(2, 6)$ and $(5, 9)$ the slope is 1, and the first point is 2 steps right of the y axis, so the line crosses it at $6 - 2 \cdot 1 = 4$. For $(1, 7)$ and $(3, 3)$ the slope is $-2$, and the line crosses at $7 - 1 \cdot (-2) = 9$.

**Acceptance Scenarios**:

1. **Given** the lesson "Konstantledd" / "The y-intercept", **Then** it says what the y-intercept is, works $(2, 6)$ and $(5, 9)$ and $(1, 7)$ and $(3, 3)$ on the grid, and warns against going the wrong way, taking one step only, and taking a point's y.
2. **Given** the points $(2, 6)$ and $(5, 9)$:
   - **When** the learner answers 4, **Then** the answer is correct.
   - **When** the learner answers 6 or 9, **Then** the feedback names a point's y.
   - **When** the learner answers 1, **Then** the feedback names the slope.
   - **When** the learner answers 8, **Then** the feedback names the wrong way, $6 + 2 \cdot 1$.
   - **When** the learner answers 5, **Then** the feedback names one step only, $6 - 1$.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws the grid with the line and the two points named; then the steps from the first point to the second, with the slope; and only on its last step the way back along the line to the y axis, the crossing, its value beside the axis, and the working, the first point's y less its x times the slope.

### Edge Cases

- Both points lie on the grid from 0 to 10, the first at least one step right of the y axis and the second 2 to 5 to the right of it. The slope is a whole number from $-5$ to 5, not 0, and the intercept a whole number from 1 to 10, so the line crosses the y axis on the grid, above 0.
- The intercept is none of the numbers the working shows before its last step: the four coordinates, how far x grows, how far y changes, and the slope.
- On such a grid almost every line has a slope of 1, $-1$, $-2$, or $-3$, so the families are: rising lines with a slope of 1 (28 questions); falling lines with a slope of $-1$ (74); and steeper falling lines with a slope of $-2$ or $-3$ (16).
- The codes are judged in order: correct, a point's y, the slope, the wrong way, one step only, and generic. A wrong-way answer that is also the second point's y is named as a point's y.
- The axes have no numbers on them. The intercept's value stands beside the y axis only on the last step, in a column of its own left of the axis, and the points' names keep clear of it, so the names keep apart on a phone, in a wide bold font too.
- The answer is never below 0, so the answer field keeps the number keypad.

## Requirements

- **FR-001**: The content contract MUST register the question form `intercept`, where the line through (`a`, `b`) and (`c`, `d`) crosses the y axis, with generator `intercept@1`, validator `intercept-answer@1`, and codes `intercept.point`, `intercept.slope`, `intercept.direction`, `intercept.onestep`, and `intercept.generic`. The generator takes `x`, `run`, `slope`, and `intercept`, enumerated in that order. A correct answer gets `intercept.correct`. The answer has no unit.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, `c`, and `d`.
- **FR-003**: The representation `intercept-grid` MUST draw the grid with the line and the two points, from `a`, `b`, `c`, and `d`; then `run`, `rise`, and the slope `m`; then, on the last step only, the intercept `x`. The grid MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `intercept`, with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two points in the same order, or writes the way back from either point with its result: the point's y less its x times the slope, less the product, or, for a falling line, plus them.
- **FR-006**: `functions.intercept` MUST come after `functions.slope` and have three rungs: rising lines with a slope of 1; falling lines with a slope of $-1$; and steeper falling lines.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Lines through two points on a grid from 0 to 10 only, with the intercept above 0. Intercepts below 0 or as fractions, steeper rising lines, and a line given as a table or a formula, are left for later topics, with a larger grid.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
