# Feature Specification: Angles

**Feature Branch**: `claude/angles`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 112, "Fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places angles and the angle sum in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `geometry.angles`, after `numbers.place-value`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The missing angle (Priority: P1)

A learner finds the angle that is missing from a figure. Two angles side by side on a straight line make 180°, so beside 130° the other is 50°. The three angles of a triangle make 180°, so with 60° and 70° the third is 180° − 130° = 50°. The angles around a point make a whole turn, 360°, so with 150° and 120° the third is 90°.

**Acceptance Scenarios**:

1. **Given** the lesson "Vinkler" / "Angles", **Then** it names degrees, a right angle, a straight angle, and a whole turn, and steps through the three examples above, each with its figure.
2. **Given** a triangle with 60° and 70°:
   - **When** the learner answers 50, **Then** the answer is correct.
   - **When** the learner answers 230, **Then** the feedback names the wrong total.
   - **When** the learner answers 120 or 110, **Then** the feedback names one angle taken away, not both.
   - **When** the learner answers 130, **Then** the feedback names the angles added and left there.
   - **When** the learner answers 60, **Then** the feedback says the missing angle need not be as big as another.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the figure with the angles given and "?" on the missing one, says what the figure's angles make, adds the angles given, but on a line, and only on its last step takes the sum away and names the missing angle.

### Edge Cases

- A line gives one angle, so its second angle is 0; a triangle and a point give two.
- Every angle of a figure, the missing one too, is at least 30°, so the figure has room to write each size clear of the others.
- The figure is drawn to scale, as a textbook's would be; the answer is worked out, not measured, and the figure is described in words for a screen reader.
- The answer field is labelled "Svar i grader" / "Answer in degrees", and the answer is a whole number.

## Requirements

- **FR-001**: The content contract MUST register the question form `missing-angle`, the angles $a$ and $b$ of the figure $c$, 0 a straight line, 1 a triangle, or 2 a point, with generator `missing-angle@1`, validator `missing-angle-answer@1`, and codes `angle.total` (the angles taken from 90°, 180°, or 360°, the wrong one), `angle.one` (only one of two angles taken away), `angle.added` (the two angles added), `angle.same` (one of the angles given), and `angle.generic`. The generator takes `kind`, the figure, `step`, which the angles given are multiples of, and `first` and `second`, the angles, enumerated in that order. A correct answer gets `angle.correct`.
- **FR-002**: A line MUST give one angle, $b = 0$, and the others two; the angles MUST make 180°, or 360° around a point; and every angle, the missing one too, MUST be at least 30°. A family MUST cover no more than 4500 questions, each once, whatever steps give it. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `angle-figure` MUST draw the figure with each angle's size, no two sizes overlapping, the missing one marked "?", and say what the figure's angles make; then, but on a line, the angles given added; then, on the last step only, the sum taken away and the answer `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the figure, its angles, and, on the last step, the missing one.
- **FR-004**: The visual component MUST be `missing-angle`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same figure with the same angles, whichever of them it asks for.
- **FR-006**: `geometry.angles` MUST come after `numbers.place-value` and have three rungs: a line, a triangle, and all three figures.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Angles in any whole number of degrees are allowed, but the shipped families use multiples of 5. Vertically opposite angles, angles in quadrilaterals, measuring with a protractor, and naming angles as acute or obtuse are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
