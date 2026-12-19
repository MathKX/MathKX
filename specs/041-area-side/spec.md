# Feature Specification: A side from the area

**Feature Branch**: `claude/topic-27`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 121, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places a side from the area in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `geometry.area-side`, after `geometry.area` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The other side of a rectangle from its area (Priority: P1)

A learner is told a rectangle's area and one of its sides, and asked how long the other side is. They see the area as rows of 1 cm² squares along the side they know, and divide: an area of 24 cm² with a side of 6 cm has rows of 6 squares, and $24 : 6 = 4$ rows, so the other side is 4 cm.

**Acceptance Scenarios**:

1. **Given** the lesson "Finn en side fra arealet" / "A side from the area", **Then** it recalls that the area is rows of squares, works 24 cm² with 6 cm and 35 cm² with 5 cm, each with its rows of squares, checks the answer by multiplying, and says why the perimeter's way, halving and taking away the side, gives the wrong answer here, while dividing by a side of 2 cm is halving.
2. **Given** an area of 72 cm² and a side of 9 cm:
   - **When** the learner answers 8, or 8 cm, **Then** the answer is correct.
   - **When** the learner answers 63, **Then** the feedback names the area less the side.
   - **When** the learner answers 27, **Then** the feedback names the way to a side from the perimeter.
   - **When** the learner answers 648, **Then** the feedback names the area times the side.
   - **When** the learner answers 9, **Then** the feedback names the side given.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the rectangle dashed, with a height that is a sketch, the area, and the side given along the bottom; then lays one row of 1 cm² squares along that side; and only on its last step fills the rectangle with that many rows, to scale, and names the other side.

### Edge Cases

- Both sides are whole centimetres from 1 to 12, and they differ: a square would make the answer the side given.
- The perimeter's way, half the area less the side, can give the answer itself (as 18 cm² with 3 cm). A correct answer is judged first.
- Before the last step the rectangle is three and a half rows high, so counting rows never gives the answer.
- The question is said with "kvadratcentimeter" / "square centimetres" and written with cm².
- The answer field says "Svar i cm" / "Answer in cm", and the answer is a whole number, which may be followed by cm but not by cm².
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `area-side`, a rectangle with an area of $a$ cm² and one side of $b$ cm whose other side is asked for, with generator `area-side@1`, validator `area-side-answer@1`, and codes, in this order, `width.minus` ($a - b$), `width.perimeter` ($a : 2 - b$), `width.times` ($a \cdot b$), `width.given` ($b$), and `width.generic`. The generator takes `side` ($b$) and `other` (the answer), enumerated in that order, and gives $a = \text{side} \cdot \text{other}$. A correct answer gets `width.correct`.
- **FR-002**: $b$ and $a : b$ MUST be whole numbers from 1 to 12 that differ. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `area-side-grid` MUST draw the rectangle from `area` and `side`; then one row of squares, `row`; then, on the last step only, the other side, `x`, as that many rows. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the rectangle, the row, and, on the last step, the rows and the other side.
- **FR-004**: The visual component MUST be `area-side`, with `a` and `b`, stepping through one question; the service MUST refuse a third or fourth number rather than ignore it.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same rectangle, whichever of its sides it gives, or writes the area divided by either side with its result, as $24 : 6 = 4$ or $24 : 4 = 6$; or when it shows the rectangle with both sides the way a lesson on area does, as a `side-area` or `grid-area` visual or the sides multiplied out with the area.
- **FR-006**: `geometry.area-side` MUST come after `geometry.area` and `numbers.division` and have three rungs: sides from 2 to 5 cm, from 2 to 10 cm, and from 3 to 12 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only rectangles with whole sides. Other shapes, and sides that are not whole, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
