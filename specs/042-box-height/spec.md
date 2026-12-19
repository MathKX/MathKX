# Feature Specification: A box's height from its volume

**Feature Branch**: `claude/topic-28`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 122, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places a box's height from its volume in years 6 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `geometry.box-height`, after `geometry.cuboid-volume` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – How high a box is from its volume (Priority: P1)

A learner is told a box's volume and how long and wide its bottom is, and asked how high it is. They count the cubes in the bottom layer and divide: a volume of 60 cm³ on a bottom 5 cm by 3 cm has $5 \cdot 3 = 15$ cubes in a layer, and $60 : 15 = 4$ layers, so the box is 4 cm high.

**Acceptance Scenarios**:

1. **Given** the lesson "Finn høyden fra volumet" / "A box's height from its volume", **Then** it recalls that the volume is layers of cubes, works 60 cm³ on 5 by 3 and 72 cm³ on 4 by 3, each with its box, checks the answer by multiplying, and says to divide by the cubes in the bottom layer, not by one side of the bottom.
2. **Given** a volume of 120 cm³ and a bottom 6 cm by 4 cm:
   - **When** the learner answers 5, or 5 cm, **Then** the answer is correct.
   - **When** the learner answers 24, **Then** the feedback names the cubes in the bottom layer.
   - **When** the learner answers 20 or 30, **Then** the feedback names the volume divided by one side of the bottom.
   - **When** the learner answers 96, **Then** the feedback names the volume less the bottom layer.
   - **When** the learner answers 6 or 4, **Then** the feedback names a side of the bottom.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the box with its bottom to scale, its height a dashed sketch labelled "?", and its volume above it; then shades the bottom layer and writes its cubes; and only on its last step draws the box to its height, layer by layer, and names the height.

### Edge Cases

- The sides of the bottom are whole centimetres from 1 to 10, and the height from 2 to 10. The height differs from both sides of the bottom and from the cubes in the bottom layer, so no number the help shows before its last step is the answer.
- A generated question gives the longer side of the bottom first, so a box with its bottom turned is asked once. A fixed question and a lesson's visual may give the sides in either order.
- The question is said with "kubikkcentimeter" / "cubic centimetres" and written with cm³.
- The answer field says "Svar i cm" / "Answer in cm", and the answer is a whole number, which may be followed by cm but not by cm³.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `box-height`, a box with a volume of $a$ cm³ and a bottom $b$ cm long and $c$ cm wide whose height is asked for, with generator `box-height@1`, validator `box-height-answer@1`, and codes, in this order, `height.base` ($b \cdot c$), `height.oneSide` ($a : b$ or $a : c$), `height.minus` ($a - b \cdot c$), `height.given` ($b$ or $c$), and `height.generic`. The generator takes `length` ($b$), `width` ($c$), and `height` (the answer), enumerated in that order, with the length never less than the width, and gives $a = \text{length} \cdot \text{width} \cdot \text{height}$. A correct answer gets `height.correct`.
- **FR-002**: $b$ and $c$ MUST be whole numbers from 1 to 10 with $b \cdot c \ge 2$, and the height $a : (b \cdot c)$ a whole number from 2 to 10 unlike $b$, $c$, and $b \cdot c$. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `box-height-layers` MUST draw the box from `volume`, `length`, and `width`; then the cubes in its bottom layer, `base`; then, on the last step only, the height, `x`, as that many layers. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the box, the bottom layer, and, on the last step, the layers and the height.
- **FR-004**: The visual component MUST be `box-height`, with `a`, `b`, and `c`, stepping through one question; the service MUST refuse a fourth number rather than ignore it.
- **FR-005**: A lesson MUST be taken to show the answer when it has a `box-height` or `cuboid-volume` visual of the same box, whichever way it stands, or writes the volume divided by the cubes in the bottom layer with its result, as $60 : 15 = 4$.
- **FR-006**: `geometry.box-height` MUST come after `geometry.cuboid-volume` and `numbers.division` and have three rungs: sides from 2 to 5 cm, from 2 to 6 cm, and from 2 to 10 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only boxes with whole sides, and only the height is asked. A missing side of the bottom, and sides that are not whole, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.
