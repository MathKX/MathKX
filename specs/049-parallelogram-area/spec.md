# Feature Specification: The area of a parallelogram

**Feature Branch**: `claude/topic-35`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 130, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the area of a parallelogram in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `geometry.parallelogram-area`, after `geometry.area`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The area of a parallelogram (Priority: P1)

A learner finds the area of a parallelogram from its base and its height in centimetres. The height from the top left corner cuts off a triangle on the left; moved to the right end, it fits exactly, and the parallelogram becomes a rectangle as long as the base and as high as the height, with the same area. So the area is base times height: a base of 6 cm and a height of 4 cm give $6 \cdot 4 = 24$ cm².

**Acceptance Scenarios**:

1. **Given** the lesson "Arealet av et parallellogram" / "The area of a parallelogram", **Then** it names the base and the height, shows why moving the triangle makes a rectangle with the same area, works the parallelograms 6 by 4 and 7 by 3, each with its figure, and warns against dividing by 2 as for a triangle.
2. **Given** a parallelogram with a base of 6 cm and a height of 4 cm:
   - **When** the learner answers 24, or 24 cm², **Then** the answer is correct.
   - **When** the learner answers 12, **Then** the feedback names half the area, as for a triangle.
   - **When** the learner answers 10, **Then** the feedback names the base and the height added.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the parallelogram on a centimetre grid with its height dashed, then shades the triangle left of the height, then moves it to the right end so the figure is a rectangle, and only on its last step multiplies and names the area.

### Edge Cases

- The base is a whole number from 2 to 12 cm and the height from 2 to 10 cm, so the area is a whole number of square centimetres; an odd area, as 3 by 5, is allowed.
- The top side leans a third of the base to the right, at least 1 cm, so the figure is never a rectangle and the triangle the help moves is never empty. The service gives the lean in the help; the question's own figure places it the same way.
- The answer is the base times the height, at least 4, and the help before its last step shows only the base, the height, and the lean (at most 4, and 1 when the area is 4), so no step before the last names the answer.
- Half the area is named only when the area is even. The base and the height added can be the area, as 2 + 2 = 4, or half of it, as 4 + 4 = 8 for a base and a height of 4. A correct answer is judged first, then half the area.
- The answer field says "Svar i cm²" / "Answer in cm²", and the answer is a whole number, which may be followed by cm², cm2, or cm^2 but not by cm³.

## Requirements

- **FR-001**: The content contract MUST register the question form `parallelogram-area`, a parallelogram with base $a$ cm and height $b$ cm, with generator `parallelogram-area@1`, validator `parallelogram-area-answer@1`, and codes `para.half` (half the area, as for a triangle), `para.sum` (the base and the height added), and `para.generic`. The generator takes `base` and `height`, enumerated in that order. A correct answer gets `para.correct`.
- **FR-002**: The base MUST be a whole number from 2 to 12 and the height from 2 to 10. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `parallelogram-move` MUST draw the parallelogram on a centimetre grid with its base and height labelled and its height dashed, from `base`, `height`, and `shift`, how far its top side leans; then shade the triangle left of the height, `mark` "cut"; then move it to the right end, `mark` "moved"; then, on the last step only, give the answer `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the parallelogram, the triangle cut, the rectangle it makes, and, on the last step, the area.
- **FR-004**: The visual component MUST be `parallelogram-area`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of a parallelogram with the same base and height, either way round, or writes the product with its result, as $6 \cdot 4 = 24$ or $6 \times 4 = 24$, either way round.
- **FR-006**: `geometry.parallelogram-area` MUST come after `geometry.area` and have three rungs: base and height up to 6, up to 10, and a base from 6 to 12 with a height from 4 to 10 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only parallelograms leaning to the right with the height from the top left corner falling on the base, in centimetres. A lean longer than the base, finding a missing base or height, and other units are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
