# Feature Specification: Slope

**Feature Branch**: `claude/topic-39`
**Created**: 2026-12-21
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 135, "Ja, fortsett". The owner had asked, on 2026-12-21, how many topics remain; the answer named functions, statistics, and algebra as the thinnest areas for years 8 to 10.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the slope of a line in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-21, so this ships as a draft before the educator review.

One new skill, `functions.slope`, the first in functions, after `numbers.division` and `numbers.integer-operations`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The slope from two points (Priority: P1)

A learner finds the slope of a straight line through two points. From $(1, 3)$ to $(4, 9)$, $x$ grows by 3 and $y$ by 6, so the line goes $6 : 3 = 2$ up for each step to the right, and its slope is 2.

**Acceptance Scenarios**:

1. **Given** the lesson "Stigningstall" / "Slope", **Then** it says what a slope means, works $(1, 3)$ and $(4, 9)$ on a grid with the steps between them, works the falling line through $(2, 9)$ and $(5, 3)$, slope $-2$, and warns against stopping at the change in $y$, losing the sign, or dividing one point's $y$ by its $x$.
2. **Given** the line through $(1, 3)$ and $(4, 9)$:
   - **When** the learner answers 2, **Then** the answer is correct.
   - **When** the learner answers 6, **Then** the feedback names the change in $y$, not yet divided by the change in $x$.
   - **When** the learner answers 3, **Then** the feedback names the change in $x$.
   - **When** the learner answers $-2$, **Then** the feedback says the number is right and the sign wrong.
3. **Given** the line through $(1, 4)$ and $(4, 10)$, **When** the learner answers 4, **Then** the feedback names one point's $y$ divided by its $x$, which gives the slope only for a line through $(0, 0)$.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws a grid from 0 to 10 with the line through the two points and their names; then the steps from the first point to the second, how far to the right and how far up or down; and only on its last step the slope, as the change in $y$ divided by the change in $x$.

### Edge Cases

- Every coordinate is a whole number from 0 to 10, so both points lie on the grid. The second point lies 2 to 5 to the right of the first: with one step the change in $y$ would be the slope.
- The slope is a whole number from $-5$ to 5, not 0, and none of the four coordinates or the change in $x$, so no step before the last names it. Fractional slopes, flat and upright lines, and points given right to left are left for later.
- The codes are judged in order: correct, the change in $y$, the change in $x$, the slope with the wrong sign, and one point's $y$ divided by its $x$. The last is only named when that division is whole.
- The grid's axes carry no numbers, only the names $x$ and $y$: a number on an axis could be the slope. The points are named by their coordinates instead.
- A point's name and the steps keep apart on a phone, at the grid's corners and edges as well; the names are smaller than the steps, since the question also gives them.

## Requirements

- **FR-001**: The content contract MUST register the question form `slope`, the slope of the line through $(a, b)$ and $(c, d)$, with generator `slope@1`, validator `slope-answer@1`, and codes `slope.rise` (the change in $y$), `slope.run` (the change in $x$), `slope.sign` (the slope with the wrong sign), `slope.point` (one point's $y$ divided by its $x$), and `slope.generic`. The generator takes `x`, `y`, `run`, and `slope`, enumerated in that order, and gives the points $(x, y)$ and $(x + run, y + slope \cdot run)$. A correct answer gets `slope.correct`. The answer has no unit.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give $a$, $b$, $c$, and $d$.
- **FR-003**: The representation `slope-grid` MUST draw the grid with the line and the two points, from `a`, `b`, `c`, and `d`; then the steps, `run` to the right and `rise` up, or down when below 0; then, on the last step only, the slope `x`. The grid MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `slope`, with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two points in the same order, or writes the change in $y$ divided by the change in $x$ with its result: with `:`, `÷`, `/`, or `\frac`, from the two changes or from the coordinates' differences, either way round (Codex review).
- **FR-006**: `functions.slope` MUST come after `numbers.division` and `numbers.integer-operations` and have three rungs: rising lines with a slope of 2 or 3, two or three steps apart; rising lines with a slope from 1 to 5; and rising or falling lines with a slope from $-5$ to 5.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only whole slopes, from two points in the first quadrant, given left to right. The line's equation, its constant term, reading a slope off a graph, and fractional and negative coordinates are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
