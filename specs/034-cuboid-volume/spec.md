# Feature Specification: The volume of a box

**Feature Branch**: `claude/cuboid-volume`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 114, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the volume of a box in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `geometry.cuboid-volume`, after `geometry.area`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The volume of a box (Priority: P1)

A learner finds the volume of a box, a cuboid, from its length, width, and height in centimetres. A box 3 cm long, 2 cm wide, and 2 cm high holds a bottom layer of 3 · 2 = 6 centimetre cubes and 2 such layers, so its volume is 12 cm³. The volume is length times width times height.

**Acceptance Scenarios**:

1. **Given** the lesson "Volum av en boks" / "The volume of a box", **Then** it names the cubic centimetre, counts the 3 by 2 by 2 box in layers, gives the two steps, multiply the length and width and then by the height, and works the 5 by 2 by 3 box, each box with its figure.
2. **Given** a box 5 cm long, 2 cm wide, and 3 cm high:
   - **When** the learner answers 30, **Then** the answer is correct.
   - **When** the learner answers 10, 15, or 6, **Then** the feedback names two sides multiplied, one layer, and the third left out.
   - **When** the learner answers 62, **Then** the feedback names the area of all six faces.
3. **Given** a box 4 by 2 by 3, **When** the learner answers 9, **Then** the feedback names the sides added.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the box in cubes, then marks its bottom layer and multiplies the length and width, and only on its last step multiplies the layer by the height and names the volume.

### Edge Cases

- The sides are whole centimetres from 1 to 10; a box of a single cube is left out.
- The box is drawn from the side and a little from above, with a line for each centimetre, so every cube of its front, top, and right side can be seen; it is described in words for a screen reader.
- The answer field says "Svar i cm³" / "Answer in cm³", and the answer is a whole number.
- With a side of 1, the sides added can be the area of a face, or even the volume; the face is named first.

## Requirements

- **FR-001**: The content contract MUST register the question form `cuboid-volume`, a box $a$ cm long, $b$ cm wide, and $c$ cm high, with generator `cuboid-volume@1`, validator `cuboid-volume-answer@1`, and codes `cuboid.face` (two sides multiplied), `cuboid.added` (the three sides added), `cuboid.surface` (the area of the six faces), and `cuboid.generic`. The generator takes `length`, `width`, and `height`, enumerated in that order. A correct answer gets `cuboid.correct`.
- **FR-002**: Each side MUST be a whole number from 1 to 10, with more than one cube in all. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `cuboid-layers` MUST draw the box with a cube for each cm³ and its three sides labelled; then mark the bottom layer and give its cubes, `base`; then, on the last step only, multiply the layer by the height and give the answer `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the box, the layer, and, on the last step, the volume.
- **FR-004**: The visual component MUST be `cuboid-volume`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of a box with the same three sides, whichever way it stands.
- **FR-006**: `geometry.cuboid-volume` MUST come after `geometry.area` and have three rungs: sides up to 4, from 2 to 6, and from 2 to 10 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only boxes, in centimetres. Other prisms, other units, finding a missing side from the volume, and surface area as a skill of its own are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
