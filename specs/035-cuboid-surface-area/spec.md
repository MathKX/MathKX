# Feature Specification: The surface area of a box

**Feature Branch**: `claude/topic-21`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 115, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the surface area of a box in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `geometry.cuboid-surface-area`, after `geometry.area`, with one lesson, three exercise families, and one self-check. It asks about the same boxes as the volume of a box ([spec 034](../034-cuboid-volume/spec.md)).

## User Scenarios & Testing

### User Story 1 – The surface area of a box (Priority: P1)

A learner finds the surface area of a box, a cuboid, from its length, width, and height in centimetres. A box has six faces in three pairs of the same size: the top and the bottom, length times width; the front and the back, length times height; and the two ends, width times height. A box 3 cm long, 2 cm wide, and 2 cm high has pairs of 12, 12, and 8 cm², so its surface area is 32 cm².

**Acceptance Scenarios**:

1. **Given** the lesson "Overflaten av en boks" / "The surface area of a box", **Then** it names the square centimetre, gives the three pairs of faces, and works the 3 by 2 by 2 box and the 5 by 2 by 3 box, each with its figure.
2. **Given** a box 5 cm long, 2 cm wide, and 3 cm high:
   - **When** the learner answers 62, **Then** the answer is correct.
   - **When** the learner answers 31, **Then** the feedback names three faces, one from each pair.
   - **When** the learner answers 30, **Then** the feedback names the volume.
   - **When** the learner answers 10, 15, or 6, **Then** the feedback names one face.
   - **When** the learner answers 20 or 12, **Then** the feedback names two matching faces.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the box with a square for each cm², marks the top, the front, and the right end in turn and writes the area of each, and only on its last step adds the three pairs and names the surface area.

### Edge Cases

- The sides are whole centimetres from 1 to 10; a box of a single cube is left out, as for the volume.
- The drawing shows three faces; the step texts and the screen reader's description say that the hidden face of each pair is the same size.
- The answer field says "Svar i cm²" / "Answer in cm²", and the answer is a whole number, which may be followed by cm², cm2, or cm^2 but not by cm³. The volume of a box now accepts cm³, cm3, or cm^3 after its answer in the same way (PR 116 review).
- An answer can be two things at once, as 27 for the cube of 3, both three faces and the volume. The feedback says what the answer is, not how it was reached, and names the first of: three faces, the volume, one face, two matching faces.
- A cube of 6 has the same number for its volume and its surface area; the volume is then the correct answer.

## Requirements

- **FR-001**: The content contract MUST register the question form `cuboid-surface`, a box $a$ cm long, $b$ cm wide, and $c$ cm high, with generator `cuboid-surface@1`, validator `cuboid-surface-answer@1`, and codes `surface.half` (three faces, one from each pair), `surface.volume`, `surface.face` (one face), `surface.pair` (two matching faces), and `surface.generic`. The generator takes `length`, `width`, and `height`, enumerated in that order. A correct answer gets `surface.correct`.
- **FR-002**: Each side MUST be a whole number from 1 to 10, with more than one cube in all. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `cuboid-faces` MUST draw the box with its three sides labelled; then mark the top, the front, and the right end in turn, `face`, giving the area of each, `top`, `front`, and `side`; then, on the last step only, add the three pairs and give the answer `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the box, the face marked with its area, and, on the last step, the surface area.
- **FR-004**: The visual component MUST be `cuboid-surface`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the surface area of a box with the same three sides, whichever way it stands. A visual of the same box's volume does not show it.
- **FR-006**: `geometry.cuboid-surface-area` MUST come after `geometry.area` and have three rungs: sides up to 4, from 2 to 6, and from 2 to 10 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only boxes, in centimetres. Other prisms, nets of a box, other units, and finding a missing side are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
