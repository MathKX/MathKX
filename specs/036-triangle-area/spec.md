# Feature Specification: The area of a triangle

**Feature Branch**: `claude/topic-22`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 116, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the area of a triangle in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `geometry.triangle-area`, after `geometry.area` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The area of a triangle (Priority: P1)

A learner finds the area of a triangle from its base and its height in centimetres. A rectangle drawn around the triangle, as wide as the base and as tall as the height, is cut in two by the height, and a side of the triangle cuts each part into two halves of the same size, one inside the triangle and one outside. So the triangle is half the rectangle: a base of 6 cm and a height of 4 cm give $6 \cdot 4 : 2 = 12$ cm².

**Acceptance Scenarios**:

1. **Given** the lesson "Arealet av en trekant" / "The area of a triangle", **Then** it names the base and the height, shows why the triangle is half the rectangle around it, and works the triangles 6 by 4 and 5 by 6, each with its figure.
2. **Given** a triangle with a base of 6 cm and a height of 4 cm:
   - **When** the learner answers 12, or 12 cm², **Then** the answer is correct.
   - **When** the learner answers 24, **Then** the feedback names the whole rectangle around the triangle.
   - **When** the learner answers 10, **Then** the feedback names the base and the height added.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the triangle on a centimetre grid with its height dashed, then the rectangle around it with its area, then marks the parts of the rectangle outside the triangle, and only on its last step halves the rectangle and names the area.

### Edge Cases

- The base is a whole number from 2 to 12 cm and the height from 2 to 10 cm, and their product is even, so the area is a whole number of square centimetres.
- The top corner stands a third of the way along the base, at least 1 cm in, so the height falls inside the triangle and is never one of its sides. Most of the triangles are then neither the same on both sides nor right-angled, but a base of 2 cm puts the corner in the middle, and a base of 5 cm with a height of 2 cm makes a right angle at the top; both are allowed. The service places the corner in the help; the question's own figure places it the same way (PR 117 review).
- The lesson defines the height as the distance to the line the base lies on and says that the rectangle around the triangle is drawn this way only when the height falls inside it; the formula holds for every triangle (PR 117 review).
- The English lesson and help write a division with ÷, the Norwegian with :.
- The answer field says "Svar i cm²" / "Answer in cm²", and the answer is a whole number, which may be followed by cm², cm2, or cm^2 but not by cm³.
- The base and the height added can be the area, as 4 + 4 = 8 for a base and a height of 4. A correct answer is judged first.
- The area can equal the base or the height, as 4 for a base of 4 and a height of 2. The base and the height are given in the question, so the help shows them on every step.

## Requirements

- **FR-001**: The content contract MUST register the question form `triangle-area`, a triangle with base $a$ cm and height $b$ cm, with generator `triangle-area@1`, validator `triangle-area-answer@1`, and codes `triangle.whole` (the rectangle around it), `triangle.sum` (the base and the height added), and `triangle.generic`. The generator takes `base` and `height`, enumerated in that order. A correct answer gets `triangle.correct`.
- **FR-002**: The base MUST be a whole number from 2 to 12 and the height from 2 to 10, with an even product. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `triangle-half` MUST draw the triangle on a centimetre grid with its base and height labelled and its height dashed, from `base`, `height`, and `apex`, where the top corner stands; then the rectangle around it, `rectangle`; then mark the two parts the height cuts it into, `mark`; then, on the last step only, halve the rectangle and give the answer `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the triangle, the rectangle with its area, the halves, and, on the last step, the area.
- **FR-004**: The visual component MUST be `triangle-area`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of a triangle with the same base and height, either way round, or writes the calculation with its result, as $6 \cdot 4 : 2 = 12$, or the rectangle halved, as $24 : 2 = 12$.
- **FR-006**: `geometry.triangle-area` MUST come after `geometry.area` and `numbers.division` and have three rungs: base and height up to 6, up to 10, and a base from 6 to 12 with a height from 4 to 10 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only triangles standing on their base with the height inside them, in centimetres. Obtuse triangles whose height falls outside, finding a missing base or height, and other units are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
